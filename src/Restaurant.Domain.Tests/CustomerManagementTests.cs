using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Restaurant.Application.Interfaces;
using Restaurant.Domain.Tests.E2E;
using Microsoft.Extensions.Localization;
using Moq;
using Restaurant.Application.DTOs;
using Restaurant.Application.Resources;
using Restaurant.Domain.Entities;
using Restaurant.Domain.Enums;
using Restaurant.Infrastructure.Persistence;
using Restaurant.Infrastructure.Services;

namespace Restaurant.Domain.Tests;

public class CustomerManagementTests
{
    [Theory]
    [InlineData(10, 15)]
    [InlineData(null, 0)]
    public async Task AdjustCustomerPointsAsync_ValidAdjustment_UpdatesBalancesAndRecordsHistory(
        int? points, int expectedAvailable)
    {
        // Arrange
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var customer = await AddCustomerAsync(database);
        var request = new CustomerPointsAdjustmentRequest(points, 25, "  Balance correction  ");

        // Act
        var updated = await service.AdjustCustomerPointsAsync(customer.Id, request, Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal(expectedAvailable, updated.AvailablePoints);
        Assert.Equal(100, updated.TotalPoints);
        Assert.Equal("Gold", updated.TierName);
        var entry = await database.LoyaltyTransactions.SingleAsync();
        Assert.Equal(customer.Id, entry.CustomerId);
        Assert.Equal((int)LoyaltyTransactionType.ManualAdjustment, entry.Type);
        Assert.Equal(expectedAvailable - 25, entry.Points);
        Assert.EndsWith("|Balance correction", entry.Description);
        Assert.Null(entry.OrderId);
        var history = Assert.Single(await service.GetCustomerPointsHistoryAsync(customer.Id, CancellationToken.None));
        Assert.Equal("Balance correction", history.Description);
        Assert.Equal(7, history.PerformedByUserId);
        Assert.NotEqual(default, history.CreatedAt);
    }

    [Theory]
    [InlineData(0, "Correction")]
    [InlineData(-1, "Correction")]
    [InlineData(26, "Correction")]
    [InlineData(10, "  ")]
    public async Task AdjustCustomerPointsAsync_InvalidAdjustment_PreservesBalancesAndHistory(int points, string reason)
    {
        // Arrange
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var customer = await AddCustomerAsync(database);

        // Act
        var error = await Record.ExceptionAsync(() => service.AdjustCustomerPointsAsync(customer.Id,
            new CustomerPointsAdjustmentRequest(points, 25, reason), Guid.NewGuid(), CancellationToken.None));

        // Assert
        Assert.IsType<InvalidOperationException>(error);
        Assert.Equal(25, customer.AvailablePoints);
        Assert.Equal(100, customer.TotalPoints);
        Assert.Empty(await database.LoyaltyTransactions.ToListAsync());
    }

    [Fact]
    public async Task AdjustCustomerPointsAsync_RepeatedRequest_DeductsOnlyOnce()
    {
        // Arrange
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var customer = await AddCustomerAsync(database);
        var request = new CustomerPointsAdjustmentRequest(null, 25, "Balance correction");
        var operationId = Guid.NewGuid();
        await service.AdjustCustomerPointsAsync(customer.Id, request, operationId, CancellationToken.None);
        database.ChangeTracker.Clear();

        // Act
        var updated = await service.AdjustCustomerPointsAsync(customer.Id, request, operationId, CancellationToken.None);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal(0, updated.AvailablePoints);
        Assert.Equal(100, updated.TotalPoints);
        Assert.Single(await database.LoyaltyTransactions.ToListAsync());
    }

    [Fact]
    public async Task DeactivateCustomerAsync_ExistingMember_PreservesHistoryAndCanReactivate()
    {
        // Arrange
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var customer = await AddCustomerAsync(database);
        database.LoyaltyTransactions.Add(new LoyaltyTransaction { CustomerId = customer.Id, Points = 25 });
        await database.SaveChangesAsync();

        // Act
        var result = await service.DeactivateCustomerAsync(customer.Id, CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Null(await service.GetCustomerByPhoneAsync(customer.PhoneNumber));
        Assert.False(Assert.Single(await service.GetAllCustomersAsync()).IsActive);
        var stored = await database.Customers.IgnoreQueryFilters().SingleAsync();
        Assert.NotNull(stored.DeletedAt);
        Assert.Equal(25, stored.AvailablePoints);
        Assert.Equal(customer.Id, (await database.LoyaltyTransactions.SingleAsync()).CustomerId);
        Assert.Single(await service.GetCustomerPointsHistoryAsync(customer.Id, CancellationToken.None));
        Assert.True(await service.ReactivateCustomerAsync(customer.Id, CancellationToken.None));
        Assert.True(Assert.Single(await service.GetAllCustomersAsync()).IsActive);
        Assert.NotNull(await service.GetCustomerByPhoneAsync(customer.PhoneNumber));
    }

    [Fact]
    public async Task CreateCustomerAsync_InactivePhone_RejectsDuplicateRegistration()
    {
        // Arrange
        await using var database = CreateDatabase();
        var service = CreateService(database);
        var customer = await AddCustomerAsync(database);
        await service.DeactivateCustomerAsync(customer.Id, CancellationToken.None);

        // Act
        var error = await Record.ExceptionAsync(() => service.CreateCustomerAsync(
            new CreateCustomerRequest { PhoneNumber = customer.PhoneNumber, FullName = customer.FullName }));

        // Assert
        Assert.IsType<InvalidOperationException>(error);
        Assert.Single(await database.Customers.IgnoreQueryFilters().ToListAsync());
    }

    [Fact]
    public async Task Adjustment_ConcurrentRequestsAndStaleConfirmation_AllowOnlyOneDeduction()
    {
        var gate = new AdjustmentSaveGate();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(gate)
            .Options;
        await using var first = new ApplicationDbContext(options);
        await using var second = new ApplicationDbContext(options);
        var customer = await AddCustomerAsync(first);
        var adjustment = new CustomerPointsAdjustmentRequest(10, 25, "Concurrent adjustment");
        var firstRequest = CreateService(first).AdjustCustomerPointsAsync(customer.Id, adjustment, Guid.NewGuid(), default);
        await gate.FirstSave.WaitAsync(TimeSpan.FromSeconds(5));
        try
        {
            var secondResult = await CreateService(second)
                .AdjustCustomerPointsAsync(customer.Id, adjustment, Guid.NewGuid(), default);
            Assert.Equal(15, secondResult!.AvailablePoints);
        }
        finally
        {
            gate.Release();
        }

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => firstRequest);
        await using var fresh = new ApplicationDbContext(options);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => CreateService(fresh)
            .AdjustCustomerPointsAsync(customer.Id, new(null, 25, "Stale reset"), Guid.NewGuid(), default));
        Assert.Equal(15, (await fresh.Customers.AsNoTracking().SingleAsync()).AvailablePoints);
        Assert.Single(await fresh.LoyaltyTransactions.ToListAsync());
    }

    [Fact]
    public async Task InactiveCustomer_BlocksPosAndPointsButPreservesHistoricalBillAndReversal()
    {
        using var ctx = new E2ETestContext();
        var member = ctx.Customer1;
        var openingAvailable = member.AvailablePoints;
        var openingTotal = member.TotalPoints;
        var request = new SubmitPosOrderRequest
        {
            CustomerId = member.Id,
            Items = [new() { MenuItemId = ctx.MenuPizzaMargherita.Id, Quantity = 1 }]
        };
        var order = await ctx.PosOrderService.SubmitPosOrderAsync(request);
        var redemption = new RedeemPointsRequest { OrderId = order.OrderId, PointsToRedeem = 1 };
        Assert.True(await ctx.LoyaltyService.RedeemPointsAsync(member.Id, redemption));
        await ctx.PaymentService.ProcessCashPaymentAsync(new ProcessCashPaymentRequest
        {
            OrderId = order.OrderId,
            CashReceived = 150_000
        });
        Assert.Equal(openingTotal + 15, member.TotalPoints);

        await ctx.LoyaltyService.DeactivateCustomerAsync(member.Id, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.PosOrderService.SubmitPosOrderAsync(request));
        Assert.False(await ctx.LoyaltyService.RedeemPointsAsync(member.Id, redemption));
        await ctx.LoyaltyService.AccumulatePointsAsync(member.Id, order.OrderId, 50_000);
        Assert.Equal(openingTotal + 15, member.TotalPoints);
        var bills = await ctx.BillViewerService.QueryBillsAsync(new BillQueryRequest { SearchKeyword = member.PhoneNumber });
        Assert.Contains(bills, bill => bill.OrderId == order.OrderId);
        Assert.Equal(member.FullName, (await ctx.BillViewerService.GetBillDetailsAsync(order.OrderId))!.CustomerName);

        Assert.True(await ctx.CancelOrderService.CancelOrderAsync(ctx.ManagerUser.Id, order.OrderId, "Refund test"));
        Assert.Equal(openingAvailable, member.AvailablePoints);
        Assert.Equal(openingTotal, member.TotalPoints);
        var history = await ctx.LoyaltyService.GetCustomerPointsHistoryAsync(member.Id, default);
        Assert.Equal(2, history.Count(entry => entry.Type == (int)LoyaltyTransactionType.Reversal));
    }

    private sealed class AdjustmentSaveGate : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource _firstSave = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task FirstSave => _firstSave.Task;
        public void Release() => _release.TrySetResult();

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Customer>().Any(entry => entry.State == EntityState.Modified)
                && _firstSave.TrySetResult())
            {
                await _release.Task.WaitAsync(cancellationToken);
            }

            return result;
        }
    }

    private static ApplicationDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static LoyaltyService CreateService(ApplicationDbContext database)
    {
        var localizer = new Mock<IStringLocalizer<SharedResources>>();
        localizer.Setup(value => value[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        var actor = new Mock<ICurrentUserService>();
        actor.SetupGet(user => user.UserId).Returns(7);
        return new LoyaltyService(database, localizer.Object, actor.Object);
    }

    private static async Task<Customer> AddCustomerAsync(ApplicationDbContext database)
    {
        var customer = new Customer
        {
            FullName = "Test member",
            PhoneNumber = "0901234567",
            Tier = new CustomerTier { Name = "Gold", MinPoints = 100 },
            TotalPoints = 100,
            AvailablePoints = 25
        };
        database.CustomerTiers.Add(new CustomerTier { Name = "Standard", MinPoints = 0 });
        database.Customers.Add(customer);
        await database.SaveChangesAsync();
        return customer;
    }
}

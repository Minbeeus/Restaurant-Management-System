using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;
using Moq;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;
using Restaurant.Application.Resources;
using Restaurant.Domain.Common;
using Restaurant.Domain.Entities;
using Restaurant.Domain.Enums;
using Restaurant.Infrastructure.Persistence;
using Restaurant.Infrastructure.Services;
using Xunit;

namespace Restaurant.Domain.Tests;

public class QrOrderAddMoreItemsTests
{
    private ApplicationDbContext GetDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private class MockDistributedCache : IDistributedCache
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public byte[]? Get(string key) => _store.TryGetValue(key, out var val) ? val : null;
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _store[key] = value;
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }
        public void Refresh(string key) { }
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SubmitQrOrder_FirstOrderAndAddMoreItems_ShouldAppendToActiveOrderSuccessfully()
    {
        // Arrange
        var db = GetDbContext(nameof(SubmitQrOrder_FirstOrderAndAddMoreItems_ShouldAppendToActiveOrderSuccessfully));
        var user = new User { Id = 1, Username = "cashier1", FullName = "Thu ngân 1", RoleId = 1 };
        var shift = new Shift { Id = 1, UserId = 1, RegisterId = 1, Status = (int)ShiftStatus.Open, OpeningBalance = 500000m, OpenedAt = DateTime.UtcNow };
        var table = new Table { Id = 1, Name = "Bàn 01", QrToken = "TOKEN_B01_TEST", Status = (int)TableStatus.Available };
        var category = new Category { Id = 1, Name = "Pizza Conner Specialties", IsActive = true, SortOrder = 1 };
        var pizza = new MenuItem { Id = 10, CategoryId = 1, Name = "Pizza Margherita", Price = 150000, IsActive = true };
        var coke = new MenuItem { Id = 20, CategoryId = 1, Name = "Coca Cola", Price = 25000, IsActive = true };

        db.Users.Add(user);
        db.Shifts.Add(shift);
        db.Tables.Add(table);
        db.Categories.Add(category);
        db.MenuItems.AddRange(pizza, coke);
        await db.SaveChangesAsync();

        var notificationMock = new Mock<IRestaurantNotificationService>();
        var localizerMock = new Mock<IStringLocalizer<SharedResources>>();
        localizerMock.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        localizerMock.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedString(key, $"{key}_{string.Join("_", args)}"));

        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var distributedCache = new MockDistributedCache();

        var qrService = new QrOrderService(db, notificationMock.Object, localizerMock.Object, memoryCache, distributedCache);

        // Act 1: Submit first order (Pizza Margherita x1 = 150,000đ)
        var firstRequest = new SubmitQrOrderRequest
        {
            TableId = 1,
            QrToken = "TOKEN_B01_TEST",
            CustomerName = "Khách Hàng A",
            CustomerPhone = "0987654321",
            Items = new List<CartItemValidateRequest>
            {
                new CartItemValidateRequest { MenuItemId = 10, Quantity = 1 }
            }
        };

        var firstResponse = await qrService.SubmitQrOrderAsync(firstRequest);

        // Assert 1: First order created
        Assert.NotNull(firstResponse);
        Assert.Equal(150000m, firstResponse.TotalAmount);

        var tableAfterFirst = await db.Tables.FindAsync(1);
        Assert.Equal((int)TableStatus.Serving, tableAfterFirst!.Status);

        // Giả lập thời gian trôi qua quá 3 giây (đã hết rate limit)
        await distributedCache.RemoveAsync("QrRateLimit_1");

        // Act 2: Submit additional item (Coca Cola x2 = 50,000đ)
        var secondRequest = new SubmitQrOrderRequest
        {
            TableId = 1,
            QrToken = "TOKEN_B01_TEST",
            CustomerName = "Khách Hàng A",
            CustomerPhone = "0987654321",
            Items = new List<CartItemValidateRequest>
            {
                new CartItemValidateRequest { MenuItemId = 20, Quantity = 2, Note = "Ít đá" }
            }
        };

        var secondResponse = await qrService.SubmitQrOrderAsync(secondRequest);

        // Assert 2: Second order should append to the existing active order
        Assert.NotNull(secondResponse);
        Assert.Equal(firstResponse.OrderId, secondResponse.OrderId); // Cùng một OrderId
        Assert.Equal(200000m, secondResponse.TotalAmount); // 150k + 50k = 200k

        var orderInDb = await db.Orders.Include(o => o.OrderItems).FirstOrDefaultAsync(o => o.Id == firstResponse.OrderId);
        Assert.NotNull(orderInDb);
        Assert.Equal(2, orderInDb!.OrderItems.Count); // 2 món: Pizza và Coke
        Assert.Equal(200000m, orderInDb.TotalAmount);
        Assert.Equal(200000m, orderInDb.SubTotal);

        var cokeItem = orderInDb.OrderItems.FirstOrDefault(i => i.MenuItemId == 20);
        Assert.NotNull(cokeItem);
        Assert.Equal(2, cokeItem!.Quantity);
        Assert.Equal("Ít đá", cokeItem.Note);
        Assert.Equal((int)KitchenStatus.Pending, cokeItem.KitchenStatus);

        // Verify status API for QR
        var statusResponse = await qrService.GetOrderStatusForQrAsync(1, "TOKEN_B01_TEST");
        Assert.NotNull(statusResponse);
        Assert.Equal(2, statusResponse!.Items.Count);
        Assert.Equal(200000m, statusResponse.TotalAmount);
    }

    [Fact]
    public async Task SubmitQrOrderAsync_InactiveMemberPhone_CreatesGuestOrderWithoutDuplicatingMember()
    {
        // Arrange
        await using var database = GetDbContext(
            nameof(SubmitQrOrderAsync_InactiveMemberPhone_CreatesGuestOrderWithoutDuplicatingMember));
        var member = new Customer
        {
            PhoneNumber = "0987654321",
            FullName = "Inactive member",
            Tier = new CustomerTier { Name = "Standard" },
            IsDeleted = true,
            AvailablePoints = 25
        };
        var shift = new Shift { UserId = 1, RegisterId = 1, Status = (int)ShiftStatus.Open };
        var table = new Table { Name = "Test table", QrToken = "TEST_QR_TOKEN", Status = (int)TableStatus.Available };
        var category = new Category { Name = "Test category", IsActive = true };
        var item = new MenuItem { Name = "Test pizza", Category = category, Price = 150000m, IsActive = true };
        database.AddRange(member, shift, table, item);
        await database.SaveChangesAsync();
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var service = new QrOrderService(database, Mock.Of<IRestaurantNotificationService>(),
            Mock.Of<IStringLocalizer<SharedResources>>(), memoryCache, new MockDistributedCache());
        var request = new SubmitQrOrderRequest
        {
            TableId = table.Id,
            QrToken = table.QrToken,
            CustomerName = "Guest",
            CustomerPhone = member.PhoneNumber,
            Items = [new CartItemValidateRequest { MenuItemId = item.Id, Quantity = 1 }]
        };

        // Act
        var result = await service.SubmitQrOrderAsync(request);

        // Assert
        var order = await database.Orders.SingleAsync(order => order.Id == result.OrderId);
        Assert.Null(order.CustomerId);
        Assert.Equal(member.PhoneNumber, order.CustomerPhone);
        var storedMember = await database.Customers.IgnoreQueryFilters().SingleAsync();
        Assert.True(storedMember.IsDeleted);
        Assert.Equal(25, storedMember.AvailablePoints);
    }

    [Fact]
    public async Task SubmitQrOrder_WithinRateLimit_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var db = GetDbContext(nameof(SubmitQrOrder_WithinRateLimit_ShouldThrowInvalidOperationException));
        var user = new User { Id = 2, Username = "cashier2", FullName = "Thu ngân 2", RoleId = 1 };
        var shift = new Shift { Id = 2, UserId = 2, RegisterId = 1, Status = (int)ShiftStatus.Open, OpeningBalance = 500000m, OpenedAt = DateTime.UtcNow };
        var table = new Table { Id = 2, Name = "Bàn 02", QrToken = "TOKEN_B02_TEST", Status = (int)TableStatus.Available };
        var category = new Category { Id = 1, Name = "Món chính", IsActive = true };
        var pizza = new MenuItem { Id = 11, CategoryId = 1, Name = "Pizza Pepperoni", Price = 160000, IsActive = true };

        db.Users.Add(user);
        db.Shifts.Add(shift);
        db.Tables.Add(table);
        db.Categories.Add(category);
        db.MenuItems.Add(pizza);
        await db.SaveChangesAsync();

        var notificationMock = new Mock<IRestaurantNotificationService>();
        var localizerMock = new Mock<IStringLocalizer<SharedResources>>();
        localizerMock.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        localizerMock.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedString(key, $"RATE_LIMIT_WAIT_{args[0]}"));

        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var distributedCache = new MockDistributedCache();

        var qrService = new QrOrderService(db, notificationMock.Object, localizerMock.Object, memoryCache, distributedCache);

        var request = new SubmitQrOrderRequest
        {
            TableId = 2,
            QrToken = "TOKEN_B02_TEST",
            Items = new List<CartItemValidateRequest>
            {
                new CartItemValidateRequest { MenuItemId = 11, Quantity = 1 }
            }
        };

        // Act 1: Submit first time -> Success
        await qrService.SubmitQrOrderAsync(request);

        // Act 2: Submit immediately (0 seconds later) -> Should throw Rate Limit exception
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => qrService.SubmitQrOrderAsync(request));
        Assert.Contains("RATE_LIMIT_WAIT", ex.Message);
    }
}

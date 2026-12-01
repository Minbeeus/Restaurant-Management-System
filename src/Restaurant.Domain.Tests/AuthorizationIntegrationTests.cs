using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;
using Restaurant.Domain.Entities;
using Restaurant.Infrastructure.Persistence;
using Xunit;

namespace Restaurant.Domain.Tests;

public class AuthorizationIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AuthorizationIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("UseInMemoryDatabase", "true");
        });
    }

    [Theory]
    [InlineData("POST", "/api/v1/system/settings")]
    [InlineData("POST", "/api/v1/loyalty/customers/1/point-adjustments")]
    [InlineData("DELETE", "/api/v1/loyalty/customers/1")]
    [InlineData("PUT", "/api/v1/loyalty/customers/1/reactivate")]
    public async Task CustomerMutation_WithoutAuthentication_ReturnsUnauthorized(string method, string route)
    {
        // Arrange
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), route);

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SystemSettings_ValidatesAndPersistsVietQrAndReceiptLayout()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SePay:Bank", "TPBank");
            builder.UseSetting("SePay:AccountNumber", "000001");
            builder.UseSetting("SePay:AccountHolder", "Tài khoản mặc định");
        });
        using var adminClient = factory.CreateClient();
        using var publicClient = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var password = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Username = Guid.NewGuid().ToString("N"),
            FullName = "Settings test admin",
            PasswordHash = identity.HashPassword(password),
            RoleId = await database.Roles.Where(role => role.Name == "Admin").Select(role => role.Id).SingleAsync(),
            IsActive = true
        };
        var order = new Order { OrderCode = "SETTINGS-TEST", TotalAmount = 150000m };
        database.AddRange(user, order);
        await database.SaveChangesAsync();
        var login = await identity.LoginAsync(new LoginRequest { Username = user.Username, Password = password });
        Assert.NotNull(login);
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        const string settingsUrl = "/api/v1/system/settings";
        const string qrUrl = "/api/v1/payments/vietqr";
        var qrRequest = new GenerateVietQrRequest
        {
            OrderId = order.Id,
            BankName = "OldBank",
            BankAccountNo = "111111",
            AccountHolder = "Old holder"
        };
        using var fallbackResponse = await publicClient.PostAsJsonAsync(qrUrl, qrRequest);
        fallbackResponse.EnsureSuccessStatusCode();
        var fallback = (await fallbackResponse.Content.ReadFromJsonAsync<SettingsResponse<VietQrResponse>>())!.Data;
        Assert.Equal("000001", fallback.BankAccountNo);
        Assert.Equal("TPBank", fallback.BankName);

        var settings = new SystemSettingsDto
        {
            CompactReceipt = true,
            VietQrAccount = new()
            {
                Bank = "VCB",
                AccountNumber = "12&34",
                AccountHolder = "Nguyễn Thị Hòa"
            }
        };
        using var invalid = await adminClient.PostAsJsonAsync(settingsUrl, settings);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        settings.VietQrAccount.AccountNumber = " 000002 ";
        using var saved = await adminClient.PostAsJsonAsync(settingsUrl, settings);
        saved.EnsureSuccessStatusCode();
        var reloaded = (await adminClient.GetFromJsonAsync<SettingsResponse<SystemSettingsDto>>(settingsUrl))!.Data;
        Assert.True(reloaded.CompactReceipt);
        Assert.Equal("000002", reloaded.VietQrAccount?.AccountNumber);

        var receipt = (await publicClient.GetFromJsonAsync<SettingsResponse<SystemSettingsDto>>(settingsUrl))!.Data;
        Assert.True(receipt.CompactReceipt);
        Assert.Null(receipt.VietQrAccount);
        Assert.Null(receipt.DeploymentVietQrAccount);

        using var newQrResponse = await publicClient.PostAsJsonAsync(qrUrl, qrRequest);
        newQrResponse.EnsureSuccessStatusCode();
        var newQr = (await newQrResponse.Content.ReadFromJsonAsync<SettingsResponse<VietQrResponse>>())!.Data;
        Assert.Equal("000002", newQr.BankAccountNo);
        Assert.Equal("VCB", newQr.BankName);
        Assert.Equal("Nguyễn Thị Hòa", newQr.AccountHolder);
        Assert.Equal(fallback.SepayContent, newQr.SepayContent);
        Assert.Contains("acc=000002&bank=VCB", newQr.SepayQrUrl);

        user.RoleId = await database.Roles.Where(role => role.Name == "Manager").Select(role => role.Id).SingleAsync();
        await database.SaveChangesAsync();
        var managerLogin = await identity.LoginAsync(new LoginRequest { Username = user.Username, Password = password });
        Assert.NotNull(managerLogin);
        publicClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", managerLogin.Token);
        settings.VietQrAccount = new();
        using var forbidden = await publicClient.PostAsJsonAsync(settingsUrl, settings);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var reset = await adminClient.PostAsJsonAsync(settingsUrl, settings);
        reset.EnsureSuccessStatusCode();
        using var resetQrResponse = await publicClient.PostAsJsonAsync(qrUrl, qrRequest);
        resetQrResponse.EnsureSuccessStatusCode();
        var resetQr = (await resetQrResponse.Content.ReadFromJsonAsync<SettingsResponse<VietQrResponse>>())!.Data;
        Assert.Equal(fallback.BankAccountNo, resetQr.BankAccountNo);
    }

    private sealed record SettingsResponse<T>(T Data);

    [Fact]
    public async Task AdjustCustomerPoints_AuthenticatedAdmin_PersistsPointChange()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var role = await database.Roles.FirstAsync(role => role.Name == "Admin");
        var password = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Username = Guid.NewGuid().ToString("N"),
            FullName = "Customer management test",
            PasswordHash = identity.HashPassword(password),
            RoleId = role.Id,
            IsActive = true
        };
        var customer = new Customer
        {
            PhoneNumber = "09" + Random.Shared.Next(10_000_000, 99_999_999),
            FullName = "Customer management test member",
            Tier = new CustomerTier { Name = "Customer management test tier" },
            TotalPoints = 50,
            AvailablePoints = 35
        };
        database.AddRange(user, customer);
        await database.SaveChangesAsync();
        var login = await identity.LoginAsync(new LoginRequest { Username = user.Username, Password = password });
        Assert.NotNull(login);
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/loyalty/customers/{customer.Id}/point-adjustments")
        {
            Content = JsonContent.Create(new CustomerPointsAdjustmentRequest(10, 35, "Balance correction"))
        };
        request.Headers.Add(CustomerPointsAdjustmentRequest.IDEMPOTENCY_HEADER, Guid.NewGuid().ToString());

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await database.Entry(customer).ReloadAsync();
        Assert.Equal(25, customer.AvailablePoints);
        Assert.Equal(50, customer.TotalPoints);
        var entry = await database.LoyaltyTransactions.SingleAsync(entry => entry.CustomerId == customer.Id);
        Assert.Contains($"|{user.Id}|", entry.Description);

        var customerUrl = $"/api/v1/loyalty/customers/{customer.Id}";
        using var stale = new HttpRequestMessage(HttpMethod.Post, $"{customerUrl}/point-adjustments")
        {
            Content = JsonContent.Create(new CustomerPointsAdjustmentRequest(null, 35, "Stale reset"))
        };
        stale.Headers.Add(CustomerPointsAdjustmentRequest.IDEMPOTENCY_HEADER, Guid.NewGuid().ToString());
        using var conflict = await client.SendAsync(stale);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        user.RoleId = await database.Roles.Where(role => role.Name == "Manager").Select(role => role.Id).SingleAsync();
        await database.SaveChangesAsync();
        var manager = await identity.LoginAsync(new LoginRequest { Username = user.Username, Password = password });
        Assert.NotNull(manager);
        using var managerClient = _factory.CreateClient();
        managerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", manager.Token);
        using var deniedAdjustment = await managerClient.PostAsJsonAsync($"{customerUrl}/point-adjustments",
            new CustomerPointsAdjustmentRequest(1, 25, "Manager attempt"));
        Assert.Equal(HttpStatusCode.Forbidden, deniedAdjustment.StatusCode);
        using var deniedDeactivation = await managerClient.DeleteAsync(customerUrl);
        Assert.Equal(HttpStatusCode.Forbidden, deniedDeactivation.StatusCode);
        using var deniedReactivation = await managerClient.PutAsync($"{customerUrl}/reactivate", null);
        Assert.Equal(HttpStatusCode.Forbidden, deniedReactivation.StatusCode);

        using var deactivate = await client.DeleteAsync(customerUrl);
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        var list = await client.GetFromJsonAsync<List<CustomerDto>>("/api/v1/loyalty/customers");
        Assert.False(Assert.Single(list!, row => row.Id == customer.Id).IsActive);
        var history = await client.GetFromJsonAsync<List<CustomerPointsHistoryEntry>>($"{customerUrl}/points-history");
        Assert.Equal(user.Id, Assert.Single(history!).PerformedByUserId);
        using var reactivate = await client.PutAsync($"{customerUrl}/reactivate", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_ShouldReturn403Forbidden_WhenUserIsChef()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var chefRole = await db.Roles.FirstAsync(r => r.Name == "Chef");
        var chefUser = new User
        {
            Username = "chef_user_" + Guid.NewGuid().ToString("N")[..6],
            FullName = "Chef User",
            PasswordHash = identityService.HashPassword("Chef123!"),
            RoleId = chefRole.Id,
            IsActive = true
        };

        db.Users.Add(chefUser);
        await db.SaveChangesAsync();

        var loginResponse = await identityService.LoginAsync(new LoginRequest
        {
            Username = chefUser.Username,
            Password = "Chef123!"
        });

        Assert.NotNull(loginResponse);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResponse.Token);

        // Act
        var response = await client.GetAsync("/api/v1/auth/admin-only-test");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminOnlyEndpoint_ShouldReturn200OK_WhenUserIsAdmin()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var adminRole = await db.Roles.FirstAsync(r => r.Name == "Admin");
        var adminUser = new User
        {
            Username = "admin_user_" + Guid.NewGuid().ToString("N")[..6],
            FullName = "Admin User",
            PasswordHash = identityService.HashPassword("Admin123!"),
            RoleId = adminRole.Id,
            IsActive = true
        };

        db.Users.Add(adminUser);
        await db.SaveChangesAsync();

        var loginResponse = await identityService.LoginAsync(new LoginRequest
        {
            Username = adminUser.Username,
            Password = "Admin123!"
        });

        Assert.NotNull(loginResponse);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResponse.Token);

        // Act
        var response = await client.GetAsync("/api/v1/auth/admin-only-test");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/pos/orders/1/cancel", "POST")]
    [InlineData("/api/v1/pos/orders/1/items/1/void", "POST")]
    [InlineData("/api/v1/pos/tables/move", "POST")]
    [InlineData("/api/v1/pos/tables/merge", "POST")]
    [InlineData("/api/v1/payments/cash", "POST")]
    [InlineData("/api/v1/shifts/current", "GET")]
    [InlineData("/api/v1/shifts/open", "POST")]
    [InlineData("/api/v1/shifts/close", "POST")]
    [InlineData("/api/v1/cashier/till-in/1", "POST")]
    [InlineData("/api/v1/approvals/pending", "GET")]
    [InlineData("/api/v1/reconciliation/preview/1", "GET")]
    [InlineData("/api/v1/vouchers", "POST")]
    [InlineData("/api/dashboard/summary", "GET")]
    public async Task SensitiveEndpoints_ShouldReturn401Unauthorized_WhenAnonymous(string endpoint, string method)
    {
        var client = _factory.CreateClient();
        // Anonymous client without token

        HttpResponseMessage response;
        if (method == "POST")
        {
            response = await client.PostAsync(endpoint, new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        }
        else
        {
            response = await client.GetAsync(endpoint);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

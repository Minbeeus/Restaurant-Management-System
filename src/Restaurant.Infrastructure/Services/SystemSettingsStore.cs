using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Restaurant.Application.DTOs;
using Restaurant.Domain.Entities;
using Restaurant.Infrastructure.Persistence;

namespace Restaurant.Infrastructure.Services;

public class SystemSettingsStore(ApplicationDbContext context, IConfiguration configuration)
{
    public async Task<SystemSettingsDto> ReadAsync()
    {
        var json = await context.SystemSettings.AsNoTracking()
            .Where(row => row.Id == SystemSettingsRecord.SingletonId)
            .Select(row => row.Json)
            .SingleOrDefaultAsync();

        return json is null ? new SystemSettingsDto() : JsonSerializer.Deserialize<SystemSettingsDto>(json)!;
    }

    public VietQrAccountSettingsDto GetDeploymentVietQrAccount() => new()
    {
        Bank = configuration["SePay:Bank"] ?? "TPBank",
        AccountNumber = configuration["SePay:AccountNumber"] ?? string.Empty,
        AccountHolder = configuration["SePay:AccountHolder"] ?? string.Empty
    };

    public async Task SaveAsync(SystemSettingsDto settings)
    {
        var row = await context.SystemSettings.SingleAsync(row => row.Id == SystemSettingsRecord.SingletonId);
        settings.DeploymentVietQrAccount = null;
        row.Json = JsonSerializer.Serialize(settings);
        await context.SaveChangesAsync();
    }
}

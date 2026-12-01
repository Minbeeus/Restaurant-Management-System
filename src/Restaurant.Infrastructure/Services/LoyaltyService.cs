using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces;
using Restaurant.Application.Resources;
using Restaurant.Domain.Entities;
using Restaurant.Domain.Enums;
using Restaurant.Infrastructure.Persistence;

namespace Restaurant.Infrastructure.Services;

public class LoyaltyService : ILoyaltyService
{
    private readonly ApplicationDbContext _context;
    private readonly IStringLocalizer<SharedResources> _localizer;
    private readonly ICurrentUserService? _currentUser;

    public LoyaltyService(ApplicationDbContext context, IStringLocalizer<SharedResources> localizer,
        ICurrentUserService? currentUser = null)
    {
        _context = context;
        _localizer = localizer;
        _currentUser = currentUser;
    }

    public async Task<CustomerDto?> GetCustomerByPhoneAsync(string phoneNumber)
    {
        var customer = await _context.Customers
            .AsNoTracking()
            .Include(c => c.Tier)
            .FirstOrDefaultAsync(c => c.PhoneNumber == phoneNumber && !c.IsDeleted);

        if (customer == null) return null;

        return ToCustomerDto(customer);
    }

    private static CustomerDto ToCustomerDto(Customer customer)
    {
        return new CustomerDto
        {
            Id = customer.Id,
            PhoneNumber = customer.PhoneNumber,
            FullName = customer.FullName,
            TierId = customer.TierId,
            TierName = customer.Tier?.Name ?? "Standard",
            DiscountPercent = customer.Tier?.DiscountPercent ?? 0m,
            TotalPoints = customer.TotalPoints,
            AvailablePoints = customer.AvailablePoints,
            IsActive = !customer.IsDeleted
        };
    }

    public async Task<List<CustomerDto>> GetAllCustomersAsync()
    {
        var customers = await _context.Customers.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(c => c.Tier)
            .OrderByDescending(c => c.TotalPoints)
            .ThenBy(c => c.Id)
            .ToListAsync();
        return customers.Select(ToCustomerDto).ToList();
    }

    public Task<bool> DeactivateCustomerAsync(int customerId, CancellationToken cancellationToken) =>
        SetCustomerActiveAsync(customerId, false, cancellationToken);

    public Task<bool> ReactivateCustomerAsync(int customerId, CancellationToken cancellationToken) =>
        SetCustomerActiveAsync(customerId, true, cancellationToken);

    private async Task<bool> SetCustomerActiveAsync(int customerId, bool active, CancellationToken cancellationToken)
    {
        var customer = await _context.Customers.IgnoreQueryFilters()
            .SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);
        if (customer is null)
        {
            return false;
        }

        if (customer.IsDeleted == active)
        {
            var now = DateTime.UtcNow;
            customer.IsDeleted = !active;
            customer.DeletedAt = active ? null : now;
            customer.UpdatedAt = now;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<List<CustomerPointsHistoryEntry>> GetCustomerPointsHistoryAsync(int customerId,
        CancellationToken cancellationToken)
    {
        var entries = await _context.LoyaltyTransactions.AsNoTracking()
            .Where(entry => entry.CustomerId == customerId)
            .OrderByDescending(entry => entry.CreatedAt)
            .ThenByDescending(entry => entry.Id)
            .ToListAsync(cancellationToken);

        return entries.Select(entry =>
        {
            var description = entry.Description;
            int? userId = null;
            if (entry.Type == (int)LoyaltyTransactionType.ManualAdjustment &&
                description?.Split('|', 5) is { Length: 5 } details &&
                Guid.TryParseExact(details[0], "N", out _))
            {
                description = details[4];
                userId = int.TryParse(details[1], out var actor) ? actor : null;
            }

            return new CustomerPointsHistoryEntry(entry.Type, entry.Points, description, userId,
                entry.OrderId, entry.CreatedAt);
        }).ToList();
    }

    public async Task<CustomerDto?> AdjustCustomerPointsAsync(int customerId, CustomerPointsAdjustmentRequest request,
        Guid operationId, CancellationToken cancellationToken)
    {
        if (_currentUser?.UserId is not int actorId)
        {
            throw new InvalidOperationException(_localizer["Customer_Adjust_Actor_Error"]);
        }

        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > CustomerPointsAdjustmentRequest.MAX_REASON_LENGTH)
        {
            throw new InvalidOperationException(_localizer["Customer_Adjust_Reason_Error"]);
        }

        var customer = await _context.Customers.Include(customer => customer.Tier)
            .SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);
        if (customer is null)
        {
            return null;
        }

        var transactionType = (int)LoyaltyTransactionType.ManualAdjustment;
        var operationPrefix = $"{operationId:N}|";
        var description = $"{operationPrefix}{actorId}|{request.Points}|{request.ExpectedAvailablePoints}|{reason}";
        // Keep the operation key with the ledger entry so retries also work after a restart.
        var previous = await _context.LoyaltyTransactions.AsNoTracking()
            .Where(entry => entry.CustomerId == customerId && entry.Type == transactionType
                && entry.Description != null && entry.Description.StartsWith(operationPrefix))
            .Select(entry => entry.Description)
            .FirstOrDefaultAsync(cancellationToken);
        if (previous is not null)
        {
            if (!string.Equals(previous, description, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(_localizer["Customer_Adjust_Repeat_Error"]);
            }

            return ToCustomerDto(customer);
        }

        if (request.ExpectedAvailablePoints != customer.AvailablePoints)
        {
            throw new DbUpdateConcurrencyException("Customer available points changed.");
        }

        var points = request.Points ?? customer.AvailablePoints;
        if (points <= 0 || points > customer.AvailablePoints)
        {
            throw new InvalidOperationException(_localizer["Customer_Adjust_Points_Error"]);
        }

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var now = DateTime.UtcNow;
        customer.AvailablePoints -= points;
        customer.UpdatedAt = now;
        // Check the balance concurrency tokens before inserting the ledger entry.
        await _context.SaveChangesAsync(cancellationToken);
        _context.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerId = customer.Id,
            Type = transactionType,
            Points = -points,
            Description = description,
            CreatedAt = now
        });
        await _context.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return ToCustomerDto(customer);
    }

    public async Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request)
    {
        var existing = await _context.Customers
            .IgnoreQueryFilters()
            .Include(c => c.Tier)
            .FirstOrDefaultAsync(c => c.PhoneNumber == request.PhoneNumber);

        if (existing != null)
        {
            if (existing.IsDeleted)
            {
                throw new InvalidOperationException(_localizer["Customer_Inactive_Phone"]);
            }

            return new CustomerDto
            {
                Id = existing.Id,
                PhoneNumber = existing.PhoneNumber,
                FullName = existing.FullName,
                TierId = existing.TierId,
                TierName = existing.Tier?.Name ?? "Standard",
                DiscountPercent = existing.Tier?.DiscountPercent ?? 0m,
                TotalPoints = existing.TotalPoints,
                AvailablePoints = existing.AvailablePoints
            };
        }

        var defaultTier = await _context.CustomerTiers.FirstOrDefaultAsync() 
                          ?? new CustomerTier { Name = "Bronze", MinPoints = 0, DiscountPercent = 0 };

        var customer = new Customer
        {
            PhoneNumber = request.PhoneNumber,
            FullName = request.FullName,
            TierId = defaultTier.Id > 0 ? defaultTier.Id : 1,
            TotalPoints = 0,
            AvailablePoints = 0,
            CreatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        return new CustomerDto
        {
            Id = customer.Id,
            PhoneNumber = customer.PhoneNumber,
            FullName = customer.FullName,
            TierId = customer.TierId,
            TierName = defaultTier.Name,
            DiscountPercent = defaultTier.DiscountPercent,
            TotalPoints = 0,
            AvailablePoints = 0
        };
    }

    public async Task AccumulatePointsAsync(int customerId, int orderId, decimal paidAmount)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null) return;

        // 10,000 VND = 1 Point
        int pointsGained = (int)(paidAmount / 10000);
        if (pointsGained <= 0) return;

        customer.TotalPoints += pointsGained;
        customer.AvailablePoints += pointsGained;

        // Tier promotion check
        var eligibleTier = await _context.CustomerTiers
            .Where(t => customer.TotalPoints >= t.MinPoints)
            .OrderByDescending(t => t.MinPoints)
            .FirstOrDefaultAsync();

        if (eligibleTier != null)
        {
            customer.TierId = eligibleTier.Id;
        }

        _context.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerId = customer.Id,
            OrderId = orderId,
            Type = 0, // Accumulation
            Points = pointsGained,
            Description = $"Accumulated {pointsGained} points for Order ID {orderId}",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
    }

    public async Task<bool> RedeemPointsAsync(int customerId, RedeemPointsRequest request)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer == null) return false;

        if (request.PointsToRedeem <= 0 || request.PointsToRedeem > customer.AvailablePoints)
        {
            throw new InvalidOperationException(_localizer["INSUFFICIENT_LOYALTY_POINTS"] ?? "Số điểm tích lũy không đủ để đổi.");
        }

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId);
        if (order == null) return false;

        // 1 Point = 50 VND
        decimal discountAmount = request.PointsToRedeem * 50;

        customer.AvailablePoints -= request.PointsToRedeem;

        order.DiscountAmount += discountAmount;
        order.TotalAmount = Math.Max(0, order.SubTotal - order.DiscountAmount);

        _context.LoyaltyTransactions.Add(new LoyaltyTransaction
        {
            CustomerId = customer.Id,
            OrderId = order.Id,
            Type = 1, // Redemption
            Points = -request.PointsToRedeem,
            Description = $"Redeemed {request.PointsToRedeem} points for {discountAmount:N0}đ discount on Order ID {order.Id}",
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task RollbackLoyaltyForCancelledOrderAsync(int orderId)
    {
        var transactions = await _context.LoyaltyTransactions
            .Where(t => t.OrderId == orderId)
            .ToListAsync();

        if (!transactions.Any()) return;

        foreach (var tx in transactions)
        {
            var customer = await _context.Customers.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == tx.CustomerId);
            if (customer == null) continue;

            if (tx.Type == 0) // Rollback accumulation
            {
                customer.TotalPoints = Math.Max(0, customer.TotalPoints - tx.Points);
                customer.AvailablePoints = Math.Max(0, customer.AvailablePoints - tx.Points);

                _context.LoyaltyTransactions.Add(new LoyaltyTransaction
                {
                    CustomerId = customer.Id,
                    OrderId = orderId,
                    Type = 2, // Reversal
                    Points = -tx.Points,
                    Description = $"Reversed accumulation for cancelled Order ID {orderId}",
                    CreatedAt = DateTime.UtcNow
                });
            }
            else if (tx.Type == 1) // Rollback redemption (Return points)
            {
                var pointsToReturn = Math.Abs(tx.Points);
                customer.AvailablePoints += pointsToReturn;

                _context.LoyaltyTransactions.Add(new LoyaltyTransaction
                {
                    CustomerId = customer.Id,
                    OrderId = orderId,
                    Type = 2, // Reversal
                    Points = pointsToReturn,
                    Description = $"Returned redeemed points for cancelled Order ID {orderId}",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await _context.SaveChangesAsync();
    }
}

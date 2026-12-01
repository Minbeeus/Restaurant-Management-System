using Restaurant.Application.DTOs;

namespace Restaurant.Application.Interfaces;

public interface ILoyaltyService
{
    Task<CustomerDto?> GetCustomerByPhoneAsync(string phoneNumber);
    Task<List<CustomerDto>> GetAllCustomersAsync();
    Task<bool> DeactivateCustomerAsync(int customerId, CancellationToken cancellationToken);
    Task<bool> ReactivateCustomerAsync(int customerId, CancellationToken cancellationToken);
    Task<List<CustomerPointsHistoryEntry>> GetCustomerPointsHistoryAsync(int customerId, CancellationToken cancellationToken);
    Task<CustomerDto?> AdjustCustomerPointsAsync(int customerId, CustomerPointsAdjustmentRequest request,
        Guid operationId, CancellationToken cancellationToken);
    Task<CustomerDto> CreateCustomerAsync(CreateCustomerRequest request);
    Task AccumulatePointsAsync(int customerId, int orderId, decimal paidAmount);
    Task<bool> RedeemPointsAsync(int customerId, RedeemPointsRequest request);
    Task RollbackLoyaltyForCancelledOrderAsync(int orderId);
}

public interface IPaymentService
{
    Task<VietQrResponse> GenerateVietQrAsync(GenerateVietQrRequest request);
    Task<bool> ProcessSepayWebhookAsync(SepayWebhookPayload payload, string? signatureHeader, string? queryToken = null);
    Task<CashPaymentResponse> ProcessCashPaymentAsync(ProcessCashPaymentRequest request, int? processedByUserId = null);
    Task<bool> CheckPaymentStatusAsync(int orderId);
}

public interface ICancelOrderService
{
    Task<bool> CancelOrderAsync(int userId, int orderId, string reason);
}

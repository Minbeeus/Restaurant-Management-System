namespace Restaurant.Application.DTOs;

public sealed record CustomerPointsAdjustmentRequest(int? Points, int ExpectedAvailablePoints, string Reason)
{
    public const string IDEMPOTENCY_HEADER = "X-Idempotency-Key";
    public const int MAX_REASON_LENGTH = 500;
}

public class CustomerDto
{
    public int Id { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int TierId { get; set; }
    public string TierName { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public int TotalPoints { get; set; }
    public int AvailablePoints { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record CustomerPointsHistoryEntry(int Type, int Points, string? Description,
    int? PerformedByUserId, int? OrderId, DateTime CreatedAt);

public class CreateCustomerRequest
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class RedeemPointsRequest
{
    public int OrderId { get; set; }
    public int PointsToRedeem { get; set; }
}

public class GenerateVietQrRequest
{
    public int OrderId { get; set; }
    public string BankAccountNo { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AccountHolder { get; set; } = string.Empty;
}

public class VietQrResponse
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string SepayContent { get; set; } = string.Empty;
    public string QrImageUrl { get; set; } = string.Empty;
    public string SepayQrUrl { get; set; } = string.Empty;
    public string StaticQrUrl { get; set; } = string.Empty;
    public string BankAccountNo { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AccountHolder { get; set; } = string.Empty;
}

public class SepayWebhookPayload
{
    public long id { get; set; }
    public string? gateway { get; set; }
    public string? transactionDate { get; set; }
    public string? accountNumber { get; set; }
    public string? subAccount { get; set; }
    public string? code { get; set; }
    public string? content { get; set; }
    public string? transferType { get; set; }
    public decimal transferAmount { get; set; }
    public decimal accumulated { get; set; }
    public string? referenceCode { get; set; }
    public string? referenceNum { get; set; }
    public string? description { get; set; }
}

public class CancelOrderRequest
{
    public int OrderId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? ManagerPin { get; set; }
}

public class ProcessCashPaymentRequest
{
    public int OrderId { get; set; }
    public decimal CashReceived { get; set; }
    public int? CustomerId { get; set; }
    public string? VoucherCode { get; set; }
    public string? IdempotencyKey { get; set; }
    public int PaymentMethod { get; set; } = 0; // 0 = Cash, 1 = BankTransfer
}

public class CashPaymentResponse
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal CashReceived { get; set; }
    public decimal ChangeAmount { get; set; }
    public DateTime CompletedAt { get; set; }
}

public class CreateVoucherRequest
{
    public string Code { get; set; } = string.Empty;
    public string DiscountType { get; set; } = "Percentage";
    public decimal DiscountValue { get; set; }
    public decimal? MinOrderAmount { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime EndDate { get; set; } = DateTime.UtcNow.AddDays(30);
    public int UsageLimit { get; set; } = 100;
    public bool IsActive { get; set; } = true;
}

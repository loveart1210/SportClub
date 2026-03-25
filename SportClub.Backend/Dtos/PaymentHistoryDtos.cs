using SportClub.Backend.Models;

namespace SportClub.Backend.Dtos;

public class PaymentHistoryListResponse
{
    public int PaymentId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public decimal OrderAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string PaymentMethodText { get; set; } = string.Empty;
    public int ProcessedByAccountId { get; set; }
    public string ProcessedBy { get; set; } = string.Empty;
    public PaymentStatus StatusEnum { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class PaymentHistoryDetailResponse
{
    public int PaymentHistoryId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public int PackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public decimal OrderAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string PaymentMethodText { get; set; } = string.Empty;
    public int ProcessedByAccountId { get; set; }
    public string ProcessedBy { get; set; } = string.Empty;
    public PaymentStatus StatusEnum { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreatePaymentHistoryRequest
{
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public int ProcessedByAccountId { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
}

public class UpdatePaymentHistoryStatusRequest
{
    public PaymentStatus Status { get; set; }
}

public class UpdatePaymentHistoryDetailRequest
{
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
}

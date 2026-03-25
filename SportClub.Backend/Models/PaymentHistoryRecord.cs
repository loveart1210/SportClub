namespace SportClub.Backend.Models;

public class PaymentHistoryRecord
{
    public int PaymentHistoryId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal OrderAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public int ProcessedByAccountId { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Member Member { get; set; } = null!;
    public ClubPackage Package { get; set; } = null!;
    public Account ProcessedBy { get; set; } = null!;
    public MemberPackageRecord? MemberPackage { get; set; }
    public ICollection<PaymentTransactionRecord> Transactions { get; set; } = new List<PaymentTransactionRecord>();
}

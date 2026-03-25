namespace SportClub.Backend.Models;

public class PTCommissionEarning
{
    public int PTCommissionEarningId { get; set; }
    public int PtId { get; set; }
    public int MemberId { get; set; }
    public int PackageId { get; set; }
    public int PaymentHistoryId { get; set; }
    public decimal CommissionPercentSnapshot { get; set; }
    public decimal PaymentAmountSnapshot { get; set; }
    public decimal CommissionAmount { get; set; }
    public string CommissionMonth { get; set; } = string.Empty;
    public DateTime? CommissionEarnedAt { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public Pt Pt { get; set; } = null!;
    public Member Member { get; set; } = null!;
    public ClubPackage Package { get; set; } = null!;
    public PaymentHistoryRecord PaymentHistory { get; set; } = null!;
}

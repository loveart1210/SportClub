namespace SportClub.Backend.Models;

public class PackagePTCommissionPolicy
{
    public int PackagePTCommissionPolicyId { get; set; }
    public int PackageId { get; set; }
    public decimal CommissionPercent { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ClubPackage Package { get; set; } = null!;
}

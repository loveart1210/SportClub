using SportClub.Backend.Models;

namespace SportClub.Backend.Dtos;

public class MemberPackageListResponse
{
    public int MemberPackageId { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public int PackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public int PaymentHistoryId { get; set; }
    public decimal PackagePriceSnapshot { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public int TotalSessions { get; set; }
    public int UsedSessions { get; set; }
    public int RemainingSessions { get; set; }
    public MemberPackageStatus StatusEnum { get; set; }
    public string Status { get; set; } = string.Empty;
}

namespace SportClub.Backend.Models;

public class MemberPackagePTAssignment
{
    public int MemberPackagePTAssignmentId { get; set; }
    public int MemberPackageId { get; set; }
    public int PtId { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public MemberPackageRecord MemberPackage { get; set; } = null!;
    public Pt Pt { get; set; } = null!;
}

using System;

namespace SportClub.UI.Models
{
    public class MemberPackage
    {
        public int MemberPackageId { get; set; }
        public int MemberId { get; set; }
        public int PackageId { get; set; }
        public int PaymentHistoryId { get; set; }
        public decimal PackagePriceSnapshot { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public int UsedSessions { get; set; }
        public int TotalSessions { get; set; }
        public int RemainingSessions { get; set; }
        public MemberPackageStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public Member Member { get; set; } = null!;
        public Package Package { get; set; } = null!;
        public PaymentHistory PaymentHistory { get; set; } = null!;
    }
}

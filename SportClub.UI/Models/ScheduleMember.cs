using System;

namespace SportClub.UI.Models
{
    public class ScheduleMember
    {
        public int ScheduleMemberId { get; set; }
        public int AttendanceSessionId { get; set; }
        public int MemberId { get; set; }
        public int MemberPackageId { get; set; }
        public int AssignedPTId { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
        public int? ReceptionistCheckInBy { get; set; }
        public int? ReceptionistCheckOutBy { get; set; }
        public DateTime EnrolledAt { get; set; }
        public ScheduleMemberStatus Status { get; set; }

        public Schedule Schedule { get; set; } = null!;
        public Member Member { get; set; } = null!;
    }
}


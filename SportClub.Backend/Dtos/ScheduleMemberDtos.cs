namespace SportClub.Backend.Dtos;

public class ScheduleMemberListResponse
{
    public int ScheduleMemberId { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? MemberPhone { get; set; }
    public int AttendanceSessionId { get; set; }
    public int SessionPtId { get; set; }
    public string SessionPtName { get; set; } = string.Empty;
    public int MemberPackageId { get; set; }
    public int? AssignedPTId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string PtName { get; set; } = string.Empty;
    public string SessionDate { get; set; } = string.Empty;
    public string TimeRange { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public int? ReceptionistCheckInBy { get; set; }
    public string? ReceptionistCheckInName { get; set; }
    public int? ReceptionistCheckOutBy { get; set; }
    public string? ReceptionistCheckOutName { get; set; }
    public DateTime EnrolledAt { get; set; }
}

public class ScheduleMemberDetailResponse
{
    public int ScheduleMemberId { get; set; }
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? MemberPhone { get; set; }
    public int SessionPtId { get; set; }
    public string SessionPtName { get; set; } = string.Empty;
    public int MemberPackageId { get; set; }
    public int? AssignedPTId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public string PtName { get; set; } = string.Empty;
    public string SessionDate { get; set; } = string.Empty;
    public string TimeRange { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public int? ReceptionistCheckInBy { get; set; }
    public string? ReceptionistCheckInName { get; set; }
    public int? ReceptionistCheckOutBy { get; set; }
    public string? ReceptionistCheckOutName { get; set; }
    public DateTime EnrolledAt { get; set; }
}

public class CreateScheduleMemberRequest
{
    public int MemberId { get; set; }
    public int AttendanceSessionId { get; set; }
    public int MemberPackageId { get; set; }
    public int AssignedPTId { get; set; }
}

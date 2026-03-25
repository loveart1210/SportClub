using SportClub.Backend.Models;

namespace SportClub.Backend.Dtos;

public class ScheduleListResponse
{
    public int AttendanceSessionId { get; set; }
    public int PtId { get; set; }
    public string? PackageName { get; set; }
    public string PtName { get; set; } = string.Empty;
    public string SessionDate { get; set; } = string.Empty;
    public string TimeRange { get; set; } = string.Empty;
    public ScheduleStatus StatusEnum { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CreateScheduleRequest
{
    public int PTId { get; set; }
    public string SessionDate { get; set; } = string.Empty;
    public ScheduleStatus Status { get; set; } = ScheduleStatus.Draft;
    public string? Notes { get; set; }
}

public class PtAttendanceDailyRowResponse
{
    public int PtId { get; set; }
    public string PtName { get; set; } = string.Empty;
    public string? PtPhoneNumber { get; set; }
    public int? AttendanceSessionId { get; set; }
    public string SessionDate { get; set; } = string.Empty;
    public string Status { get; set; } = "Chưa check-in";
    public bool CanCheckIn { get; set; }
    public bool CanCheckOut { get; set; }
}

public class EnsureAttendanceSessionRequest
{
    public int PtId { get; set; }
    public string SessionDate { get; set; } = string.Empty;
}

public class EnsureAttendanceSessionResponse
{
    public int AttendanceSessionId { get; set; }
    public int PtId { get; set; }
    public string SessionDate { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class PtAttendanceActionRequest
{
    public int PtId { get; set; }
    public string SessionDate { get; set; } = string.Empty;
    public int? AccountId { get; set; }
}

public class AttendanceSessionDetailResponse
{
    public int AttendanceSessionId { get; set; }
    public int PtId { get; set; }
    public string PtName { get; set; } = string.Empty;
    public string? PtPhoneNumber { get; set; }
    public string SessionDate { get; set; } = string.Empty;
    public string Status { get; set; } = "Chưa check-in";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public bool CanCheckIn { get; set; }
    public bool CanCheckOut { get; set; }
}

namespace SportClub.Backend.Models;

public class TrainingSchedule
{
    public int AttendanceSessionId { get; set; }
    public int PTId { get; set; }
    public DateOnly SessionDate { get; set; }
    public ScheduleStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }

    public Pt PT { get; set; } = null!;
    public ICollection<ScheduleMemberRow> ScheduleMembers { get; set; } = new List<ScheduleMemberRow>();
}

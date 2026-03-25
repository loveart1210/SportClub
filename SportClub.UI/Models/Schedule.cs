using System;
using System.Collections.Generic;

namespace SportClub.UI.Models
{
    public class Schedule
    {
        public int AttendanceSessionId { get; set; }
        public int? PackageId { get; set; }
        public int PTId { get; set; }

        public DateOnly SessionDate { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public ScheduleStatus Status { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public Package? Package { get; set; }
        public PT PT { get; set; } = null!;
        public ICollection<ScheduleMember> ScheduleMembers { get; set; } = new List<ScheduleMember>();
    }
}


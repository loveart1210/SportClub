using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SchedulesController(BackendDbContext context) : ControllerBase
{
    [HttpGet("by-date")]
    public async Task<ActionResult<List<PtAttendanceDailyRowResponse>>> GetByDate(
        [FromQuery] string? sessionDate,
        CancellationToken cancellationToken = default)
    {
        if (!DateOnly.TryParse(sessionDate, out var date))
        {
            date = DateOnly.FromDateTime(DateTime.Today);
        }

        // Some legacy rows may contain NULL for FK `AttendanceSessions.PTId`.
        // To avoid reading NULL into CLR `int`, inner-join to `PTs` and take the PT id from `PTs` (INNER JOIN drops NULL rows).
        var sessionsOnDate = await context.AttendanceSessions
            .AsNoTracking()
            .Where(s => s.SessionDate == date)
            .Join(
                context.Pts.AsNoTracking().Where(p => p.IsActive),
                s => s.PTId,
                p => p.PtId,
                (s, p) => new
                {
                    PtId = p.PtId,
                    s.AttendanceSessionId,
                    s.CheckInAt,
                    s.CheckOutAt,
                    s.Status
                })
            .ToDictionaryAsync(
                x => x.PtId,
                x => x,
                cancellationToken);

        var ptsFromDb = await context.Pts
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.PtId)
            .ToListAsync(cancellationToken);

        var pts = ptsFromDb.Select(p =>
        {
            var hasSession = sessionsOnDate.TryGetValue(p.PtId, out var session);
            var isToday = date == DateOnly.FromDateTime(DateTime.Today);
            return new PtAttendanceDailyRowResponse
            {
                PtId = p.PtId,
                PtName = p.FullName,
                PtPhoneNumber = p.PhoneNumber,
                AttendanceSessionId = hasSession ? session!.AttendanceSessionId : null,
                SessionDate = date.ToString("yyyy-MM-dd"),
                Status = hasSession ? FormatPtAttendanceStatus(session!.CheckInAt, session!.CheckOutAt, session!.Status) : "Chưa check-in",
                CanCheckIn = isToday && (!hasSession || !session!.CheckInAt.HasValue),
                CanCheckOut = isToday && hasSession && session!.CheckInAt.HasValue && !session!.CheckOutAt.HasValue
            };
        }).ToList();

        return Ok(pts);
    }

    [HttpGet]
    public async Task<ActionResult<List<ScheduleListResponse>>> GetSchedules(
        [FromQuery] string? searchTerm,
        [FromQuery] int? ptId,
        [FromQuery] ScheduleStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = context.AttendanceSessions
            .AsNoTracking()
            .Include(s => s.PT)
            .Where(s => s.PT.IsActive)
            .AsQueryable();

        var term = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            if (int.TryParse(term, out var sid))
            {
                query = query.Where(s => s.AttendanceSessionId == sid);
            }
            else
            {
                query = query.Where(s => s.PT.FullName.Contains(term));
            }
        }

        if (ptId is > 0)
        {
            query = query.Where(s => s.PTId == ptId);
        }

        if (status is not null)
        {
            query = query.Where(s => s.Status == status);
        }

        var list = await query
            .OrderByDescending(s => s.AttendanceSessionId)
            .Select(s => new ScheduleListResponse
            {
                AttendanceSessionId = s.AttendanceSessionId,
                PtId = s.PTId,
                PackageName = null,
                PtName = s.PT.FullName,
                SessionDate = s.SessionDate.ToString("yyyy-MM-dd"),
                TimeRange = "-",
                StatusEnum = s.Status,
                Status = FormatScheduleStatus(s.Status)
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<ScheduleListResponse>> Create([FromBody] CreateScheduleRequest request, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParse(request.SessionDate, out var sessionDate))
        {
            return BadRequest("Ngày không hợp lệ (yyyy-MM-dd).");
        }

        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PTId && p.IsActive, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
        }

        var entity = new TrainingSchedule
        {
            PTId = request.PTId,
            SessionDate = sessionDate,
            Status = request.Status,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CheckInAt = null,
            CheckOutAt = null,
            CreatedAt = DateTime.Now
        };

        context.AttendanceSessions.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        var row = await context.AttendanceSessions
            .AsNoTracking()
            .Include(s => s.PT)
            .Where(s => s.AttendanceSessionId == entity.AttendanceSessionId)
            .Select(s => new ScheduleListResponse
            {
                AttendanceSessionId = s.AttendanceSessionId,
                PtId = s.PTId,
                PackageName = null,
                PtName = s.PT.FullName,
                SessionDate = s.SessionDate.ToString("yyyy-MM-dd"),
                TimeRange = "-",
                StatusEnum = s.Status,
                Status = FormatScheduleStatus(s.Status)
            })
            .FirstAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, row);
    }

    [HttpPut("{attendanceSessionId:int}/status")]
    public async Task<ActionResult> UpdateStatus(int attendanceSessionId, [FromBody] UpdateAttendanceSessionStatusRequest request, CancellationToken cancellationToken)
    {
        var session = await context.AttendanceSessions.FirstOrDefaultAsync(s => s.AttendanceSessionId == attendanceSessionId, cancellationToken);
        if (session is null)
        {
            return NotFound("Không tìm thấy phiên chấm công.");
        }

        session.Status = request.Status;
        session.UpdatedAt = DateTime.Now;
        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("ensure-session")]
    public async Task<ActionResult<EnsureAttendanceSessionResponse>> EnsureSession(
        [FromBody] EnsureAttendanceSessionRequest request,
        CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParse(request.SessionDate, out var sessionDate))
        {
            return BadRequest("SessionDate không hợp lệ (yyyy-MM-dd).");
        }

        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PtId && p.IsActive, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
        }

        var session = await context.AttendanceSessions
            .FirstOrDefaultAsync(s => s.PTId == request.PtId && s.SessionDate == sessionDate, cancellationToken);

        if (session is null)
        {
            session = new TrainingSchedule
            {
                PTId = request.PtId,
                SessionDate = sessionDate,
                Status = ScheduleStatus.ReadyForCheckIn,
                CheckInAt = null,
                CheckOutAt = null,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            context.AttendanceSessions.Add(session);
            await context.SaveChangesAsync(cancellationToken);
        }

        return Ok(new EnsureAttendanceSessionResponse
        {
            AttendanceSessionId = session.AttendanceSessionId,
            PtId = session.PTId,
            SessionDate = session.SessionDate.ToString("yyyy-MM-dd"),
            Status = FormatPtAttendanceStatus(session)
        });
    }

    [HttpGet("{attendanceSessionId:int}/detail")]
    public async Task<ActionResult<AttendanceSessionDetailResponse>> GetDetail(int attendanceSessionId, CancellationToken cancellationToken = default)
    {
        var session = await context.AttendanceSessions
            .AsNoTracking()
            .Include(s => s.PT)
            .FirstOrDefaultAsync(s => s.AttendanceSessionId == attendanceSessionId, cancellationToken);
        if (session is null)
        {
            return NotFound("Không tìm thấy phiên chấm công.");
        }

        if (!session.PT.IsActive)
        {
            return NotFound("Không tìm thấy phiên chấm công.");
        }

        return Ok(ToDetailResponse(session));
    }

    [HttpPut("pt-attendance/check-in")]
    public async Task<ActionResult> CheckInPtAttendance([FromBody] PtAttendanceActionRequest request, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParse(request.SessionDate, out var sessionDate))
        {
            return BadRequest("SessionDate không hợp lệ (yyyy-MM-dd).");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (sessionDate != today)
        {
            return BadRequest("Chỉ được check-in trong ngày hiện tại.");
        }

        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PtId && p.IsActive, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
        }

        var session = await context.AttendanceSessions
            .FirstOrDefaultAsync(s => s.PTId == request.PtId && s.SessionDate == sessionDate, cancellationToken);

        if (session is null)
        {
            session = new TrainingSchedule
            {
                PTId = request.PtId,
                SessionDate = sessionDate,
                Status = ScheduleStatus.CheckingIn,
                CheckInAt = DateTime.Now,
                CheckOutAt = null,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            context.AttendanceSessions.Add(session);
            await context.SaveChangesAsync(cancellationToken);
            await context.Entry(session).Reference(s => s.PT).LoadAsync(cancellationToken);
            return Ok(ToDetailResponse(session));
        }

        if (session.CheckOutAt.HasValue)
        {
            return BadRequest("Phiên này đã check-out, không thể check-in lại.");
        }

        if (session.CheckInAt.HasValue)
        {
            return BadRequest("PT đã check-in rồi.");
        }

        session.CheckInAt = DateTime.Now;
        session.Status = ScheduleStatus.CheckingIn;
        session.UpdatedAt = DateTime.Now;
        await context.SaveChangesAsync(cancellationToken);
        await context.Entry(session).Reference(s => s.PT).LoadAsync(cancellationToken);
        return Ok(ToDetailResponse(session));
    }

    [HttpPut("pt-attendance/check-out")]
    public async Task<ActionResult> CheckOutPtAttendance([FromBody] PtAttendanceActionRequest request, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParse(request.SessionDate, out var sessionDate))
        {
            return BadRequest("SessionDate không hợp lệ (yyyy-MM-dd).");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (sessionDate != today)
        {
            return BadRequest("Chỉ được check-out trong ngày hiện tại.");
        }

        var session = await context.AttendanceSessions
            .Include(s => s.PT)
            .FirstOrDefaultAsync(s => s.PTId == request.PtId && s.SessionDate == sessionDate, cancellationToken);
        if (session is null)
        {
            return BadRequest("Chưa có phiên chấm công để check-out.");
        }

        if (!session.PT.IsActive)
        {
            return BadRequest("PT đã ngừng hoạt động, không thể check-out phiên này.");
        }

        if (!session.CheckInAt.HasValue)
        {
            return BadRequest("PT chưa check-in, không thể check-out.");
        }

        if (session.CheckOutAt.HasValue)
        {
            return BadRequest("PT đã check-out rồi.");
        }

        session.CheckOutAt = DateTime.Now;
        session.Status = ScheduleStatus.CheckedOut;
        session.UpdatedAt = DateTime.Now;
        await context.SaveChangesAsync(cancellationToken);
        await context.Entry(session).Reference(s => s.PT).LoadAsync(cancellationToken);
        return Ok(ToDetailResponse(session));
    }

    private static AttendanceSessionDetailResponse ToDetailResponse(TrainingSchedule session)
    {
        var isToday = session.SessionDate == DateOnly.FromDateTime(DateTime.Today);
        var canCheckIn = isToday && !session.CheckInAt.HasValue && !session.CheckOutAt.HasValue;
        var canCheckOut = isToday && session.CheckInAt.HasValue && !session.CheckOutAt.HasValue;
        return new AttendanceSessionDetailResponse
        {
            AttendanceSessionId = session.AttendanceSessionId,
            PtId = session.PTId,
            PtName = session.PT.FullName,
            PtPhoneNumber = session.PT.PhoneNumber,
            SessionDate = session.SessionDate.ToString("yyyy-MM-dd"),
            Status = FormatPtAttendanceStatus(session),
            Notes = session.Notes,
            CreatedAt = session.CreatedAt,
            UpdatedAt = session.UpdatedAt,
            CheckInAt = session.CheckInAt,
            CheckOutAt = session.CheckOutAt,
            CanCheckIn = canCheckIn,
            CanCheckOut = canCheckOut
        };
    }

    private static string FormatPtAttendanceStatus(TrainingSchedule session)
    {
        if (session.CheckOutAt.HasValue || session.Status == ScheduleStatus.CheckedOut)
        {
            return "Đã check-out";
        }

        if (session.CheckInAt.HasValue || session.Status == ScheduleStatus.CheckingIn)
        {
            return "Đã check-in";
        }

        return "Chưa check-in";
    }

    private static string FormatPtAttendanceStatus(DateTime? checkInAt, DateTime? checkOutAt, ScheduleStatus status)
    {
        if (checkOutAt.HasValue || status == ScheduleStatus.CheckedOut)
        {
            return "Đã check-out";
        }

        if (checkInAt.HasValue || status == ScheduleStatus.CheckingIn)
        {
            return "Đã check-in";
        }

        return "Chưa check-in";
    }

    private static string FormatScheduleStatus(ScheduleStatus s) => s switch
    {
        ScheduleStatus.Draft => "Nháp",
        ScheduleStatus.ReadyForCheckIn => "Sẵn sàng check-in",
        ScheduleStatus.CheckingIn => "Đang check-in",
        ScheduleStatus.CheckedOut => "Đã check-out",
        ScheduleStatus.Closed => "Đã chốt phiên",
        ScheduleStatus.Voided => "Vô hiệu",
        _ => s.ToString()
    };
}

public class UpdateAttendanceSessionStatusRequest
{
    public ScheduleStatus Status { get; set; }
}

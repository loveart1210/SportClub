using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;
using SportClub.Backend.Services;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/member-training-schedules")]
[Route("api/[controller]")]
public class ScheduleMembersController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ScheduleMemberListResponse>>> GetList(
        [FromQuery] int? memberId,
        [FromQuery] int? attendanceSessionId,
        CancellationToken cancellationToken = default)
    {
        var query = context.ScheduleMembers
            .AsNoTracking()
            .Include(sm => sm.Member)
            .Include(sm => sm.Schedule)
            .ThenInclude(s => s.PT)
            .Include(sm => sm.MemberPackage)
            .ThenInclude(mp => mp.Package)
            .Include(sm => sm.CheckInReceptionist)
            .Include(sm => sm.CheckOutReceptionist)
            .Where(sm => sm.Member.IsActive && sm.Schedule.PT.IsActive)
            .AsQueryable();

        if (memberId is > 0)
        {
            query = query.Where(sm => sm.MemberId == memberId);
        }

        if (attendanceSessionId is > 0)
        {
            query = query.Where(sm => sm.AttendanceSessionId == attendanceSessionId);
        }

        var list = await query
            .OrderByDescending(sm => sm.EnrolledAt)
            .Select(sm => new ScheduleMemberListResponse
            {
                ScheduleMemberId = sm.ScheduleMemberId,
                MemberId = sm.MemberId,
                MemberName = sm.Member.FullName,
                MemberPhone = sm.Member.PhoneNumber,
                AttendanceSessionId = sm.AttendanceSessionId,
                SessionPtId = sm.Schedule.PTId,
                SessionPtName = sm.Schedule.PT.FullName,
                MemberPackageId = sm.MemberPackageId,
                AssignedPTId = sm.AssignedPTId,
                PackageName = sm.MemberPackage.Package.PackageName,
                PtName = sm.Schedule.PT.FullName,
                SessionDate = sm.Schedule.SessionDate.ToString("yyyy-MM-dd"),
                TimeRange = "-",
                Status = FormatMemberStatus(sm.Status),
                CheckInAt = sm.CheckInAt,
                CheckOutAt = sm.CheckOutAt,
                ReceptionistCheckInBy = sm.ReceptionistCheckInBy,
                ReceptionistCheckInName = sm.CheckInReceptionist != null ? sm.CheckInReceptionist.FullName : null,
                ReceptionistCheckOutBy = sm.ReceptionistCheckOutBy,
                ReceptionistCheckOutName = sm.CheckOutReceptionist != null ? sm.CheckOutReceptionist.FullName : null,
                EnrolledAt = sm.EnrolledAt
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("{scheduleMemberId:int}")]
    public async Task<ActionResult<ScheduleMemberDetailResponse>> GetDetail(int scheduleMemberId, CancellationToken cancellationToken = default)
    {
        var row = await context.ScheduleMembers
            .AsNoTracking()
            .Include(sm => sm.Member)
            .Include(sm => sm.Schedule)
            .ThenInclude(s => s.PT)
            .Include(sm => sm.MemberPackage)
            .ThenInclude(mp => mp.Package)
            .Include(sm => sm.CheckInReceptionist)
            .Include(sm => sm.CheckOutReceptionist)
            .Where(sm => sm.ScheduleMemberId == scheduleMemberId)
            .Where(sm => sm.Member.IsActive && sm.Schedule.PT.IsActive)
            .Select(sm => new ScheduleMemberDetailResponse
            {
                ScheduleMemberId = sm.ScheduleMemberId,
                MemberId = sm.MemberId,
                MemberName = sm.Member.FullName,
                MemberPhone = sm.Member.PhoneNumber,
                SessionPtId = sm.Schedule.PTId,
                SessionPtName = sm.Schedule.PT.FullName,
                MemberPackageId = sm.MemberPackageId,
                AssignedPTId = sm.AssignedPTId,
                PackageName = sm.MemberPackage.Package.PackageName,
                PtName = sm.Schedule.PT.FullName,
                SessionDate = sm.Schedule.SessionDate.ToString("yyyy-MM-dd"),
                TimeRange = "-",
                Status = FormatMemberStatus(sm.Status),
                CheckInAt = sm.CheckInAt,
                CheckOutAt = sm.CheckOutAt,
                ReceptionistCheckInBy = sm.ReceptionistCheckInBy,
                ReceptionistCheckInName = sm.CheckInReceptionist != null ? sm.CheckInReceptionist.FullName : null,
                ReceptionistCheckOutBy = sm.ReceptionistCheckOutBy,
                ReceptionistCheckOutName = sm.CheckOutReceptionist != null ? sm.CheckOutReceptionist.FullName : null,
                EnrolledAt = sm.EnrolledAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return NotFound("Không tìm thấy lịch tập member.");
        }

        return Ok(row);
    }

    [HttpPost]
    public async Task<ActionResult> Enroll([FromBody] CreateScheduleMemberRequest request, CancellationToken cancellationToken)
    {
        var exists = await context.ScheduleMembers
            .AnyAsync(sm => sm.MemberId == request.MemberId && sm.AttendanceSessionId == request.AttendanceSessionId, cancellationToken);
        if (exists)
        {
            return Conflict("Member đã ghi danh lịch này.");
        }

        var schedule = await context.AttendanceSessions
            .Include(s => s.PT)
            .FirstOrDefaultAsync(s => s.AttendanceSessionId == request.AttendanceSessionId, cancellationToken);

        if (schedule is null)
        {
            return NotFound("Không tìm thấy lịch.");
        }

        var memberExists = await context.Members.AnyAsync(m => m.MemberId == request.MemberId && m.IsActive, cancellationToken);
        if (!memberExists)
        {
            return BadRequest("Member không tồn tại hoặc đã ngừng hoạt động.");
        }

        var memberPackageExists = await context.MemberPackages
            .AnyAsync(mp => mp.MemberPackageId == request.MemberPackageId && mp.MemberId == request.MemberId, cancellationToken);
        if (!memberPackageExists)
        {
            return BadRequest("MemberPackage không hợp lệ.");
        }

        var assignedPtExists = await context.Pts.AnyAsync(p => p.PtId == request.AssignedPTId && p.IsActive, cancellationToken);
        if (!assignedPtExists)
        {
            return BadRequest("PT được chỉ định không tồn tại hoặc đã ngừng hoạt động.");
        }

        if (!schedule.PT.IsActive)
        {
            return BadRequest("Phiên chấm công thuộc PT đã ngừng hoạt động.");
        }

        if (schedule.PTId != request.AssignedPTId)
        {
            return BadRequest("PT của member phải khớp PT phụ trách phiên chấm công.");
        }

        var enrolledAt = DateTime.Now;
        context.ScheduleMembers.Add(new ScheduleMemberRow
        {
            MemberId = request.MemberId,
            AttendanceSessionId = request.AttendanceSessionId,
            MemberPackageId = request.MemberPackageId,
            AssignedPTId = request.AssignedPTId,
            EnrolledAt = enrolledAt,
            Status = ScheduleMemberStatus.Booked
        });

        await context.SaveChangesAsync(cancellationToken);
        await PtCommissionEarningSync.AfterFirstMemberScheduleSavedAsync(
            context,
            request.MemberPackageId,
            request.AssignedPTId,
            enrolledAt,
            cancellationToken);
        return Ok();
    }

    [HttpDelete("{scheduleMemberId:int}")]
    public async Task<ActionResult> Delete(int scheduleMemberId, CancellationToken cancellationToken)
    {
        var row = await context.ScheduleMembers.FirstOrDefaultAsync(sm => sm.ScheduleMemberId == scheduleMemberId, cancellationToken);
        if (row is null)
        {
            return NotFound();
        }

        var memberPackageId = row.MemberPackageId;
        context.ScheduleMembers.Remove(row);
        await context.SaveChangesAsync(cancellationToken);
        await PtCommissionEarningSync.SyncCommissionByMemberPackageAsync(context, memberPackageId, cancellationToken);
        return NoContent();
    }

    [HttpPut("{scheduleMemberId:int}/check-in")]
    public async Task<ActionResult> CheckIn(int scheduleMemberId, [FromBody] AttendanceActionRequest request, CancellationToken cancellationToken)
    {
        var row = await context.ScheduleMembers
            .Include(sm => sm.Schedule)
            .FirstOrDefaultAsync(sm => sm.ScheduleMemberId == scheduleMemberId, cancellationToken);
        if (row is null)
        {
            return NotFound();
        }

        var receptionistExists = await context.Accounts.AnyAsync(
            a => a.AccountId == request.AccountId && a.IsActive,
            cancellationToken);
        if (!receptionistExists)
        {
            return BadRequest("Tài khoản lễ tân không tồn tại hoặc đã bị vô hiệu hóa.");
        }

        if (row.CheckInAt.HasValue)
        {
            return Conflict("Member này đã check-in, không thể check-in lại.");
        }

        row.CheckInAt = DateTime.Now;
        row.ReceptionistCheckInBy = request.AccountId;
        row.Status = ScheduleMemberStatus.CheckedIn;
        row.Schedule.Status = ScheduleStatus.CheckingIn;
        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPut("{scheduleMemberId:int}/check-out")]
    public async Task<ActionResult> CheckOut(int scheduleMemberId, [FromBody] AttendanceActionRequest request, CancellationToken cancellationToken)
    {
        var row = await context.ScheduleMembers
            .Include(sm => sm.Schedule)
            .FirstOrDefaultAsync(sm => sm.ScheduleMemberId == scheduleMemberId, cancellationToken);
        if (row is null)
        {
            return NotFound();
        }

        var receptionistExists = await context.Accounts.AnyAsync(
            a => a.AccountId == request.AccountId && a.IsActive,
            cancellationToken);
        if (!receptionistExists)
        {
            return BadRequest("Tài khoản lễ tân không tồn tại hoặc đã bị vô hiệu hóa.");
        }

        if (!row.CheckInAt.HasValue)
        {
            return Conflict("Member chưa check-in nên không thể check-out.");
        }

        if (row.CheckOutAt.HasValue)
        {
            return Conflict("Member này đã check-out, không thể check-out lại.");
        }

        row.CheckOutAt = DateTime.Now;
        row.ReceptionistCheckOutBy = request.AccountId;
        row.Status = ScheduleMemberStatus.CheckedOut;
        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    [HttpPut("{scheduleMemberId:int}/pt-confirm")]
    public async Task<ActionResult> PtConfirm(int scheduleMemberId, [FromBody] PtConfirmAttendanceRequest request, CancellationToken cancellationToken)
    {
        var row = await context.ScheduleMembers
            .Include(sm => sm.Schedule)
            .FirstOrDefaultAsync(sm => sm.ScheduleMemberId == scheduleMemberId, cancellationToken);
        if (row is null)
        {
            return NotFound();
        }

        if (row.AssignedPTId != request.PtId)
        {
            return BadRequest("PT xác nhận không khớp PT được gán.");
        }

        var ptActive = await context.Pts.AnyAsync(p => p.PtId == request.PtId && p.IsActive, cancellationToken);
        if (!ptActive)
        {
            return BadRequest("PT đã ngừng hoạt động, không thể xác nhận.");
        }

        var sessionRows = await context.ScheduleMembers
            .Where(sm => sm.AttendanceSessionId == row.AttendanceSessionId)
            .ToListAsync(cancellationToken);

        if (sessionRows.All(sm => sm.Status is ScheduleMemberStatus.CheckedOut or ScheduleMemberStatus.Absent or ScheduleMemberStatus.Cancelled))
        {
            row.Schedule.Status = ScheduleStatus.Closed;
        }
        else
        {
            row.Schedule.Status = ScheduleStatus.CheckedOut;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    private static string FormatMemberStatus(ScheduleMemberStatus s) => s switch
    {
        ScheduleMemberStatus.Booked => "Đã đặt lịch",
        ScheduleMemberStatus.CheckedIn => "Đã check-in",
        ScheduleMemberStatus.CheckedOut => "Đã check-out",
        ScheduleMemberStatus.Absent => "Vắng mặt",
        ScheduleMemberStatus.Cancelled => "Đã hủy",
        _ => s.ToString()
    };
}

public class AttendanceActionRequest
{
    public int AccountId { get; set; }
}

public class PtConfirmAttendanceRequest
{
    public int PtId { get; set; }
}

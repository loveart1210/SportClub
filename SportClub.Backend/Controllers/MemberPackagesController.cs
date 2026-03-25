using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MemberPackagesController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MemberPackageListResponse>>> GetList(
        [FromQuery] int? memberId,
        [FromQuery] int? packageId,
        [FromQuery] MemberPackageStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = context.MemberPackages
            .AsNoTracking()
            .Include(mp => mp.Member)
            .Include(mp => mp.Package)
            .Include(mp => mp.PaymentHistory)
            .Where(mp => mp.PaymentHistory.Status == PaymentStatus.Paid)
            .Where(mp => mp.Member.IsActive)
            .AsQueryable();

        if (memberId is > 0)
        {
            query = query.Where(mp => mp.MemberId == memberId);
        }

        if (packageId is > 0)
        {
            query = query.Where(mp => mp.PackageId == packageId);
        }

        if (status is not null)
        {
            query = query.Where(mp => mp.Status == status);
        }

        var items = await query
            .OrderByDescending(mp => mp.MemberPackageId)
            .Select(mp => new MemberPackageListResponse
            {
                MemberPackageId = mp.MemberPackageId,
                MemberId = mp.MemberId,
                MemberName = mp.Member.FullName,
                PackageId = mp.PackageId,
                PackageName = mp.Package.PackageName,
                PaymentHistoryId = mp.PaymentHistoryId,
                PackagePriceSnapshot = mp.PackagePriceSnapshot,
                StartDate = mp.StartDate.ToString("yyyy-MM-dd"),
                EndDate = mp.EndDate.ToString("yyyy-MM-dd"),
                TotalSessions = mp.TotalSessions,
                UsedSessions = mp.UsedSessions,
                RemainingSessions = mp.RemainingSessions,
                StatusEnum = mp.Status,
                Status = FormatStatus(mp.Status)
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    private static string FormatStatus(MemberPackageStatus status) => status switch
    {
        MemberPackageStatus.PendingActivation => "Chờ kích hoạt",
        MemberPackageStatus.Active => "Đang hiệu lực",
        MemberPackageStatus.Paused => "Tạm dừng",
        MemberPackageStatus.Completed => "Hoàn thành",
        MemberPackageStatus.Expired => "Hết hạn",
        MemberPackageStatus.Cancelled => "Đã hủy",
        MemberPackageStatus.Refunded => "Đã hoàn tiền",
        _ => status.ToString()
    };
}

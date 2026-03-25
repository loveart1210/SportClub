using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PTCommissionEarningsController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PTCommissionEarningResponse>>> GetList(
        [FromQuery] int? ptId,
        [FromQuery] string? commissionMonth,
        CancellationToken cancellationToken = default)
    {
        var query = context.PTCommissionEarnings
            .AsNoTracking()
            .Include(x => x.Pt)
            .Include(x => x.Member)
            .Include(x => x.Package)
            .Where(x => x.Pt.IsActive && x.Member.IsActive)
            .AsQueryable();

        if (ptId is > 0)
        {
            query = query.Where(x => x.PtId == ptId);
        }

        if (!string.IsNullOrWhiteSpace(commissionMonth))
        {
            query = query.Where(x => x.CommissionMonth == commissionMonth.Trim());
        }

        var rows = await query
            .OrderByDescending(x => x.PTCommissionEarningId)
            .Select(x => new PTCommissionEarningResponse
            {
                PTCommissionEarningId = x.PTCommissionEarningId,
                PtId = x.PtId,
                PtName = x.Pt.FullName,
                MemberId = x.MemberId,
                MemberName = x.Member.FullName,
                PackageId = x.PackageId,
                PackageName = x.Package.PackageName,
                PaymentHistoryId = x.PaymentHistoryId,
                CommissionPercentSnapshot = x.CommissionPercentSnapshot,
                PaymentAmountSnapshot = x.PaymentAmountSnapshot,
                CommissionAmount = x.CommissionAmount,
                CommissionMonth = x.CommissionMonth,
                CommissionEarnedAt = x.CommissionEarnedAt,
                Status = x.Status.ToString(),
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(rows);
    }
}

public class PTCommissionEarningResponse
{
    public int PTCommissionEarningId { get; set; }
    public int PtId { get; set; }
    public string PtName { get; set; } = string.Empty;
    public int MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public int PackageId { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public int PaymentHistoryId { get; set; }
    public decimal CommissionPercentSnapshot { get; set; }
    public decimal PaymentAmountSnapshot { get; set; }
    public decimal CommissionAmount { get; set; }
    public string CommissionMonth { get; set; } = string.Empty;
    public DateTime? CommissionEarnedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PTDailyBaseRatesController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PTDailyBaseRateResponse>>> GetList([FromQuery] int? ptId, CancellationToken cancellationToken = default)
    {
        var query = context.PTDailyBaseRates
            .AsNoTracking()
            .Include(x => x.Pt)
            .Where(x => x.Pt.IsActive)
            .AsQueryable();
        if (ptId is > 0)
        {
            query = query.Where(x => x.PtId == ptId);
        }

        var rows = await query.OrderByDescending(x => x.PTDailyBaseRateId)
            .Select(x => new PTDailyBaseRateResponse
            {
                PTDailyBaseRateId = x.PTDailyBaseRateId,
                PtId = x.PtId,
                BaseSalaryPerDay = x.BaseSalaryPerDay,
                EffectiveTo = x.EffectiveTo.HasValue ? x.EffectiveTo.Value.ToString("yyyy-MM-dd") : null,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            }).ToListAsync(cancellationToken);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<ActionResult> Upsert([FromBody] UpsertPTDailyBaseRateRequest request, CancellationToken cancellationToken)
    {
        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PtId && p.IsActive, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
        }

        await context.PTDailyBaseRates
            .Where(x => x.PtId == request.PtId && x.IsActive)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.IsActive, false)
                .SetProperty(x => x.UpdatedAt, DateTime.Now), cancellationToken);

        DateOnly? effectiveTo = null;
        if (!string.IsNullOrWhiteSpace(request.EffectiveTo))
        {
            if (!DateOnly.TryParse(request.EffectiveTo, out var parsed))
            {
                return BadRequest("EffectiveTo không hợp lệ (yyyy-MM-dd).");
            }

            effectiveTo = parsed;
        }

        context.PTDailyBaseRates.Add(new PTDailyBaseRate
        {
            PtId = request.PtId,
            BaseSalaryPerDay = request.BaseSalaryPerDay,
            EffectiveTo = effectiveTo,
            IsActive = true,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        });

        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }
}

public class PTDailyBaseRateResponse
{
    public int PTDailyBaseRateId { get; set; }
    public int PtId { get; set; }
    public decimal BaseSalaryPerDay { get; set; }
    public string? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpsertPTDailyBaseRateRequest
{
    public int PtId { get; set; }
    public decimal BaseSalaryPerDay { get; set; }
    public string? EffectiveTo { get; set; }
}

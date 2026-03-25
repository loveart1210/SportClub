using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PackagePTCommissionPoliciesController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PackagePTCommissionPolicyResponse>>> GetList([FromQuery] int? packageId, CancellationToken cancellationToken = default)
    {
        var query = context.PackagePTCommissionPolicies
            .AsNoTracking()
            .Include(x => x.Package)
            .ThenInclude(p => p.PT)
            .Where(x =>
                x.Package.PackageType == PackageType.Independent ||
                x.Package.PTId == null ||
                x.Package.PT!.IsActive)
            .AsQueryable();
        if (packageId is > 0)
        {
            query = query.Where(x => x.PackageId == packageId);
        }

        var rows = await query.OrderByDescending(x => x.PackagePTCommissionPolicyId)
            .Select(x => new PackagePTCommissionPolicyResponse
            {
                PackagePTCommissionPolicyId = x.PackagePTCommissionPolicyId,
                PackageId = x.PackageId,
                CommissionPercent = x.CommissionPercent,
                EffectiveTo = x.EffectiveTo.HasValue ? x.EffectiveTo.Value.ToString("yyyy-MM-dd") : null,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            }).ToListAsync(cancellationToken);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<ActionResult> Upsert([FromBody] UpsertPackagePTCommissionPolicyRequest request, CancellationToken cancellationToken)
    {
        if (request.CommissionPercent < 10m || request.CommissionPercent > 20m)
        {
            return BadRequest("Phần trăm hoa hồng phải nằm trong khoảng 10% đến 20%.");
        }

        var packageExists = await context.Packages.AnyAsync(p => p.PackageId == request.PackageId, cancellationToken);
        if (!packageExists)
        {
            return BadRequest("Gói tập không tồn tại.");
        }

        await context.PackagePTCommissionPolicies
            .Where(x => x.PackageId == request.PackageId && x.IsActive)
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

        context.PackagePTCommissionPolicies.Add(new PackagePTCommissionPolicy
        {
            PackageId = request.PackageId,
            CommissionPercent = request.CommissionPercent,
            EffectiveTo = effectiveTo,
            IsActive = true,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        });

        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }
}

public class PackagePTCommissionPolicyResponse
{
    public int PackagePTCommissionPolicyId { get; set; }
    public int PackageId { get; set; }
    public decimal CommissionPercent { get; set; }
    public string? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpsertPackagePTCommissionPolicyRequest
{
    public int PackageId { get; set; }
    public decimal CommissionPercent { get; set; }
    public string? EffectiveTo { get; set; }
}

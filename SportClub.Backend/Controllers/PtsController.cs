using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PtsController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PtResponse>>> GetPts(
        [FromQuery] string? searchTerm,
        [FromQuery] bool onlyActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Pts.AsQueryable();

        if (onlyActive)
        {
            query = query.Where(x => x.IsActive);
        }

        var normalizedSearchTerm = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearchTerm))
        {
            query = query.Where(x =>
                x.FullName.Contains(normalizedSearchTerm) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(normalizedSearchTerm)));
        }

        var pts = await query
            .OrderByDescending(x => x.PtId)
            .Select(x => ToResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(pts);
    }

    [HttpGet("{ptId:int}")]
    public async Task<ActionResult<PtResponse>> GetPtById(
        int ptId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var pt = await context.Pts
            .FirstOrDefaultAsync(x => x.PtId == ptId, cancellationToken);

        if (pt is null)
        {
            return NotFound($"Không tìm thấy PT có id={ptId}.");
        }

        if (!pt.IsActive && !includeInactive)
        {
            return NotFound($"Không tìm thấy PT có id={ptId}.");
        }

        return Ok(ToResponse(pt));
    }

    [HttpPost]
    public async Task<ActionResult<PtResponse>> CreatePt([FromBody] CreatePtRequest request, CancellationToken cancellationToken)
    {
        var pt = new Pt
        {
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth,
            PhoneNumber = NormalizeNullable(request.PhoneNumber),
            Email = NormalizeNullable(request.Email),
            CitizenId = NormalizeNullable(request.CitizenId),
            Address = NormalizeNullable(request.Address),
            CreatedAt = DateTime.Now,
            IsActive = true
        };

        context.Pts.Add(pt);
        await context.SaveChangesAsync(cancellationToken);

        var response = ToResponse(pt);
        return CreatedAtAction(nameof(GetPtById), new { ptId = response.PtId }, response);
    }

    [HttpPut("{ptId:int}")]
    public async Task<ActionResult<PtResponse>> UpdatePt(
        int ptId,
        [FromBody] UpdatePtRequest request,
        CancellationToken cancellationToken)
    {
        var pt = await context.Pts
            .FirstOrDefaultAsync(x => x.PtId == ptId, cancellationToken);

        if (pt is null)
        {
            return NotFound($"Không tìm thấy PT có id={ptId}.");
        }

        pt.FullName = request.FullName.Trim();
        pt.DateOfBirth = request.DateOfBirth;
        pt.PhoneNumber = NormalizeNullable(request.PhoneNumber);
        pt.Email = NormalizeNullable(request.Email);
        pt.CitizenId = NormalizeNullable(request.CitizenId);
        pt.Address = NormalizeNullable(request.Address);
        pt.IsActive = request.IsActive;

        await context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(pt));
    }

    private static PtResponse ToResponse(Pt pt)
    {
        return new PtResponse
        {
            PtId = pt.PtId,
            FullName = pt.FullName,
            DateOfBirth = pt.DateOfBirth,
            PhoneNumber = pt.PhoneNumber,
            Email = pt.Email,
            CitizenId = pt.CitizenId,
            Address = pt.Address,
            CreatedAt = pt.CreatedAt,
            IsActive = pt.IsActive
        };
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PackagesController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PackageResponse>>> GetPackages(
        [FromQuery] string? searchTerm,
        [FromQuery] int? ptId,
        [FromQuery] bool? noPtIncludedOnly,
        [FromQuery] bool? unassignedPtOnly,
        [FromQuery] PackageStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = context.Packages
            .AsNoTracking()
            .Include(p => p.PT)
            .AsQueryable();

        var term = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(p => p.PackageName.Contains(term));
        }

        if (noPtIncludedOnly == true)
        {
            query = query.Where(p => p.PackageType == PackageType.Independent);
        }
        else if (unassignedPtOnly == true)
        {
            query = query.Where(p => p.PackageType != PackageType.Independent && p.PTId == null);
        }
        else if (ptId is > 0)
        {
            query = query.Where(p => p.PTId == ptId);
        }

        if (status is not null)
        {
            query = query.Where(p => p.Status == status);
        }

        query = query.Where(p =>
            p.PackageType == PackageType.Independent ||
            p.PTId == null ||
            p.PT!.IsActive);

        var list = await query
            .OrderByDescending(p => p.PackageId)
            .Select(p => ToResponse(p))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("{packageId:int}")]
    public async Task<ActionResult<PackageResponse>> GetById(int packageId, CancellationToken cancellationToken)
    {
        var package = await context.Packages
            .AsNoTracking()
            .Include(p => p.PT)
            .FirstOrDefaultAsync(p => p.PackageId == packageId, cancellationToken);

        if (package is null)
        {
            return NotFound();
        }

        if (package.PackageType != PackageType.Independent &&
            package.PTId is > 0 &&
            package.PT is not null &&
            !package.PT.IsActive)
        {
            return NotFound();
        }

        return Ok(ToResponse(package));
    }

    [HttpPost]
    public async Task<ActionResult<PackageResponse>> Create([FromBody] CreatePackageRequest request, CancellationToken cancellationToken)
    {
        var name = request.PackageName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Tên gói không được để trống.");
        }

        ApplyIndependentPackageDefaults(request);

        var fieldError = ValidatePackageFields(
            request.PackagePrice,
            request.TrainingDays,
            request.PackageType);
        if (fieldError is not null)
        {
            return BadRequest(fieldError);
        }

        if (request.PTId is > 0)
        {
            var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PTId && p.IsActive, cancellationToken);
            if (!ptExists)
            {
                return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
            }
        }

        var entity = new ClubPackage
        {
            PackageName = name,
            PackageType = request.PackageType,
            PTId = request.PTId is > 0 ? request.PTId : null,
            PackagePrice = request.PackagePrice,
            TrainingDays = request.TrainingDays,
            Status = request.Status,
            CreatedAt = DateTime.Now
        };

        context.Packages.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        await context.Entry(entity).Reference(p => p.PT).LoadAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { packageId = entity.PackageId }, ToResponse(entity));
    }

    [HttpPut("{packageId:int}")]
    public async Task<ActionResult<PackageResponse>> Update(int packageId, [FromBody] UpdatePackageRequest request, CancellationToken cancellationToken)
    {
        var entity = await context.Packages
            .Include(p => p.PT)
            .FirstOrDefaultAsync(p => p.PackageId == packageId, cancellationToken);

        if (entity is null)
        {
            return NotFound();
        }

        var name = request.PackageName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Tên gói không được để trống.");
        }

        ApplyIndependentPackageDefaults(request);

        var fieldError = ValidatePackageFields(
            request.PackagePrice,
            request.TrainingDays,
            request.PackageType);
        if (fieldError is not null)
        {
            return BadRequest(fieldError);
        }

        if (request.PTId is > 0)
        {
            var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PTId && p.IsActive, cancellationToken);
            if (!ptExists)
            {
                return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
            }
        }

        entity.PackageName = name;
        entity.PackageType = request.PackageType;
        entity.PTId = request.PTId is > 0 ? request.PTId : null;
        entity.PackagePrice = request.PackagePrice;
        entity.TrainingDays = request.TrainingDays;
        entity.Status = request.Status;

        await context.SaveChangesAsync(cancellationToken);
        await context.Entry(entity).Reference(p => p.PT).LoadAsync(cancellationToken);
        return Ok(ToResponse(entity));
    }

    private static PackageResponse ToResponse(ClubPackage p)
    {
        return new PackageResponse
        {
            PackageId = p.PackageId,
            PackageName = p.PackageName,
            PackageTypeEnum = p.PackageType,
            PackageType = p.PackageType == PackageType.Independent ? "Độc lập" : "Có PT phụ trách",
            PTId = p.PTId,
            PtName = p.PackageType == PackageType.Independent ? "Không đi kèm PT" : p.PT?.FullName,
            PackagePrice = p.PackagePrice,
            TrainingDays = p.TrainingDays,
            StatusEnum = p.Status,
            Status = p.Status == PackageStatus.OnSale ? "Đang bán" : "Ngừng bán",
            CreatedAt = p.CreatedAt
        };
    }

    private static void ApplyIndependentPackageDefaults(CreatePackageRequest request)
    {
        if (request.PackageType != PackageType.Independent)
        {
            return;
        }

        request.PTId = null;
    }

    private static void ApplyIndependentPackageDefaults(UpdatePackageRequest request)
    {
        if (request.PackageType != PackageType.Independent)
        {
            return;
        }

        request.PTId = null;
    }

    private static string? ValidatePackageFields(
        decimal packagePrice,
        int trainingDays,
        PackageType _)
    {
        if (packagePrice < 0)
        {
            return "Giá gói không được âm.";
        }

        if (trainingDays < 1)
        {
            return "Số ngày tập phải ít nhất là 1.";
        }

        return null;
    }
}

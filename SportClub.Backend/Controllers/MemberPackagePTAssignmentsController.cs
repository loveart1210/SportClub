using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MemberPackagePTAssignmentsController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MemberPackagePTAssignmentResponse>>> GetList([FromQuery] int? memberPackageId, CancellationToken cancellationToken = default)
    {
        var query = context.MemberPackagePTAssignments
            .AsNoTracking()
            .Include(x => x.Pt)
            .Include(x => x.MemberPackage)
            .ThenInclude(mp => mp.Member)
            .Where(x => x.Pt.IsActive && x.MemberPackage.Member.IsActive)
            .AsQueryable();
        if (memberPackageId is > 0)
        {
            query = query.Where(x => x.MemberPackageId == memberPackageId);
        }

        var rows = await query.OrderByDescending(x => x.MemberPackagePTAssignmentId)
            .Select(x => new MemberPackagePTAssignmentResponse
            {
                MemberPackagePTAssignmentId = x.MemberPackagePTAssignmentId,
                MemberPackageId = x.MemberPackageId,
                PtId = x.PtId,
                AssignedAt = x.AssignedAt,
                UpdatedAt = x.UpdatedAt
            }).ToListAsync(cancellationToken);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<ActionResult> Upsert([FromBody] UpsertMemberPackagePTAssignmentRequest request, CancellationToken cancellationToken)
    {
        var memberPackage = await context.MemberPackages
            .Include(mp => mp.PaymentHistory)
            .FirstOrDefaultAsync(mp => mp.MemberPackageId == request.MemberPackageId, cancellationToken);
        if (memberPackage is null)
        {
            return BadRequest("MemberPackage không tồn tại.");
        }

        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PtId && p.IsActive, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại hoặc đã ngừng hoạt động.");
        }

        var assignment = await context.MemberPackagePTAssignments
            .FirstOrDefaultAsync(x => x.MemberPackageId == request.MemberPackageId, cancellationToken);

        if (assignment is null)
        {
            context.MemberPackagePTAssignments.Add(new MemberPackagePTAssignment
            {
                MemberPackageId = request.MemberPackageId,
                PtId = request.PtId,
                AssignedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }
        else
        {
            assignment.PtId = request.PtId;
            assignment.UpdatedAt = DateTime.Now;
        }

        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }
}

public class MemberPackagePTAssignmentResponse
{
    public int MemberPackagePTAssignmentId { get; set; }
    public int MemberPackageId { get; set; }
    public int PtId { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UpsertMemberPackagePTAssignmentRequest
{
    public int MemberPackageId { get; set; }
    public int PtId { get; set; }
}

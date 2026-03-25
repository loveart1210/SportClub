using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MembersController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<MemberResponse>>> GetMembers(
        [FromQuery] string? searchTerm,
        [FromQuery] bool onlyActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Members.AsQueryable();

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

        var members = await query
            .OrderByDescending(x => x.MemberId)
            .Select(x => ToResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(members);
    }

    [HttpGet("{memberId:int}")]
    public async Task<ActionResult<MemberResponse>> GetMemberById(
        int memberId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var member = await context.Members
            .FirstOrDefaultAsync(x => x.MemberId == memberId, cancellationToken);

        if (member is null)
        {
            return NotFound($"Không tìm thấy member có id={memberId}.");
        }

        if (!member.IsActive && !includeInactive)
        {
            return NotFound($"Không tìm thấy member có id={memberId}.");
        }

        return Ok(ToResponse(member));
    }

    [HttpPost]
    public async Task<ActionResult<MemberResponse>> CreateMember([FromBody] CreateMemberRequest request, CancellationToken cancellationToken)
    {
        var member = new Member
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

        context.Members.Add(member);
        await context.SaveChangesAsync(cancellationToken);

        var response = ToResponse(member);
        return CreatedAtAction(nameof(GetMemberById), new { memberId = response.MemberId }, response);
    }

    [HttpPut("{memberId:int}")]
    public async Task<ActionResult<MemberResponse>> UpdateMember(
        int memberId,
        [FromBody] UpdateMemberRequest request,
        CancellationToken cancellationToken)
    {
        var member = await context.Members
            .FirstOrDefaultAsync(x => x.MemberId == memberId, cancellationToken);

        if (member is null)
        {
            return NotFound($"Không tìm thấy member có id={memberId}.");
        }

        member.FullName = request.FullName.Trim();
        member.DateOfBirth = request.DateOfBirth;
        member.PhoneNumber = NormalizeNullable(request.PhoneNumber);
        member.Email = NormalizeNullable(request.Email);
        member.CitizenId = NormalizeNullable(request.CitizenId);
        member.Address = NormalizeNullable(request.Address);
        member.IsActive = request.IsActive;

        await context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(member));
    }

    private static MemberResponse ToResponse(Member member)
    {
        return new MemberResponse
        {
            MemberId = member.MemberId,
            FullName = member.FullName,
            DateOfBirth = member.DateOfBirth,
            PhoneNumber = member.PhoneNumber,
            Email = member.Email,
            CitizenId = member.CitizenId,
            Address = member.Address,
            CreatedAt = member.CreatedAt,
            IsActive = member.IsActive
        };
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

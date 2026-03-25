using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Dtos;
using SportClub.Backend.Helpers;
using SportClub.Backend.Models;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController(BackendDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AccountResponse>>> GetAccounts(
        [FromQuery] string? searchTerm,
        [FromQuery] bool onlyActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Accounts.AsQueryable();

        if (onlyActive)
        {
            query = query.Where(x => x.IsActive);
        }

        var normalizedSearchTerm = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearchTerm))
        {
            query = query.Where(x =>
                x.Username.Contains(normalizedSearchTerm) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(normalizedSearchTerm)));
        }

        var accounts = await query
            .OrderByDescending(x => x.AccountId)
            .Select(x => ToResponse(x))
            .ToListAsync(cancellationToken);

        return Ok(accounts);
    }

    [HttpGet("{accountId:int}")]
    public async Task<ActionResult<AccountResponse>> GetAccountById(
        int accountId,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts
            .FirstOrDefaultAsync(x => x.AccountId == accountId, cancellationToken);

        if (account is null)
        {
            return NotFound($"Không tìm thấy tài khoản có id={accountId}.");
        }

        if (!account.IsActive && !includeInactive)
        {
            return NotFound($"Không tìm thấy tài khoản có id={accountId}.");
        }

        return Ok(ToResponse(account));
    }

    [HttpPost]
    public async Task<ActionResult<AccountResponse>> CreateAccount(
        [FromBody] CreateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var fullName = request.FullName.Trim();
        var password = request.Password?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username))
        {
            return BadRequest("Username không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest("Họ tên không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return BadRequest("Mật khẩu không được để trống khi tạo tài khoản.");
        }

        var usernameExists = await context.Accounts
            .AnyAsync(x => x.Username == username, cancellationToken);
        if (usernameExists)
        {
            return Conflict("Username đã tồn tại.");
        }

        var account = new Account
        {
            Username = username,
            PasswordHash = PasswordHasher.HashPassword(password),
            FullName = fullName,
            DateOfBirth = request.DateOfBirth,
            PhoneNumber = NormalizeNullable(request.PhoneNumber),
            Email = NormalizeNullable(request.Email),
            CitizenId = NormalizeNullable(request.CitizenId),
            Address = NormalizeNullable(request.Address),
            Role = request.Role,
            CreatedAt = DateTime.Now,
            IsActive = true
        };

        context.Accounts.Add(account);
        await context.SaveChangesAsync(cancellationToken);

        var response = ToResponse(account);
        return CreatedAtAction(nameof(GetAccountById), new { accountId = response.AccountId }, response);
    }

    [HttpPut("{accountId:int}")]
    public async Task<ActionResult<AccountResponse>> UpdateAccount(
        int accountId,
        [FromBody] UpdateAccountRequest request,
        CancellationToken cancellationToken)
    {
        var account = await context.Accounts
            .FirstOrDefaultAsync(x => x.AccountId == accountId, cancellationToken);

        if (account is null)
        {
            return NotFound($"Không tìm thấy tài khoản có id={accountId}.");
        }

        var username = request.Username.Trim();
        var fullName = request.FullName.Trim();

        if (string.IsNullOrWhiteSpace(username))
        {
            return BadRequest("Username không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            return BadRequest("Họ tên không được để trống.");
        }

        var usernameTaken = await context.Accounts
            .AnyAsync(x => x.Username == username && x.AccountId != accountId, cancellationToken);
        if (usernameTaken)
        {
            return Conflict("Username đã tồn tại.");
        }

        account.Username = username;
        account.FullName = fullName;
        account.DateOfBirth = request.DateOfBirth;
        account.PhoneNumber = NormalizeNullable(request.PhoneNumber);
        account.Email = NormalizeNullable(request.Email);
        account.CitizenId = NormalizeNullable(request.CitizenId);
        account.Address = NormalizeNullable(request.Address);
        account.Role = request.Role;
        account.IsActive = request.IsActive;

        var newPassword = request.Password?.Trim();
        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            account.PasswordHash = PasswordHasher.HashPassword(newPassword);
        }

        await context.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(account));
    }

    private static AccountResponse ToResponse(Account account)
    {
        return new AccountResponse
        {
            AccountId = account.AccountId,
            Username = account.Username,
            FullName = account.FullName,
            DateOfBirth = account.DateOfBirth,
            PhoneNumber = account.PhoneNumber,
            Email = account.Email,
            CitizenId = account.CitizenId,
            Address = account.Address,
            Role = account.Role,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt
        };
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}

using SportClub.Backend.Models;

namespace SportClub.Backend.Dtos;

public class UpdateAccountRequest
{
    public string Username { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? CitizenId { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
}

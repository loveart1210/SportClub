namespace SportClub.Backend.Dtos;

public class UpdatePtRequest
{
    public string FullName { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? CitizenId { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
}

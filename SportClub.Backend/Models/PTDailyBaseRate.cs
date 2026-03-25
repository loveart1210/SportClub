namespace SportClub.Backend.Models;

public class PTDailyBaseRate
{
    public int PTDailyBaseRateId { get; set; }
    public int PtId { get; set; }
    public decimal BaseSalaryPerDay { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Pt Pt { get; set; } = null!;
}

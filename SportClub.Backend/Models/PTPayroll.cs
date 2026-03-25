namespace SportClub.Backend.Models;

public class PTPayroll
{
    public int PTPayrollId { get; set; }
    public int PtId { get; set; }
    public string PayrollMonth { get; set; } = string.Empty;
    public int WorkingDays { get; set; }
    public int CommissionPaidPackageCount { get; set; }
    public decimal BaseSalaryPerDaySnapshot { get; set; }
    public decimal BaseSalaryAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal TotalSalary { get; set; }
    public PayrollStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Pt Pt { get; set; } = null!;
}

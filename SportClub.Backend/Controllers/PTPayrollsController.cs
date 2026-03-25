using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportClub.Backend.Data;
using SportClub.Backend.Models;
using SportClub.Backend.Services;

namespace SportClub.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PTPayrollsController(BackendDbContext context) : ControllerBase
{
    private const string PayrollHelpText =
        "Ngày công: theo phiên chấm công PT (đã check-in và check-out trên từng ngày). "
        + "Lương cứng = ngày công × lương/ngày (mặc định 200.000 VNĐ nếu chưa cấu hình cho PT). "
        + "Hoa hồng: một lần mỗi gói đã thanh toán, ghi nhận khi có lịch tập member đầu tiên (% mặc định 15% nếu chưa cấu hình policy gói). "
        + "Chọn tháng (yyyy-MM) trùng với tháng có dữ liệu (ví dụ lịch tập tháng 2026-03 thì chọn 2026-03). "
        + "Nếu thiếu hoa hồng, bấm «Đồng bộ hoa hồng từ lịch tập».";

    [HttpPost("backfill-commissions")]
    public async Task<ActionResult<BackfillCommissionResponse>> BackfillCommissions(CancellationToken cancellationToken)
    {
        var created = await PtCommissionEarningSync.BackfillMissingFromSchedulesAsync(context, cancellationToken);
        return Ok(new BackfillCommissionResponse { CreatedOrUpdated = created });
    }

    [HttpGet]
    public async Task<ActionResult<PTPayrollOverviewResponse>> GetList(
        [FromQuery] int? ptId,
        [FromQuery] string? payrollMonth,
        [FromQuery] int monthsCount = 1,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string activityFilter = "all",
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        if (monthsCount <= 0)
        {
            return BadRequest("monthsCount phải lớn hơn 0.");
        }

        if (monthsCount > 24)
        {
            return BadRequest("monthsCount không được vượt quá 24.");
        }

        var normalizedActivityFilter = activityFilter.Trim().ToLowerInvariant();
        if (normalizedActivityFilter is not ("all" or "has-data" or "no-data"))
        {
            return BadRequest("activityFilter chỉ nhận: all | has-data | no-data.");
        }

        await PtCommissionEarningSync.BackfillMissingFromSchedulesAsync(context, cancellationToken);

        var selectedMonth = DateOnly.FromDateTime(DateTime.Now);
        if (!string.IsNullOrWhiteSpace(payrollMonth))
        {
            var monthText = payrollMonth.Trim();
            if (!DateOnly.TryParse($"{monthText}-01", out selectedMonth))
            {
                return BadRequest("payrollMonth không hợp lệ, định dạng yyyy-MM.");
            }
        }

        var monthKeys = Enumerable.Range(0, monthsCount)
            .Select(offset => selectedMonth.AddMonths(-offset).ToString("yyyy-MM"))
            .OrderByDescending(x => x)
            .ToList();
        var monthKeySet = monthKeys.ToHashSet();
        var rangeStart = DateOnly.Parse($"{monthKeys.Min()}-01");
        var rangeEnd = DateOnly.Parse($"{monthKeys.Max()}-01").AddMonths(1).AddDays(-1);

        var ptQuery = context.Pts.AsNoTracking().AsQueryable();
        if (!includeInactive)
        {
            ptQuery = ptQuery.Where(x => x.IsActive);
        }

        if (ptId is > 0)
        {
            ptQuery = ptQuery.Where(x => x.PtId == ptId.Value);
        }

        var normalizedSearchTerm = searchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearchTerm))
        {
            ptQuery = ptQuery.Where(x =>
                x.FullName.Contains(normalizedSearchTerm) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(normalizedSearchTerm)));
        }

        var pts = await ptQuery
            .OrderByDescending(x => x.PtId)
            .Select(x => new PtBasicResponse
            {
                PtId = x.PtId,
                PtName = x.FullName,
                IsActive = x.IsActive
            })
            .ToListAsync(cancellationToken);

        if (pts.Count == 0)
        {
            return Ok(new PTPayrollOverviewResponse
            {
                MonthsCount = monthsCount,
                MonthKeys = monthKeys,
                PayrollHelpText = PayrollHelpText,
                TotalWorkingDays = 0,
                TotalCommissionPaidPackageCount = 0,
                TotalBaseSalaryAmount = 0m,
                TotalCommissionAmount = 0m,
                TotalSalaryAmount = 0m,
                PtSummaries = []
            });
        }

        var ptIds = pts.Select(x => x.PtId).ToList();

        var baseRates = await context.PTDailyBaseRates.AsNoTracking()
            .Where(x => x.IsActive && ptIds.Contains(x.PtId))
            .ToListAsync(cancellationToken);
        var baseRateByPt = baseRates
            .GroupBy(x => x.PtId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(x => x.EffectiveTo.HasValue ? 1 : 0).ThenBy(x => x.EffectiveTo).First().BaseSalaryPerDay);

        var workingDateRows = await context.AttendanceSessions.AsNoTracking()
            .Where(s => ptIds.Contains(s.PTId))
            .Where(s => s.SessionDate >= rangeStart && s.SessionDate <= rangeEnd)
            .Where(s => s.CheckInAt.HasValue && s.CheckOutAt.HasValue)
            .Select(s => new { s.PTId, s.SessionDate })
            .ToListAsync(cancellationToken);

        var workingDaysByPtMonth = workingDateRows
            .GroupBy(x => new { x.PTId, Month = x.SessionDate.ToString("yyyy-MM") })
            .ToDictionary(
                g => (g.Key.PTId, g.Key.Month),
                g => g.Select(x => x.SessionDate).Distinct().Count());

        var commissionRowsRaw = await (from earning in context.PTCommissionEarnings.AsNoTracking()
                                       join payment in context.PaymentHistories.AsNoTracking()
                                           on earning.PaymentHistoryId equals payment.PaymentHistoryId
                                       where ptIds.Contains(earning.PtId) && earning.Status == PaymentStatus.Paid
                                       select new
                                       {
                                           earning.PtId,
                                           earning.CommissionMonth,
                                           earning.CommissionAmount,
                                           earning.CommissionEarnedAt,
                                           payment.PaymentDate
                                       }).ToListAsync(cancellationToken);

        static string CommissionMonthKey(DateTime? earnedAt, string legacyMonth) =>
            earnedAt.HasValue ? earnedAt.Value.ToString("yyyy-MM") : legacyMonth;

        var commissionRows = commissionRowsRaw
            .Select(x => new
            {
                x.PtId,
                MonthKey = CommissionMonthKey(x.CommissionEarnedAt, x.CommissionMonth),
                x.CommissionAmount,
                ReceiptAt = x.CommissionEarnedAt ?? x.PaymentDate
            })
            .Where(x => monthKeySet.Contains(x.MonthKey))
            .ToList();

        var commissionAmountByPtMonth = commissionRows
            .GroupBy(x => new { x.PtId, x.MonthKey })
            .ToDictionary(g => (g.Key.PtId, g.Key.MonthKey), g => g.Sum(x => x.CommissionAmount));
        var commissionCountByPtMonth = commissionRows
            .GroupBy(x => new { x.PtId, x.MonthKey })
            .ToDictionary(g => (g.Key.PtId, g.Key.MonthKey), g => g.Count());
        var commissionReceiptTimesByPt = commissionRows
            .GroupBy(x => x.PtId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.ReceiptAt.ToString("dd/MM/yyyy HH:mm")).Distinct().OrderBy(x => x).ToList());

        var summaries = pts.Select(pt =>
        {
            var usesDefaultDaily = !baseRateByPt.ContainsKey(pt.PtId);
            var appliedDailyRate = baseRateByPt.GetValueOrDefault(
                pt.PtId,
                PayrollComputationDefaults.DefaultDailyBaseSalaryVnd);

            var monthlyRows = monthKeys.Select(monthKey =>
            {
                var workingDays = workingDaysByPtMonth.GetValueOrDefault((pt.PtId, monthKey), 0);
                var commissionPaidPackageCount = commissionCountByPtMonth.GetValueOrDefault((pt.PtId, monthKey), 0);
                var baseSalaryPerDaySnapshot = appliedDailyRate;
                var baseSalaryAmount = workingDays * baseSalaryPerDaySnapshot;
                var commissionAmount = commissionAmountByPtMonth.GetValueOrDefault((pt.PtId, monthKey), 0m);
                var totalSalary = baseSalaryAmount + commissionAmount;
                return new PTPayrollResponse
                {
                    PtId = pt.PtId,
                    PayrollMonth = monthKey,
                    WorkingDays = workingDays,
                    CommissionPaidPackageCount = commissionPaidPackageCount,
                    BaseSalaryPerDaySnapshot = baseSalaryPerDaySnapshot,
                    BaseSalaryAmount = baseSalaryAmount,
                    CommissionAmount = commissionAmount,
                    TotalSalary = totalSalary,
                    Status = PayrollStatus.Draft.ToString(),
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
            }).ToList();

            var totalWorkingDays = monthlyRows.Sum(x => x.WorkingDays);
            var totalCommissionPaidPackageCount = monthlyRows.Sum(x => x.CommissionPaidPackageCount);
            var totalBaseSalaryAmount = monthlyRows.Sum(x => x.BaseSalaryAmount);
            var totalCommissionAmount = monthlyRows.Sum(x => x.CommissionAmount);
            var totalSalaryAmount = monthlyRows.Sum(x => x.TotalSalary);
            var hasData = totalWorkingDays > 0 || totalCommissionPaidPackageCount > 0 || totalSalaryAmount > 0;

            return new PTPayrollPtSummaryResponse
            {
                PtId = pt.PtId,
                PtName = pt.PtName,
                IsActive = pt.IsActive,
                TotalWorkingDays = totalWorkingDays,
                TotalCommissionPaidPackageCount = totalCommissionPaidPackageCount,
                TotalBaseSalaryAmount = totalBaseSalaryAmount,
                TotalCommissionAmount = totalCommissionAmount,
                TotalSalaryAmount = totalSalaryAmount,
                HasData = hasData,
                AppliedDailyBaseRateVnd = appliedDailyRate,
                UsesDefaultDailyBaseRate = usesDefaultDaily,
                CommissionReceiptTimes = commissionReceiptTimesByPt.GetValueOrDefault(pt.PtId, []),
                MonthlyRows = monthlyRows
            };
        }).ToList();

        var filteredSummaries = normalizedActivityFilter switch
        {
            "has-data" => summaries.Where(x => x.HasData).ToList(),
            "no-data" => summaries.Where(x => !x.HasData).ToList(),
            _ => summaries
        };

        return Ok(new PTPayrollOverviewResponse
        {
            MonthsCount = monthsCount,
            MonthKeys = monthKeys,
            PayrollHelpText = PayrollHelpText,
            TotalWorkingDays = filteredSummaries.Sum(x => x.TotalWorkingDays),
            TotalCommissionPaidPackageCount = filteredSummaries.Sum(x => x.TotalCommissionPaidPackageCount),
            TotalBaseSalaryAmount = filteredSummaries.Sum(x => x.TotalBaseSalaryAmount),
            TotalCommissionAmount = filteredSummaries.Sum(x => x.TotalCommissionAmount),
            TotalSalaryAmount = filteredSummaries.Sum(x => x.TotalSalaryAmount),
            PtSummaries = filteredSummaries
        });
    }

    [HttpPost("generate")]
    public async Task<ActionResult<PTPayrollResponse>> Generate([FromBody] GeneratePTPayrollRequest request, CancellationToken cancellationToken)
    {
        if (request.PtId <= 0 || string.IsNullOrWhiteSpace(request.PayrollMonth))
        {
            return BadRequest("Thiếu PtId hoặc PayrollMonth.");
        }

        var ptExists = await context.Pts.AnyAsync(p => p.PtId == request.PtId, cancellationToken);
        if (!ptExists)
        {
            return BadRequest("PT không tồn tại.");
        }

        if (!DateOnly.TryParse($"{request.PayrollMonth}-01", out var monthStart))
        {
            return BadRequest("PayrollMonth không hợp lệ, định dạng yyyy-MM.");
        }

        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var workingDays = await context.AttendanceSessions
            .Where(s => s.PTId == request.PtId)
            .Where(s => s.SessionDate >= monthStart && s.SessionDate <= monthEnd)
            .Where(s => s.CheckInAt.HasValue && s.CheckOutAt.HasValue)
            .Select(s => s.SessionDate)
            .Distinct()
            .CountAsync(cancellationToken);

        var baseRate = await context.PTDailyBaseRates
            .Where(r => r.PtId == request.PtId && r.IsActive && (!r.EffectiveTo.HasValue || r.EffectiveTo.Value >= monthEnd))
            .OrderBy(r => r.EffectiveTo.HasValue ? 1 : 0)
            .ThenBy(r => r.EffectiveTo)
            .FirstOrDefaultAsync(cancellationToken);
        var ratePerDay = baseRate?.BaseSalaryPerDay ?? PayrollComputationDefaults.DefaultDailyBaseSalaryVnd;

        var commissionEarnings = await context.PTCommissionEarnings
            .Where(c => c.PtId == request.PtId && c.Status == PaymentStatus.Paid)
            .ToListAsync(cancellationToken);

        var commissionInMonth = commissionEarnings.Where(c =>
        {
            var mk = c.CommissionEarnedAt.HasValue
                ? c.CommissionEarnedAt.Value.ToString("yyyy-MM")
                : c.CommissionMonth;
            return mk == request.PayrollMonth;
        }).ToList();

        var commissionAmount = commissionInMonth.Sum(c => c.CommissionAmount);
        var commissionPaidPackageCount = commissionInMonth.Count;

        var baseSalaryAmount = workingDays * ratePerDay;
        var totalSalary = baseSalaryAmount + commissionAmount;

        var payroll = await context.PTPayrolls
            .FirstOrDefaultAsync(p => p.PtId == request.PtId && p.PayrollMonth == request.PayrollMonth, cancellationToken);

        if (payroll is null)
        {
            payroll = new PTPayroll
            {
                PtId = request.PtId,
                PayrollMonth = request.PayrollMonth,
                WorkingDays = workingDays,
                CommissionPaidPackageCount = commissionPaidPackageCount,
                BaseSalaryPerDaySnapshot = ratePerDay,
                BaseSalaryAmount = baseSalaryAmount,
                CommissionAmount = commissionAmount,
                TotalSalary = totalSalary,
                Status = PayrollStatus.Draft,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };
            context.PTPayrolls.Add(payroll);
        }
        else
        {
            payroll.WorkingDays = workingDays;
            payroll.CommissionPaidPackageCount = commissionPaidPackageCount;
            payroll.BaseSalaryPerDaySnapshot = ratePerDay;
            payroll.BaseSalaryAmount = baseSalaryAmount;
            payroll.CommissionAmount = commissionAmount;
            payroll.TotalSalary = totalSalary;
            payroll.UpdatedAt = DateTime.Now;
        }

        await context.SaveChangesAsync(cancellationToken);

        return Ok(new PTPayrollResponse
        {
            PTPayrollId = payroll.PTPayrollId,
            PtId = payroll.PtId,
            PayrollMonth = payroll.PayrollMonth,
            WorkingDays = payroll.WorkingDays,
            CommissionPaidPackageCount = payroll.CommissionPaidPackageCount,
            BaseSalaryPerDaySnapshot = payroll.BaseSalaryPerDaySnapshot,
            BaseSalaryAmount = payroll.BaseSalaryAmount,
            CommissionAmount = payroll.CommissionAmount,
            TotalSalary = payroll.TotalSalary,
            Status = payroll.Status.ToString(),
            CreatedAt = payroll.CreatedAt,
            UpdatedAt = payroll.UpdatedAt
        });
    }
}

public class GeneratePTPayrollRequest
{
    public int PtId { get; set; }
    public string PayrollMonth { get; set; } = string.Empty;
}

public class PTPayrollResponse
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
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class BackfillCommissionResponse
{
    public int CreatedOrUpdated { get; set; }
}

public class PTPayrollOverviewResponse
{
    public int MonthsCount { get; set; }
    public List<string> MonthKeys { get; set; } = [];
    public string PayrollHelpText { get; set; } = string.Empty;
    public int TotalWorkingDays { get; set; }
    public int TotalCommissionPaidPackageCount { get; set; }
    public decimal TotalBaseSalaryAmount { get; set; }
    public decimal TotalCommissionAmount { get; set; }
    public decimal TotalSalaryAmount { get; set; }
    public List<PTPayrollPtSummaryResponse> PtSummaries { get; set; } = [];
}

public class PTPayrollPtSummaryResponse
{
    public int PtId { get; set; }
    public string PtName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int TotalWorkingDays { get; set; }
    public int TotalCommissionPaidPackageCount { get; set; }
    public decimal TotalBaseSalaryAmount { get; set; }
    public decimal TotalCommissionAmount { get; set; }
    public decimal TotalSalaryAmount { get; set; }
    public bool HasData { get; set; }
    public decimal AppliedDailyBaseRateVnd { get; set; }
    public bool UsesDefaultDailyBaseRate { get; set; }
    public List<string> CommissionReceiptTimes { get; set; } = [];
    public List<PTPayrollResponse> MonthlyRows { get; set; } = [];
}

public class PtBasicResponse
{
    public int PtId { get; set; }
    public string PtName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

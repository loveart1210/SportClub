using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class ReportView : UserControl
{
    private const int PaymentPreviewMaxRows = 100;
    private const int PayrollPreviewMaxRows = 80;

    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PaymentPreviewRow> _paymentPreviewRows = new();
    private readonly ObservableCollection<PayrollPreviewRow> _payrollPreviewRows = new();
    private List<PaymentPreviewRow> _paymentFullList = [];
    private List<PayrollPreviewRow> _payrollFullList = [];
    private PayrollOverviewJson? _lastPayrollOverview;

    public ReportView(UserRole userRole, int accountId)
    {
        InitializeComponent();
        PaymentPreviewGrid.ItemsSource = _paymentPreviewRows;
        PayrollPreviewGrid.ItemsSource = _payrollPreviewRows;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var today = DateTime.Today;
        PaymentFromDatePicker.SelectedDate = new DateTime(today.Year, today.Month, 1);
        PaymentToDatePicker.SelectedDate = today;
        PayrollMonthTextBox.Text = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        PayrollMonthsCountComboBox.ItemsSource = new List<MonthCountOption>
        {
            new(1, "1 tháng"),
            new(2, "2 tháng"),
            new(3, "3 tháng"),
            new(6, "6 tháng"),
            new(12, "12 tháng")
        };
        PayrollMonthsCountComboBox.SelectedIndex = 0;
        PayrollActivityComboBox.ItemsSource = new List<ActivityOption>
        {
            new("all", "Tất cả PT"),
            new("has-data", "Có phát sinh"),
            new("no-data", "Không phát sinh")
        };
        PayrollActivityComboBox.SelectedIndex = 0;

        await LoadPaymentFilterCombosAsync();
        await LoadPaymentReportAsync();
        await LoadPayrollReportAsync();
    }

    private async Task LoadPaymentFilterCombosAsync()
    {
        try
        {
            var members = await HttpClient.GetFromJsonAsync<List<MemberApiItem>>("api/members");
            var memberItems = new List<ReportFilterItem> { new(0, "Tất cả Member") };
            foreach (var m in members ?? [])
            {
                memberItems.Add(new ReportFilterItem(m.MemberId, $"{m.FullName} (#{m.MemberId})"));
            }

            PaymentMemberComboBox.ItemsSource = memberItems;
            PaymentMemberComboBox.SelectedValue = 0;

            var packages = await HttpClient.GetFromJsonAsync<List<PackageApiItem>>("api/packages");
            var pkgItems = new List<ReportFilterItem> { new(0, "Tất cả gói") };
            foreach (var p in packages ?? [])
            {
                pkgItems.Add(new ReportFilterItem(p.PackageId, $"{p.PackageName} (#{p.PackageId})"));
            }

            PaymentPackageComboBox.ItemsSource = pkgItems;
            PaymentPackageComboBox.SelectedValue = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không tải được danh mục lọc thanh toán.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void PaymentApplyButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadPaymentReportAsync();
    }

    private async Task LoadPaymentReportAsync()
    {
        try
        {
            var uri = BuildPaymentQueryUri();
            var list = await HttpClient.GetFromJsonAsync<List<PaymentApiItem>>(uri);
            _paymentFullList = (list ?? []).Select(PaymentPreviewRow.FromApi).ToList();
            var totalFinal = _paymentFullList.Sum(x => x.FinalAmountRaw);
            PaymentKpiCountTextBlock.Text = _paymentFullList.Count.ToString(CultureInfo.InvariantCulture);
            PaymentKpiFinalSumTextBlock.Text = string.Format(CultureInfo.InvariantCulture, "{0:N0} VNĐ", totalFinal);

            var shown = Math.Min(_paymentFullList.Count, PaymentPreviewMaxRows);
            PaymentPreviewHintTextBlock.Text = _paymentFullList.Count == 0
                ? "Không có bản ghi phù hợp."
                : $"Xem trước: hiển thị {shown} / {_paymentFullList.Count} dòng. File CSV xuất ra gồm toàn bộ {_paymentFullList.Count} dòng đã lọc.";

            _paymentPreviewRows.Clear();
            foreach (var row in _paymentFullList.Take(PaymentPreviewMaxRows))
            {
                _paymentPreviewRows.Add(row);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không tải được báo cáo thanh toán.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string BuildPaymentQueryUri()
    {
        var parts = new List<string>();
        if (PaymentFromDatePicker.SelectedDate is DateTime from)
        {
            parts.Add($"fromDate={Uri.EscapeDataString(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))}");
        }

        if (PaymentToDatePicker.SelectedDate is DateTime to)
        {
            parts.Add($"toDate={Uri.EscapeDataString(to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))}");
        }

        var term = PaymentSearchTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            parts.Add($"searchTerm={Uri.EscapeDataString(term)}");
        }

        if (PaymentMemberComboBox.SelectedValue is int mid && mid > 0)
        {
            parts.Add($"memberId={mid}");
        }

        if (PaymentPackageComboBox.SelectedValue is int pid && pid > 0)
        {
            parts.Add($"packageId={pid}");
        }

        if (PaymentStatusComboBox.SelectedItem is ComboBoxItem cbi && cbi.Tag is string tag && !string.IsNullOrEmpty(tag))
        {
            parts.Add($"status={Uri.EscapeDataString(tag)}");
        }

        return parts.Count == 0 ? "api/paymenthistories" : $"api/paymenthistories?{string.Join("&", parts)}";
    }

    private void PaymentExportCsvButton_Click(object sender, RoutedEventArgs e)
    {
        if (_paymentFullList.Count == 0)
        {
            MessageBox.Show("Chưa có dữ liệu để xuất. Hãy áp dụng bộ lọc trước.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"bao-cao-thanh-toan-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };
        if (dlg.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("PaymentId,PaymentCode,PaymentDate,Member,Package,FinalAmount,PaymentMethod,ProcessedBy,Status");
            foreach (var r in _paymentFullList)
            {
                sb.Append(CsvEscape(r.PaymentId.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.PaymentCode)).Append(',');
                sb.Append(CsvEscape(r.PaymentDateIso)).Append(',');
                sb.Append(CsvEscape(r.MemberName)).Append(',');
                sb.Append(CsvEscape(r.PackageName)).Append(',');
                sb.Append(CsvEscape(r.FinalAmountRaw.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.PaymentMethod)).Append(',');
                sb.Append(CsvEscape(r.ProcessedBy)).Append(',');
                sb.Append(CsvEscape(r.Status)).AppendLine();
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            MessageBox.Show("Đã xuất CSV.", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không ghi được file.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void PayrollApplyButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadPayrollReportAsync();
    }

    private async Task LoadPayrollReportAsync()
    {
        var month = PayrollMonthTextBox.Text.Trim();
        if (!DateOnly.TryParse($"{month}-01", out _))
        {
            MessageBox.Show("Tháng mốc không hợp lệ (yyyy-MM).", "Dữ liệu sai", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var monthsCount = PayrollMonthsCountComboBox.SelectedValue as int? ?? 1;
            var activity = PayrollActivityComboBox.SelectedValue as string ?? "all";
            var includeInactive = PayrollIncludeInactiveCheckBox.IsChecked == true;
            var search = PayrollSearchTextBox.Text.Trim();
            var q = new List<string>
            {
                $"payrollMonth={Uri.EscapeDataString(month)}",
                $"monthsCount={monthsCount}",
                $"activityFilter={Uri.EscapeDataString(activity)}",
                $"includeInactive={includeInactive.ToString().ToLowerInvariant()}"
            };
            if (!string.IsNullOrWhiteSpace(search))
            {
                q.Add($"searchTerm={Uri.EscapeDataString(search)}");
            }

            var uri = $"api/ptpayrolls?{string.Join("&", q)}";
            var overview = await HttpClient.GetFromJsonAsync<PayrollOverviewJson>(uri);
            _lastPayrollOverview = overview;
            PayrollHelpTextBlock.Text = string.IsNullOrWhiteSpace(overview?.PayrollHelpText)
                ? string.Empty
                : overview.PayrollHelpText;

            PayrollKpiWorkingDaysTextBlock.Text = (overview?.TotalWorkingDays ?? 0).ToString(CultureInfo.InvariantCulture);
            PayrollKpiCommissionPkgTextBlock.Text = (overview?.TotalCommissionPaidPackageCount ?? 0).ToString(CultureInfo.InvariantCulture);
            PayrollKpiBaseTextBlock.Text = FormatCurrency(overview?.TotalBaseSalaryAmount ?? 0m);
            PayrollKpiCommissionTextBlock.Text = FormatCurrency(overview?.TotalCommissionAmount ?? 0m);
            PayrollKpiTotalSalaryTextBlock.Text = FormatCurrency(overview?.TotalSalaryAmount ?? 0m);

            _payrollFullList = (overview?.PtSummaries ?? []).Select(PayrollPreviewRow.FromApi).ToList();
            var shown = Math.Min(_payrollFullList.Count, PayrollPreviewMaxRows);
            PayrollPreviewHintTextBlock.Text = _payrollFullList.Count == 0
                ? "Không có PT phù hợp hoặc không có dữ liệu trong kỳ."
                : $"Xem trước: {shown} / {_payrollFullList.Count} PT. CSV xuất đủ {_payrollFullList.Count} dòng.";

            _payrollPreviewRows.Clear();
            foreach (var row in _payrollFullList.Take(PayrollPreviewMaxRows))
            {
                _payrollPreviewRows.Add(row);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không tải được báo cáo lương PT.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PayrollExportCsvButton_Click(object sender, RoutedEventArgs e)
    {
        if (_payrollFullList.Count == 0)
        {
            MessageBox.Show("Chưa có dữ liệu để xuất. Hãy áp dụng bộ lọc trước.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = $"bao-cao-luong-pt-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };
        if (dlg.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var monthKeys = _lastPayrollOverview?.MonthKeys ?? [];
            var monthNote = monthKeys.Count > 0 ? string.Join("; ", monthKeys) : PayrollMonthTextBox.Text.Trim();
            var sb = new StringBuilder();
            sb.AppendLine($"# Kỳ tháng: {monthNote}");
            sb.AppendLine("PtId,PtName,IsActive,DailyBaseRateVnd,UsesDefaultDailyRate,WorkingDays,CommissionPackageCount,BaseSalary,Commission,TotalSalary,CommissionReceiptTimes");
            foreach (var r in _payrollFullList)
            {
                sb.Append(CsvEscape(r.PtId.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.PtName)).Append(',');
                sb.Append(r.IsActive ? "1" : "0").Append(',');
                sb.Append(CsvEscape(r.AppliedDailyBaseRateRaw.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(r.UsesDefaultDailyBaseRate ? "1" : "0").Append(',');
                sb.Append(CsvEscape(r.TotalWorkingDays.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.TotalCommissionPaidPackageCount.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.TotalBaseSalaryRaw.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.TotalCommissionRaw.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.TotalSalaryRaw.ToString(CultureInfo.InvariantCulture))).Append(',');
                sb.Append(CsvEscape(r.CommissionTimesJoined)).AppendLine();
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            MessageBox.Show("Đã xuất CSV.", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không ghi được file.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string FormatCurrency(decimal value) => string.Format(CultureInfo.InvariantCulture, "{0:N0} VNĐ", value);

    private static string CsvEscape(string? value)
    {
        var s = value ?? string.Empty;
        if (s.Contains('"', StringComparison.Ordinal))
        {
            s = s.Replace("\"", "\"\"", StringComparison.Ordinal);
        }

        if (s.Contains(',', StringComparison.Ordinal) || s.Contains('\n', StringComparison.Ordinal) || s.Contains('\r', StringComparison.Ordinal))
        {
            return $"\"{s}\"";
        }

        return s;
    }

    private sealed record MonthCountOption(int Value, string Label);

    private sealed record ActivityOption(string Value, string Label);

    private sealed class ReportFilterItem
    {
        public int Id { get; }
        public string Display { get; }

        public ReportFilterItem(int id, string display)
        {
            Id = id;
            Display = display;
        }
    }

    private sealed class MemberApiItem
    {
        public int MemberId { get; set; }
        public string FullName { get; set; } = string.Empty;
    }

    private sealed class PackageApiItem
    {
        public int PackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
    }

    private sealed class PaymentApiItem
    {
        public int PaymentId { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public decimal FinalAmount { get; set; }
        public string PaymentMethodText { get; set; } = string.Empty;
        public string ProcessedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    private sealed class PaymentPreviewRow
    {
        public int PaymentId { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        public string PaymentDateDisplay { get; set; } = string.Empty;
        public string PaymentDateIso { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public string FinalAmountDisplay { get; set; } = string.Empty;
        public decimal FinalAmountRaw { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string ProcessedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public static PaymentPreviewRow FromApi(PaymentApiItem p)
        {
            var local = p.PaymentDate.Kind == DateTimeKind.Utc ? p.PaymentDate.ToLocalTime() : p.PaymentDate;
            return new PaymentPreviewRow
            {
                PaymentId = p.PaymentId,
                PaymentCode = p.PaymentCode,
                PaymentDateDisplay = local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                PaymentDateIso = local.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                MemberName = p.MemberName,
                PackageName = p.PackageName,
                FinalAmountDisplay = p.FinalAmount.ToString("N0", CultureInfo.InvariantCulture),
                FinalAmountRaw = p.FinalAmount,
                PaymentMethod = p.PaymentMethodText,
                ProcessedBy = p.ProcessedBy,
                Status = p.Status
            };
        }
    }

    private sealed class PayrollOverviewJson
    {
        public string PayrollHelpText { get; set; } = string.Empty;
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public decimal TotalBaseSalaryAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }
        public decimal TotalSalaryAmount { get; set; }
        public List<string> MonthKeys { get; set; } = [];
        public List<PtSummaryJson> PtSummaries { get; set; } = [];
    }

    private sealed class PtSummaryJson
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public decimal TotalBaseSalaryAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }
        public decimal TotalSalaryAmount { get; set; }
        public decimal AppliedDailyBaseRateVnd { get; set; }
        public bool UsesDefaultDailyBaseRate { get; set; }
        public List<string> CommissionReceiptTimes { get; set; } = [];
    }

    private sealed class PayrollPreviewRow
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string DailyRateHint { get; set; } = string.Empty;
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public string TotalBaseSalaryText { get; set; } = string.Empty;
        public string TotalCommissionText { get; set; } = string.Empty;
        public string TotalSalaryText { get; set; } = string.Empty;
        public string PtStatusText { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public decimal AppliedDailyBaseRateRaw { get; set; }
        public bool UsesDefaultDailyBaseRate { get; set; }
        public decimal TotalBaseSalaryRaw { get; set; }
        public decimal TotalCommissionRaw { get; set; }
        public decimal TotalSalaryRaw { get; set; }
        public string CommissionTimesJoined { get; set; } = string.Empty;

        public static PayrollPreviewRow FromApi(PtSummaryJson x)
        {
            var rateHint = x.UsesDefaultDailyBaseRate
                ? $"{x.AppliedDailyBaseRateVnd:N0} (mặc định)"
                : $"{x.AppliedDailyBaseRateVnd:N0}";
            var times = x.CommissionReceiptTimes.Count == 0
                ? string.Empty
                : string.Join("; ", x.CommissionReceiptTimes);
            return new PayrollPreviewRow
            {
                PtId = x.PtId,
                PtName = x.PtName,
                DailyRateHint = rateHint,
                TotalWorkingDays = x.TotalWorkingDays,
                TotalCommissionPaidPackageCount = x.TotalCommissionPaidPackageCount,
                TotalBaseSalaryText = FormatCurrency(x.TotalBaseSalaryAmount),
                TotalCommissionText = FormatCurrency(x.TotalCommissionAmount),
                TotalSalaryText = FormatCurrency(x.TotalSalaryAmount),
                PtStatusText = x.IsActive ? "Đang hoạt động" : "Ngừng hoạt động",
                IsActive = x.IsActive,
                AppliedDailyBaseRateRaw = x.AppliedDailyBaseRateVnd,
                UsesDefaultDailyBaseRate = x.UsesDefaultDailyBaseRate,
                TotalBaseSalaryRaw = x.TotalBaseSalaryAmount,
                TotalCommissionRaw = x.TotalCommissionAmount,
                TotalSalaryRaw = x.TotalSalaryAmount,
                CommissionTimesJoined = times
            };
        }
    }
}

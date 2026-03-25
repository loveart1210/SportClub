using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;

namespace SportClub.UI.Views;

public partial class PayrollView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PayrollSummaryRow> _rows = new();

    public PayrollView()
    {
        InitializeComponent();
        PayrollGrid.ItemsSource = _rows;
        Loaded += async (_, _) =>
        {
            PayrollMonthTextBox.Text = DateTime.Now.ToString("yyyy-MM");
            MonthsCountComboBox.ItemsSource = new List<MonthsOption>
            {
                new(1, "1 tháng"),
                new(2, "2 tháng"),
                new(3, "3 tháng"),
                new(6, "6 tháng"),
                new(12, "12 tháng")
            };
            MonthsCountComboBox.SelectedIndex = 0;
            ActivityFilterComboBox.ItemsSource = new List<ActivityFilterOption>
            {
                new("all", "Tất cả PT"),
                new("has-data", "Có phát sinh"),
                new("no-data", "Không phát sinh")
            };
            ActivityFilterComboBox.SelectedIndex = 0;
            await LoadPayrollOverviewAsync();
        };
    }

    private async Task LoadPayrollOverviewAsync()
    {
        var month = PayrollMonthTextBox.Text.Trim();
        var monthsCount = MonthsCountComboBox.SelectedValue as int? ?? 1;
        var activityFilter = ActivityFilterComboBox.SelectedValue as string ?? "all";
        var includeInactive = IncludeInactiveCheckBox.IsChecked == true;
        var searchTerm = SearchTextBox.Text.Trim();
        var query = new List<string>();

        if (!string.IsNullOrWhiteSpace(month))
        {
            query.Add($"payrollMonth={Uri.EscapeDataString(month)}");
        }

        query.Add($"monthsCount={monthsCount}");
        query.Add($"activityFilter={Uri.EscapeDataString(activityFilter)}");
        query.Add($"includeInactive={includeInactive.ToString().ToLowerInvariant()}");
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");
        }

        var uri = $"api/ptpayrolls?{string.Join("&", query)}";
        var overview = await HttpClient.GetFromJsonAsync<PayrollOverviewResponse>(uri);
        PayrollHelpTextBlock.Text = string.IsNullOrWhiteSpace(overview?.PayrollHelpText)
            ? string.Empty
            : overview.PayrollHelpText;
        _rows.Clear();
        foreach (var item in overview?.PtSummaries ?? [])
        {
            _rows.Add(new PayrollSummaryRow
            {
                PtId = item.PtId,
                PtName = item.PtName,
                DailyBaseRateHintText = item.UsesDefaultDailyBaseRate
                    ? $"{FormatAmountNumber(item.AppliedDailyBaseRateVnd)} đ/ngày (mặc định)"
                    : $"{FormatAmountNumber(item.AppliedDailyBaseRateVnd)} đ/ngày",
                TotalWorkingDays = item.TotalWorkingDays,
                TotalCommissionPaidPackageCount = item.TotalCommissionPaidPackageCount,
                TotalBaseSalaryAmountText = FormatCurrency(item.TotalBaseSalaryAmount),
                TotalCommissionAmountText = FormatCurrency(item.TotalCommissionAmount),
                TotalSalaryAmountText = FormatCurrency(item.TotalSalaryAmount),
                CommissionReceiptTimesText = item.CommissionReceiptTimes.Count == 0
                    ? "-"
                    : string.Join("; ", item.CommissionReceiptTimes),
                PtStatusText = item.IsActive ? "Đang hoạt động" : "Ngừng hoạt động"
            });
        }
        TotalWorkingDaysTextBlock.Text = (overview?.TotalWorkingDays ?? 0).ToString();
        TotalCommissionPackageTextBlock.Text = (overview?.TotalCommissionPaidPackageCount ?? 0).ToString();
        TotalBaseSalaryTextBlock.Text = FormatCurrency(overview?.TotalBaseSalaryAmount ?? 0m);
        TotalCommissionTextBlock.Text = FormatCurrency(overview?.TotalCommissionAmount ?? 0m);
        TotalSalaryTextBlock.Text = FormatCurrency(overview?.TotalSalaryAmount ?? 0m);
    }

    private async void OnApplyFilterClick(object sender, RoutedEventArgs e)
    {
        var month = PayrollMonthTextBox.Text.Trim();
        if (!DateOnly.TryParse($"{month}-01", out _))
        {
            MessageBox.Show("Tháng lương không hợp lệ, dùng định dạng yyyy-MM.", "Dữ liệu sai", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        await LoadPayrollOverviewAsync();
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        ResetFiltersToDefault();
        await LoadPayrollOverviewAsync();
    }

    private void ResetFiltersToDefault()
    {
        PayrollMonthTextBox.Text = DateTime.Now.ToString("yyyy-MM");
        MonthsCountComboBox.SelectedValue = 1;
        ActivityFilterComboBox.SelectedValue = "all";
        SearchTextBox.Text = string.Empty;
        IncludeInactiveCheckBox.IsChecked = false;
    }

    private async void OnBackfillCommissionsClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var response = await HttpClient.PostAsync("api/ptpayrolls/backfill-commissions", null);
            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var body = await response.Content.ReadFromJsonAsync<BackfillCommissionApiResponse>();
            MessageBox.Show(
                $"Đã đồng bộ hoa hồng: {body?.CreatedOrUpdated ?? 0} gói (tạo mới hoặc cập nhật từ lịch tập đầu tiên).",
                "Hoàn tất",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            await LoadPayrollOverviewAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed record MonthsOption(int Value, string Label);
    private sealed record ActivityFilterOption(string Value, string Label);

    private sealed class PayrollSummaryRow
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string DailyBaseRateHintText { get; set; } = string.Empty;
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public string TotalBaseSalaryAmountText { get; set; } = "0 VNĐ";
        public string TotalCommissionAmountText { get; set; } = "0 VNĐ";
        public string TotalSalaryAmountText { get; set; } = "0 VNĐ";
        public string CommissionReceiptTimesText { get; set; } = "-";
        public string PtStatusText { get; set; } = string.Empty;
    }

    private sealed class PayrollOverviewResponse
    {
        public string PayrollHelpText { get; set; } = string.Empty;
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public decimal TotalBaseSalaryAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }
        public decimal TotalSalaryAmount { get; set; }
        public List<PtSummaryResponse> PtSummaries { get; set; } = [];
    }

    private sealed class PtSummaryResponse
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public decimal AppliedDailyBaseRateVnd { get; set; }
        public bool UsesDefaultDailyBaseRate { get; set; }
        public int TotalWorkingDays { get; set; }
        public int TotalCommissionPaidPackageCount { get; set; }
        public decimal TotalBaseSalaryAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }
        public decimal TotalSalaryAmount { get; set; }
        public List<string> CommissionReceiptTimes { get; set; } = [];
    }

    private static string FormatCurrency(decimal value) => string.Format("{0:N0} VNĐ", value);

    private static string FormatAmountNumber(decimal value) => string.Format("{0:N0}", value);

    private sealed class BackfillCommissionApiResponse
    {
        public int CreatedOrUpdated { get; set; }
    }
}

using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SportClub.UI.Views;

public partial class MemberPackageView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<MemberPackageRow> _rows = new();
    private bool _suppressFilter;

    public MemberPackageView()
    {
        InitializeComponent();
        MemberPackagesGrid.ItemsSource = _rows;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadFilterCombosAsync();
        await LoadRowsAsync();
    }

    private async Task LoadFilterCombosAsync()
    {
        _suppressFilter = true;
        try
        {
            var members = await HttpClient.GetFromJsonAsync<List<MemberApiItem>>("api/members");
            var memberItems = new ObservableCollection<IdDisplayItem> { new(0, "Tất cả Member") };
            foreach (var member in members ?? [])
            {
                memberItems.Add(new IdDisplayItem(member.MemberId, $"{member.FullName} (#{member.MemberId})"));
            }

            MemberFilterComboBox.ItemsSource = memberItems;
            MemberFilterComboBox.SelectedValue = 0;

            var packages = await HttpClient.GetFromJsonAsync<List<PackageApiItem>>("api/packages");
            var packageItems = new ObservableCollection<IdDisplayItem> { new(0, "Tất cả gói") };
            foreach (var package in packages ?? [])
            {
                packageItems.Add(new IdDisplayItem(package.PackageId, $"{package.PackageName} (#{package.PackageId})"));
            }

            PackageFilterComboBox.ItemsSource = packageItems;
            PackageFilterComboBox.SelectedValue = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải bộ lọc.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _suppressFilter = false;
        }
    }

    private async Task LoadRowsAsync()
    {
        try
        {
            var uri = BuildQueryUri();
            var rows = await HttpClient.GetFromJsonAsync<List<MemberPackageApiResponse>>(uri);
            _rows.Clear();
            foreach (var row in rows ?? [])
            {
                _rows.Add(MemberPackageRow.FromApi(row));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải gói tập thành viên.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string BuildQueryUri()
    {
        var parts = new List<string>();
        if (MemberFilterComboBox.SelectedValue is int memberId && memberId > 0)
        {
            parts.Add($"memberId={memberId}");
        }

        if (PackageFilterComboBox.SelectedValue is int packageId && packageId > 0)
        {
            parts.Add($"packageId={packageId}");
        }

        if (StatusFilterComboBox.SelectedItem is ComboBoxItem item && item.Tag is string status && !string.IsNullOrWhiteSpace(status))
        {
            parts.Add($"status={Uri.EscapeDataString(status)}");
        }

        return parts.Count == 0 ? "api/memberpackages" : $"api/memberpackages?{string.Join("&", parts)}";
    }

    private async void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFilter)
        {
            return;
        }

        await LoadRowsAsync();
    }

    private void MemberPackagesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid)
        {
            dataGrid.SelectedItem = null;
        }
    }

    private void ViewMemberPackageDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not MemberPackageRow row)
        {
            return;
        }

        DetailMemberPackageIdTextBox.Text = row.MemberPackageId.ToString(CultureInfo.InvariantCulture);
        DetailPaymentHistoryIdTextBox.Text = row.PaymentHistoryId.ToString(CultureInfo.InvariantCulture);
        DetailMemberNameTextBox.Text = row.MemberName;
        DetailPackageNameTextBox.Text = row.PackageName;
        DetailPackagePriceSnapshotTextBox.Text = row.PackagePriceSnapshotDisplay;
        DetailStatusTextBox.Text = row.Status;
        DetailStartDateTextBox.Text = row.StartDate;
        DetailEndDateTextBox.Text = row.EndDate;
        DetailTotalSessionsTextBox.Text = row.TotalSessions.ToString(CultureInfo.InvariantCulture);
        DetailUsedSessionsTextBox.Text = row.UsedSessions.ToString(CultureInfo.InvariantCulture);
        DetailRemainingSessionsTextBox.Text = row.RemainingSessions.ToString(CultureInfo.InvariantCulture);
        MemberPackageDetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CloseMemberPackageDetailButton_Click(object sender, RoutedEventArgs e)
    {
        MemberPackageDetailPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private sealed class MemberPackageRow
    {
        public int MemberPackageId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public int PaymentHistoryId { get; set; }
        public string PackagePriceSnapshotDisplay { get; set; } = string.Empty;
        public string StartDate { get; set; } = string.Empty;
        public string EndDate { get; set; } = string.Empty;
        public int TotalSessions { get; set; }
        public int UsedSessions { get; set; }
        public int RemainingSessions { get; set; }
        public string Status { get; set; } = string.Empty;

        public static MemberPackageRow FromApi(MemberPackageApiResponse item) => new()
        {
            MemberPackageId = item.MemberPackageId,
            MemberName = item.MemberName,
            PackageName = item.PackageName,
            PaymentHistoryId = item.PaymentHistoryId,
            PackagePriceSnapshotDisplay = item.PackagePriceSnapshot.ToString("N0", CultureInfo.InvariantCulture),
            StartDate = item.StartDate,
            EndDate = item.EndDate,
            TotalSessions = item.TotalSessions,
            UsedSessions = item.UsedSessions,
            RemainingSessions = item.RemainingSessions,
            Status = item.Status
        };
    }

    private sealed class MemberPackageApiResponse
    {
        public int MemberPackageId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public int PaymentHistoryId { get; set; }
        public decimal PackagePriceSnapshot { get; set; }
        public string StartDate { get; set; } = string.Empty;
        public string EndDate { get; set; } = string.Empty;
        public int TotalSessions { get; set; }
        public int UsedSessions { get; set; }
        public int RemainingSessions { get; set; }
        public string Status { get; set; } = string.Empty;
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

    private sealed class IdDisplayItem
    {
        public int MemberId { get; }
        public int PackageId { get; }
        public string Display { get; }

        public IdDisplayItem(int id, string display)
        {
            MemberId = id;
            PackageId = id;
            Display = display;
        }
    }
}

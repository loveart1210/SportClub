using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class PaymentHistoryView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PaymentListRow> _rows = new();
    private readonly UserRole _currentRole;
    private readonly int _currentAccountId;
    private readonly DispatcherTimer _searchDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _suppressFilter;
    private bool _isBindingDetailEditors;
    private int _detailPaymentId;

    public PaymentHistoryView(UserRole currentRole, int currentAccountId)
    {
        _currentRole = currentRole;
        _currentAccountId = currentAccountId;
        InitializeComponent();
        PaymentsGrid.ItemsSource = _rows;
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadFilterCombosAsync();
        await LoadPaymentsAsync();
    }

    private async Task LoadFilterCombosAsync()
    {
        try
        {
            _suppressFilter = true;
            var members = await HttpClient.GetFromJsonAsync<List<MemberApiItem>>("api/members");
            var memberItems = new ObservableCollection<IdDisplayItem>
            {
                new(0, "Tất cả Member")
            };
            foreach (var m in members ?? [])
            {
                memberItems.Add(new IdDisplayItem(m.MemberId, $"{m.FullName} (#{m.MemberId})"));
            }

            MemberFilterComboBox.ItemsSource = memberItems;
            MemberFilterComboBox.SelectedValue = 0;

            var packages = await HttpClient.GetFromJsonAsync<List<PackageApiItem>>("api/packages");
            var pkgItems = new ObservableCollection<IdDisplayItem>
            {
                new(0, "Tất cả gói")
            };
            foreach (var p in packages ?? [])
            {
                pkgItems.Add(new IdDisplayItem(p.PackageId, $"{p.PackageName} (#{p.PackageId})"));
            }

            PackageFilterComboBox.ItemsSource = pkgItems;
            PackageFilterComboBox.SelectedValue = 0;
            _suppressFilter = false;

            var createMembers = new ObservableCollection<IdDisplayItem>();
            foreach (var m in members ?? [])
            {
                createMembers.Add(new IdDisplayItem(m.MemberId, $"{m.FullName} (#{m.MemberId})"));
            }

            CreatePaymentMemberComboBox.ItemsSource = createMembers;
            DetailMemberComboBox.ItemsSource = createMembers;

            var createPkgs = new ObservableCollection<IdDisplayItem>();
            foreach (var p in packages ?? [])
            {
                createPkgs.Add(new IdDisplayItem(p.PackageId, $"{p.PackageName} (#{p.PackageId})", p.PackagePrice, p.TrainingDays));
            }

            CreatePaymentPackageComboBox.ItemsSource = createPkgs;
            DetailPackageComboBox.ItemsSource = createPkgs;
        }
        catch
        {
            _suppressFilter = false;
        }
    }

    private async Task LoadPaymentsAsync()
    {
        try
        {
            var uri = BuildQueryUri();
            var list = await HttpClient.GetFromJsonAsync<List<PaymentApiResponse>>(uri);
            _rows.Clear();
            foreach (var p in list ?? [])
            {
                _rows.Add(PaymentListRow.FromApi(p));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải thanh toán.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string BuildQueryUri()
    {
        var parts = new List<string>();
        var term = SearchTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            parts.Add($"searchTerm={Uri.EscapeDataString(term)}");
        }

        if (MemberFilterComboBox.SelectedValue is int mid && mid > 0)
        {
            parts.Add($"memberId={mid}");
        }

        if (PackageFilterComboBox.SelectedValue is int pid && pid > 0)
        {
            parts.Add($"packageId={pid}");
        }

        if (StatusFilterComboBox.SelectedItem is ComboBoxItem cbi && cbi.Tag is string tag && !string.IsNullOrEmpty(tag))
        {
            parts.Add($"status={Uri.EscapeDataString(tag)}");
        }

        return parts.Count == 0 ? "api/paymenthistories" : $"api/paymenthistories?{string.Join("&", parts)}";
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        await LoadPaymentsAsync();
    }

    private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFilter)
        {
            return;
        }

        await LoadPaymentsAsync();
    }

    private void PaymentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dg)
        {
            dg.SelectedItem = null;
        }
    }

    private void OpenCreatePaymentButton_Click(object sender, RoutedEventArgs e)
    {
        CreatePaymentOrderAmountTextBox.Text = string.Empty;
        CreatePaymentTotalSessionsTextBox.Text = string.Empty;
        CreatePaymentMethodComboBox.SelectedIndex = 0;
        CreatePaymentStatusComboBox.SelectedIndex = 0;
        UpdatePaymentFormBySelectedPackage();
        CreatePaymentPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreatePaymentButton_Click(object sender, RoutedEventArgs e)
    {
        CreatePaymentPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void SaveCreatePaymentButton_Click(object sender, RoutedEventArgs e)
    {
        if (CreatePaymentMemberComboBox.SelectedValue is not int memberId || memberId <= 0)
        {
            MessageBox.Show("Chọn Member.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CreatePaymentPackageComboBox.SelectedValue is not int packageId || packageId <= 0)
        {
            MessageBox.Show("Chọn gói tập.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var status = CreatePaymentStatusComboBox.SelectedIndex == 0 ? 0 : 2; // Pending / Paid
        var paymentMethod = CreatePaymentMethodComboBox.SelectedIndex switch
        {
            1 => 1, // Transfer
            2 => 2, // Card
            3 => 3, // EWallet
            _ => 0  // Cash
        };

        var body = new
        {
            memberId,
            packageId,
            paymentMethod,
            processedByAccountId = _currentAccountId,
            status
        };

        try
        {
            var response = await HttpClient.PostAsJsonAsync("api/paymenthistories", body);
            if (!response.IsSuccessStatusCode)
            {
                var txt = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Ghi nhận thất bại.\n{txt}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        CreatePaymentPopupOverlay.Visibility = Visibility.Collapsed;
        await LoadPaymentsAsync();
    }

    private async void ViewPaymentDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not PaymentListRow row)
        {
            return;
        }

        try
        {
            var detail = await HttpClient.GetFromJsonAsync<PaymentDetailApiResponse>($"api/paymenthistories/{row.PaymentId}");
            if (detail is null)
            {
                MessageBox.Show("Không thể tải chi tiết thanh toán.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            FillDetailPopup(detail);
            ApplyRoleForDetailEditors();
            PaymentDetailPopupOverlay.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải chi tiết thanh toán.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClosePaymentDetailButton_Click(object sender, RoutedEventArgs e)
    {
        PaymentDetailPopupOverlay.Visibility = Visibility.Collapsed;
        ConfirmPaymentStatusPopup.Visibility = Visibility.Collapsed;
        _detailPaymentId = 0;
        _isBindingDetailEditors = false;
    }

    private void OpenConfirmPaymentStatusPopupButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            MessageBox.Show("Bạn không có quyền xác nhận thanh toán.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ConfirmPaymentStatusPopup.Visibility = Visibility.Visible;
    }

    private async void ConfirmPaidButton_Click(object sender, RoutedEventArgs e)
    {
        await UpdatePaymentStatusAsync(2);
    }

    private async void ConfirmFailedButton_Click(object sender, RoutedEventArgs e)
    {
        await UpdatePaymentStatusAsync(3);
    }

    private sealed class PaymentListRow
    {
        public int PaymentId { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        public string PaymentDateDisplay { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public string OrderAmountDisplay { get; set; } = string.Empty;
        public string FinalAmountDisplay { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string ProcessedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public Brush StatusBrush { get; set; } = Brushes.Goldenrod;

        public static PaymentListRow FromApi(PaymentApiResponse p)
        {
            var local = p.PaymentDate.Kind == DateTimeKind.Utc ? p.PaymentDate.ToLocalTime() : p.PaymentDate;
            return new PaymentListRow
            {
                PaymentId = p.PaymentId,
                PaymentCode = p.PaymentCode,
                PaymentDateDisplay = local.ToString("dd-MM-yyyy HH:mm", CultureInfo.InvariantCulture),
                MemberName = p.MemberName,
                PackageName = p.PackageName,
                OrderAmountDisplay = p.OrderAmount.ToString("N0", CultureInfo.InvariantCulture),
                FinalAmountDisplay = p.FinalAmount.ToString("N0", CultureInfo.InvariantCulture),
                PaymentMethod = p.PaymentMethodText,
                ProcessedBy = $"#{p.ProcessedByAccountId} - {p.ProcessedBy}",
                Status = p.Status,
                StatusBrush = GetStatusBrush(p.Status)
            };
        }

    }

    private sealed class PaymentApiResponse
    {
        public int PaymentId { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string PackageName { get; set; } = string.Empty;
        public decimal OrderAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string PaymentMethodText { get; set; } = string.Empty;
        public int ProcessedByAccountId { get; set; }
        public string ProcessedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    private sealed class PaymentDetailApiResponse
    {
        public int PaymentHistoryId { get; set; }
        public string PaymentCode { get; set; } = string.Empty;
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public int PackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public DateTime PaymentDate { get; set; }
        public decimal OrderAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public int PaymentMethod { get; set; }
        public string PaymentMethodText { get; set; } = string.Empty;
        public int ProcessedByAccountId { get; set; }
        public string ProcessedBy { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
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
        public decimal PackagePrice { get; set; }
        public int TrainingDays { get; set; }
    }

    private sealed class IdDisplayItem
    {
        public int MemberId { get; }
        public int PackageId { get; }
        public string Display { get; }
        public decimal? PackagePrice { get; }
        public int? TrainingDays { get; }

        public IdDisplayItem(int id, string display, decimal? packagePrice = null, int? trainingDays = null)
        {
            MemberId = id;
            PackageId = id;
            Display = display;
            PackagePrice = packagePrice;
            TrainingDays = trainingDays;
        }
    }

    private void CreatePaymentPackageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdatePaymentFormBySelectedPackage();
    }

    private void UpdatePaymentFormBySelectedPackage()
    {
        if (CreatePaymentPackageComboBox.SelectedItem is not IdDisplayItem selectedPackage)
        {
            CreatePaymentOrderAmountTextBox.Text = string.Empty;
            CreatePaymentTotalSessionsTextBox.Text = string.Empty;
            return;
        }

        if (selectedPackage.PackagePrice is decimal packagePrice)
        {
            CreatePaymentOrderAmountTextBox.Text = packagePrice.ToString(CultureInfo.InvariantCulture);
        }

        if (selectedPackage.TrainingDays is int trainingDays && trainingDays > 0)
        {
            CreatePaymentTotalSessionsTextBox.Text = trainingDays.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            CreatePaymentTotalSessionsTextBox.Text = string.Empty;
        }
    }

    private void FillDetailPopup(PaymentDetailApiResponse detail)
    {
        _isBindingDetailEditors = true;
        _detailPaymentId = detail.PaymentHistoryId;
        DetailPaymentIdTextBox.Text = detail.PaymentHistoryId.ToString(CultureInfo.InvariantCulture);
        DetailPaymentCodeTextBox.Text = detail.PaymentCode;
        DetailPaymentDateTextBox.Text = FormatDateTimeForDisplay(detail.PaymentDate);
        DetailStatusTextBox.Text = detail.Status;
        DetailStatusTextBox.Foreground = GetStatusBrush(detail.Status);
        DetailMemberComboBox.SelectedValue = detail.MemberId;
        DetailPackageComboBox.SelectedValue = detail.PackageId;
        DetailOrderAmountTextBox.Text = detail.OrderAmount.ToString("N0", CultureInfo.InvariantCulture);
        DetailFinalAmountTextBox.Text = detail.FinalAmount.ToString("N0", CultureInfo.InvariantCulture);
        DetailPaymentMethodComboBox.SelectedIndex = MapPaymentMethodToSelectedIndex(detail.PaymentMethod);
        DetailProcessedByTextBox.Text = $"#{detail.ProcessedByAccountId} - {detail.ProcessedBy}";
        DetailCreatedAtTextBox.Text = FormatDateTimeForDisplay(detail.CreatedAt);
        DetailUpdatedAtTextBox.Text = FormatDateTimeForDisplay(detail.UpdatedAt);
        ConfirmPaymentStatusPopup.Visibility = Visibility.Collapsed;
        _isBindingDetailEditors = false;
    }

    private void ApplyRoleForDetailEditors()
    {
        var isAdmin = _currentRole == UserRole.Admin;
        DetailMemberComboBox.IsEnabled = isAdmin;
        DetailPackageComboBox.IsEnabled = isAdmin;
        DetailPaymentMethodComboBox.IsEnabled = isAdmin;
        SavePaymentDetailButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        OpenConfirmPaymentStatusButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        if (!isAdmin)
        {
            ConfirmPaymentStatusPopup.Visibility = Visibility.Collapsed;
        }
    }

    private static string FormatDateTimeForDisplay(DateTime value)
    {
        var local = value.Kind == DateTimeKind.Utc ? value.ToLocalTime() : value;
        return local.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private async Task UpdatePaymentStatusAsync(int status)
    {
        if (_detailPaymentId <= 0)
        {
            return;
        }

        if (_currentRole != UserRole.Admin)
        {
            MessageBox.Show("Bạn không có quyền xác nhận thanh toán.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/paymenthistories/{_detailPaymentId}/status", new { status });
            if (!response.IsSuccessStatusCode)
            {
                var text = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Cập nhật trạng thái thất bại.\n{text}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var detail = await response.Content.ReadFromJsonAsync<PaymentDetailApiResponse>();
            if (detail is not null)
            {
                FillDetailPopup(detail);
            }

            await LoadPaymentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể cập nhật trạng thái.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static System.Windows.Media.Brush GetStatusBrush(string status)
    {
        return status switch
        {
            "Đã thanh toán" => System.Windows.Media.Brushes.LimeGreen,
            "Chưa hoàn tất" => System.Windows.Media.Brushes.Red,
            _ => System.Windows.Media.Brushes.Goldenrod
        };
    }

    private void DetailPackageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isBindingDetailEditors)
        {
            return;
        }

        if (DetailPackageComboBox.SelectedItem is not IdDisplayItem selectedPackage || selectedPackage.PackagePrice is not decimal packagePrice)
        {
            return;
        }

        var amountText = packagePrice.ToString("N0", CultureInfo.InvariantCulture);
        DetailOrderAmountTextBox.Text = amountText;
        DetailFinalAmountTextBox.Text = amountText;
    }

    private async void SavePaymentDetailButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            MessageBox.Show("Bạn không có quyền chỉnh sửa chi tiết thanh toán.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_detailPaymentId <= 0)
        {
            MessageBox.Show("Không xác định được thanh toán cần cập nhật.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (DetailMemberComboBox.SelectedValue is not int memberId || memberId <= 0)
        {
            MessageBox.Show("Chọn Member hợp lệ.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (DetailPackageComboBox.SelectedValue is not int packageId || packageId <= 0)
        {
            MessageBox.Show("Chọn gói tập hợp lệ.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var paymentMethod = DetailPaymentMethodComboBox.SelectedIndex switch
        {
            1 => 1,
            2 => 2,
            3 => 3,
            _ => 0
        };

        var body = new
        {
            memberId,
            packageId,
            paymentMethod
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/paymenthistories/{_detailPaymentId}", body);
            if (!response.IsSuccessStatusCode)
            {
                var txt = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Cập nhật chi tiết thất bại.\n{txt}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var detail = await response.Content.ReadFromJsonAsync<PaymentDetailApiResponse>();
            if (detail is not null)
            {
                FillDetailPopup(detail);
                ApplyRoleForDetailEditors();
            }

            await LoadPaymentsAsync();
            MessageBox.Show("Đã lưu chỉnh sửa chi tiết thanh toán.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể cập nhật chi tiết thanh toán.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static int MapPaymentMethodToSelectedIndex(int paymentMethod)
    {
        return paymentMethod switch
        {
            1 => 1,
            2 => 2,
            3 => 3,
            _ => 0
        };
    }
}

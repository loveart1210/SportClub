using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class PackageView : UserControl
{
    private static readonly JsonSerializerOptions ApiJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PackageListRow> _rows = new();
    private readonly ObservableCollection<PtPickItem> _ptPickItems = new();
    private readonly UserRole _currentRole;
    private readonly DispatcherTimer _searchDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private PackageListRow? _selected;
    private bool _suppressPtFilterChange;
    private bool _suppressPackageTypeSelectionChange;

    public PackageView(UserRole currentRole)
    {
        _currentRole = currentRole;
        InitializeComponent();
        PackagesGrid.ItemsSource = _rows;
        // SelectionChanged có thể đã chạy trước khi CreatePtComboBox sẵn sàng; đồng bộ lại sau khi XAML load xong.
        UpdateCreatePtComboBoxAvailability();
        UpdateCreateWeeklyFieldsVisibility();
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            TogglePackageStatusButton.IsEnabled = _currentRole == UserRole.Admin;
            OpenCreatePackageButton.Visibility = _currentRole == UserRole.Admin
                ? Visibility.Visible
                : Visibility.Collapsed;
            SetDetailEditingState(false);
            await LoadPtFiltersAsync();
            await LoadPackagesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể tải màn hình gói tập.\n{ex.Message}",
                "Lỗi",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task LoadPtFiltersAsync()
    {
        try
        {
            var pts = await HttpClient.GetFromJsonAsync<List<PtApiItem>>("api/pts", ApiJsonOptions);
            _suppressPtFilterChange = true;
            _ptPickItems.Clear();
            PtFilterComboBox.ItemsSource = null;
            var filterItems = new ObservableCollection<PtFilterItem>
            {
                new("Tất cả PT", PtFilterMode.All, null),
                new("Không đi kèm PT", PtFilterMode.NoPtIncluded, null),
                new("Chưa phân công PT", PtFilterMode.Unassigned, null)
            };
            foreach (var p in pts ?? [])
            {
                filterItems.Add(new PtFilterItem($"{p.FullName} (#{p.PtId})", PtFilterMode.ById, p.PtId));
            }

            PtFilterComboBox.ItemsSource = filterItems;
            PtFilterComboBox.DisplayMemberPath = nameof(PtFilterItem.Display);
            PtFilterComboBox.SelectedIndex = 0;

            BuildPtComboBoxes(pts ?? []);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải danh sách PT.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _suppressPtFilterChange = false;
        }
    }

    private void BuildPtComboBoxes(List<PtApiItem> pts)
    {
        _ptPickItems.Clear();
        _ptPickItems.Add(new PtPickItem(null, "Không đi kèm PT", PtPickMode.NoPtIncluded));
        _ptPickItems.Add(new PtPickItem(null, "Chưa phân công", PtPickMode.Unassigned));
        foreach (var p in pts)
        {
            _ptPickItems.Add(new PtPickItem(p.PtId, p.FullName, PtPickMode.AssignedPt));
        }

        CreatePtComboBox.ItemsSource = _ptPickItems;
        DetailPtComboBox.ItemsSource = _ptPickItems;
    }

    private async Task LoadPackagesAsync()
    {
        try
        {
            var uri = BuildPackagesQueryUri();
            var list = await HttpClient.GetFromJsonAsync<List<PackageApiResponse>>(uri, ApiJsonOptions);
            _rows.Clear();
            foreach (var p in list ?? [])
            {
                _rows.Add(PackageListRow.FromApi(p));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải gói tập từ backend.\n{ex.Message}", "Lỗi kết nối", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string BuildPackagesQueryUri()
    {
        var parts = new List<string>();
        var term = SearchTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            parts.Add($"searchTerm={Uri.EscapeDataString(term)}");
        }

        if (OnlyOnSaleCheckBox.IsChecked == true)
        {
            parts.Add("status=OnSale");
        }

        if (PtFilterComboBox.SelectedItem is PtFilterItem fi)
        {
            if (fi.Mode == PtFilterMode.NoPtIncluded)
            {
                parts.Add("noPtIncludedOnly=true");
            }
            else if (fi.Mode == PtFilterMode.Unassigned)
            {
                parts.Add("unassignedPtOnly=true");
            }
            else if (fi.Mode == PtFilterMode.ById && fi.PtId is > 0)
            {
                parts.Add($"ptId={fi.PtId.Value}");
            }
        }

        return parts.Count == 0 ? "api/packages" : $"api/packages?{string.Join("&", parts)}";
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        await LoadPackagesAsync();
    }

    private async void Filter_Changed(object sender, RoutedEventArgs e)
    {
        await LoadPackagesAsync();
    }

    private async void PtFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressPtFilterChange)
        {
            return;
        }

        await LoadPackagesAsync();
    }

    private void PackagesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dg)
        {
            dg.SelectedItem = null;
        }
    }

    private void OpenCreatePackageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            MessageBox.Show("Bạn không có quyền thêm gói tập.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        CreatePackageNameTextBox.Text = string.Empty;
        CreatePackagePriceTextBox.Text = string.Empty;
        CreateTrainingDaysTextBox.Text = string.Empty;
        CreateStatusComboBox.SelectedIndex = 0;
        CreatePackageTypeComboBox.SelectedIndex = 0;
        CreatePtComboBox.SelectedIndex = 0;
        UpdateCreatePtComboBoxAvailability();
        UpdateCreateWeeklyFieldsVisibility();
        CreatePackagePopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreatePackageButton_Click(object sender, RoutedEventArgs e)
    {
        CreatePackagePopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void SaveCreatePackageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            MessageBox.Show("Bạn không có quyền thêm gói tập.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var name = CreatePackageNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Vui lòng nhập tên gói.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDecimalInvariant(CreatePackagePriceTextBox.Text, out var packagePrice) ||
            packagePrice < 0)
        {
            MessageBox.Show("Giá gói không hợp lệ.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var packageType = CreatePackageTypeComboBox.SelectedIndex == 0 ? 0 : 1;
        if (!int.TryParse(CreateTrainingDaysTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var trainingDays) ||
            trainingDays < 1)
        {
            MessageBox.Show("Số ngày tập phải là số nguyên >= 1.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        int? ptId = CreatePtComboBox.SelectedItem is PtPickItem pick && pick.Mode == PtPickMode.AssignedPt
            ? pick.PtId
            : null;
        if (packageType == 0)
        {
            ptId = null;
        }

        var status = CreateStatusComboBox.SelectedIndex == 0
            ? (int)PackageStatus.OnSale
            : (int)PackageStatus.Discontinued;

        var body = new
        {
            packageName = name,
            packageType,
            ptId,
            packagePrice,
            trainingDays,
            status
        };

        try
        {
            var response = await HttpClient.PostAsJsonAsync("api/packages", body);
            if (!response.IsSuccessStatusCode)
            {
                var bodyText = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Tạo gói thất bại.\n{bodyText}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể gọi API.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        CreatePackagePopupOverlay.Visibility = Visibility.Collapsed;
        await LoadPackagesAsync();
    }

    private void ViewPackageDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not PackageListRow row)
        {
            return;
        }

        _selected = row;
        FillDetail(row);
        SetDetailEditingState(false);
        UpdateToggleStatusButton(row.StatusEnum);
        PackageDetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private void FillDetail(PackageListRow row)
    {
        DetailPackageIdTextBox.Text = row.PackageId.ToString();
        DetailPackageNameTextBox.Text = row.PackageName;
        DetailPackagePriceTextBox.Text = row.PackagePrice.ToString(CultureInfo.InvariantCulture);
        DetailTrainingDaysTextBox.Text = row.TrainingDays.ToString(CultureInfo.InvariantCulture);
        DetailCreatedAtTextBox.Text = row.CreatedAt.ToLocalTime().ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);

        DetailStatusComboBox.SelectedIndex = row.StatusEnum == (int)PackageStatus.OnSale ? 0 : 1;
        _suppressPackageTypeSelectionChange = true;
        DetailPackageTypeComboBox.SelectedIndex = row.PackageTypeEnum == 0 ? 0 : 1;
        _suppressPackageTypeSelectionChange = false;
        UpdateDetailPtComboBoxAvailability();
        UpdateDetailWeeklyFieldsVisibility();

        if (row.PackageTypeEnum == 0)
        {
            DetailPtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.NoPtIncluded);
        }
        else if (row.PtId is int pid)
        {
            DetailPtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.PtId == pid);
        }
        else
        {
            DetailPtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.Unassigned);
        }
    }

    private void ClosePackageDetailButton_Click(object sender, RoutedEventArgs e)
    {
        PackageDetailPopupOverlay.Visibility = Visibility.Collapsed;
        _selected = null;
        SetDetailEditingState(false);
    }

    private void StartEditPackageButton_Click(object sender, RoutedEventArgs e)
    {
        SetDetailEditingState(true);
    }

    private void CancelEditPackageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is not null)
        {
            FillDetail(_selected);
        }

        SetDetailEditingState(false);
    }

    private async void SaveEditPackageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null)
        {
            return;
        }

        var name = DetailPackageNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Vui lòng nhập tên gói.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDecimalInvariant(DetailPackagePriceTextBox.Text, out var packagePrice) ||
            packagePrice < 0)
        {
            MessageBox.Show("Giá gói không hợp lệ.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var packageType = DetailPackageTypeComboBox.SelectedIndex == 0 ? 0 : 1;
        if (!int.TryParse(DetailTrainingDaysTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var trainingDays) ||
            trainingDays < 1)
        {
            MessageBox.Show("Số ngày tập phải là số nguyên >= 1.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        int? ptId = DetailPtComboBox.SelectedItem is PtPickItem pick && pick.Mode == PtPickMode.AssignedPt
            ? pick.PtId
            : null;
        if (packageType == 0)
        {
            ptId = null;
        }

        var status = DetailStatusComboBox.SelectedIndex == 0
            ? (int)PackageStatus.OnSale
            : (int)PackageStatus.Discontinued;

        var body = new
        {
            packageName = name,
            packageType,
            ptId,
            packagePrice,
            trainingDays,
            status
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/packages/{_selected.PackageId}", body);
            if (!response.IsSuccessStatusCode)
            {
                var txt = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Cập nhật thất bại.\n{txt}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể gọi API.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadPackagesAsync();
        var refreshed = _rows.FirstOrDefault(r => r.PackageId == _selected.PackageId);
        if (refreshed is not null)
        {
            _selected = refreshed;
            FillDetail(refreshed);
            UpdateToggleStatusButton(refreshed.StatusEnum);
        }

        SetDetailEditingState(false);
    }

    private async void TogglePackageStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null || _currentRole != UserRole.Admin)
        {
            return;
        }

        var newStatus = _selected.StatusEnum == (int)PackageStatus.OnSale
            ? (int)PackageStatus.Discontinued
            : (int)PackageStatus.OnSale;
        var body = new
        {
            packageName = _selected.PackageName,
            packageType = _selected.PackageTypeEnum,
            ptId = _selected.PtId,
            packagePrice = _selected.PackagePrice,
            trainingDays = _selected.TrainingDays,
            status = newStatus
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/packages/{_selected.PackageId}", body);
            if (!response.IsSuccessStatusCode)
            {
                var txt = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"Cập nhật trạng thái thất bại.\n{txt}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadPackagesAsync();
        var refreshed = _rows.FirstOrDefault(r => r.PackageId == _selected.PackageId);
        if (refreshed is not null)
        {
            _selected = refreshed;
            FillDetail(refreshed);
            UpdateToggleStatusButton(refreshed.StatusEnum);
        }
    }

    private void UpdateToggleStatusButton(int statusEnum)
    {
        TogglePackageStatusButton.Content = statusEnum == (int)PackageStatus.OnSale ? "Ngừng bán" : "Đưa lại bán";
        TogglePackageStatusButton.Style = statusEnum == (int)PackageStatus.OnSale
            ? (Style)FindResource("Style.Button.Warning")
            : (Style)FindResource("Style.Button.Success");
    }

    private void SetDetailEditingState(bool editing)
    {
        DetailPackageNameTextBox.IsReadOnly = !editing;
        DetailPackagePriceTextBox.IsReadOnly = !editing;
        DetailTrainingDaysTextBox.IsReadOnly = !editing;
        DetailPackageTypeComboBox.IsEnabled = editing;
        DetailStatusComboBox.IsEnabled = editing;
        UpdateDetailWeeklyFieldsVisibility();
        UpdateDetailPtComboBoxAvailability(editing);

        DetailViewModePanel.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
        DetailEditModePanel.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string BuildPtColumnDisplay(PackageApiResponse p)
    {
        if (p.PackageTypeEnum == 0)
        {
            return "Không đi kèm PT";
        }

        if (p.PTId is null or <= 0)
        {
            return "Chưa phân công";
        }

        return string.IsNullOrWhiteSpace(p.PtName) ? $"PT #{p.PTId}" : p.PtName;
    }

    private static bool TryParseDecimalInvariant(string? text, out decimal value)
    {
        var s = text?.Trim().Replace(',', '.') ?? string.Empty;
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }

    private sealed class PackageListRow
    {
        public int PackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public string PackageType { get; set; } = string.Empty;
        public string PtName { get; set; } = "-";
        public string PackagePriceDisplay { get; set; } = string.Empty;
        public string TrainingDaysDisplay { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int StatusEnum { get; set; }
        public int PackageTypeEnum { get; set; }
        public int? PtId { get; set; }
        public decimal PackagePrice { get; set; }
        public int TrainingDays { get; set; }
        public DateTime CreatedAt { get; set; }

        public static PackageListRow FromApi(PackageApiResponse p)
        {
            return new PackageListRow
            {
                PackageId = p.PackageId,
                PackageName = p.PackageName,
                PackageType = string.IsNullOrWhiteSpace(p.PackageType) ? "-" : p.PackageType,
                PtName = BuildPtColumnDisplay(p),
                PackagePriceDisplay = p.PackagePrice.ToString("N0", CultureInfo.InvariantCulture),
                TrainingDaysDisplay = p.TrainingDays.ToString(CultureInfo.InvariantCulture),
                Status = p.Status,
                StatusEnum = (int)p.StatusEnum,
                PackageTypeEnum = (int)p.PackageTypeEnum,
                PtId = p.PTId,
                PackagePrice = p.PackagePrice,
                TrainingDays = p.TrainingDays,
                CreatedAt = p.CreatedAt
            };
        }
    }

    private sealed class PackageApiResponse
    {
        public int PackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public int PackageTypeEnum { get; set; }
        public string PackageType { get; set; } = string.Empty;
        public int? PTId { get; set; }
        public string? PtName { get; set; }
        public decimal PackagePrice { get; set; }
        public int TrainingDays { get; set; }
        public int StatusEnum { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    private sealed class PtApiItem
    {
        public int PtId { get; set; }
        public string FullName { get; set; } = string.Empty;
    }

    private sealed class PtPickItem
    {
        public int? PtId { get; }
        public string FullName { get; }
        public PtPickMode Mode { get; }

        public PtPickItem(int? ptId, string fullName, PtPickMode mode)
        {
            PtId = ptId;
            FullName = fullName;
            Mode = mode;
        }
    }

    private enum PtFilterMode
    {
        All,
        NoPtIncluded,
        Unassigned,
        ById
    }

    private enum PtPickMode
    {
        NoPtIncluded,
        Unassigned,
        AssignedPt
    }

    private sealed record PtFilterItem(string Display, PtFilterMode Mode, int? PtId);

    private void CreatePackageTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CreatePackageTypeComboBox is null)
        {
            return;
        }

        UpdateCreateWeeklyFieldsVisibility();

        // SelectionChanged có thể bắn trong lúc InitializeComponent(), khi CreatePtComboBox chưa được gán.
        if (CreatePtComboBox is null)
        {
            return;
        }

        UpdateCreatePtComboBoxAvailability();
    }

    private void DetailPackageTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DetailTrainingDaysPanel is null || DetailPackageTypeComboBox is null)
        {
            return;
        }

        UpdateDetailWeeklyFieldsVisibility();

        if (_suppressPackageTypeSelectionChange)
        {
            return;
        }

        if (DetailPtComboBox is null)
        {
            return;
        }

        UpdateDetailPtComboBoxAvailability();
    }

    private void UpdateCreatePtComboBoxAvailability()
    {
        if (CreatePtComboBox is null || CreatePackageTypeComboBox is null)
        {
            return;
        }

        if (CreatePackageTypeComboBox.SelectedIndex == 0)
        {
            CreatePtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.NoPtIncluded);
            CreatePtComboBox.IsEnabled = false;
            return;
        }

        if (CreatePtComboBox.SelectedItem is PtPickItem currentPick && currentPick.Mode == PtPickMode.NoPtIncluded)
        {
            CreatePtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.Unassigned);
        }

        CreatePtComboBox.IsEnabled = true;
    }

    private void UpdateDetailPtComboBoxAvailability(bool? forceEditingState = null)
    {
        if (DetailPtComboBox is null || DetailPackageTypeComboBox is null || DetailEditModePanel is null)
        {
            return;
        }

        var isEditing = forceEditingState ?? DetailEditModePanel.Visibility == Visibility.Visible;
        var isIndependentPackage = DetailPackageTypeComboBox.SelectedIndex == 0;
        if (isIndependentPackage)
        {
            DetailPtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.NoPtIncluded);
            DetailPtComboBox.IsEnabled = false;
            return;
        }

        if (DetailPtComboBox.SelectedItem is PtPickItem currentPick && currentPick.Mode == PtPickMode.NoPtIncluded)
        {
            DetailPtComboBox.SelectedItem = _ptPickItems.FirstOrDefault(x => x.Mode == PtPickMode.Unassigned);
        }

        DetailPtComboBox.IsEnabled = isEditing;
    }

    private void UpdateCreateWeeklyFieldsVisibility()
    {
        if (CreateTrainingDaysPanel is null ||
            CreatePackageTypeComboBox is null)
        {
            return;
        }

        CreateTrainingDaysPanel.Visibility = Visibility.Visible;
    }

    private void UpdateDetailWeeklyFieldsVisibility()
    {
        if (DetailTrainingDaysPanel is null ||
            DetailPackageTypeComboBox is null)
        {
            return;
        }

        DetailTrainingDaysPanel.Visibility = Visibility.Visible;
    }
}

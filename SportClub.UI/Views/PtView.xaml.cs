using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class PtView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PT> _pts = new();
    private readonly UserRole _currentRole;
    private readonly DispatcherTimer _searchDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _isFormattingDateInput;
    private PT? _selectedPt;
    private PT? _editingBackupPt;

    public PtView(UserRole currentRole)
    {
        _currentRole = currentRole;
        InitializeComponent();
        PtsGrid.ItemsSource = _pts;
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        ToggleActivePtButton.IsEnabled = _currentRole == UserRole.Admin;
        SetDetailEditingState(false);
        await LoadPtsAsync();
    }

    private async Task LoadPtsAsync()
    {
        try
        {
            var searchTerm = SearchTextBox.Text.Trim();
            var onlyActive = OnlyActivePtsCheckBox.IsChecked == true;
            var requestUri = BuildPtsQueryUri(searchTerm, onlyActive);
            var ptsFromApi = await HttpClient.GetFromJsonAsync<List<PtApiResponse>>(requestUri);
            _pts.Clear();

            foreach (var pt in ptsFromApi ?? [])
            {
                _pts.Add(ToPtModel(pt));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể tải danh sách PT từ backend.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        await LoadPtsAsync();
    }

    private async void OnlyActivePtsCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        await LoadPtsAsync();
    }

    private void DateTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(ch => !char.IsDigit(ch));
    }

    private void DateTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isFormattingDateInput || sender is not TextBox textBox)
        {
            return;
        }

        _isFormattingDateInput = true;

        var digits = new string(textBox.Text.Where(char.IsDigit).Take(8).ToArray());
        var formattedText = digits.Length switch
        {
            <= 2 => digits,
            <= 4 => $"{digits[..2]}-{digits[2..]}",
            _ => $"{digits[..2]}-{digits[2..4]}-{digits[4..]}"
        };

        textBox.Text = formattedText;
        textBox.CaretIndex = textBox.Text.Length;

        _isFormattingDateInput = false;
    }

    private void PtsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid)
        {
            dataGrid.SelectedItem = null;
        }
    }

    private void OpenCreatePtPopupButton_Click(object sender, RoutedEventArgs e)
    {
        ClearCreatePtInputs();
        CreatePtPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreatePtPopupButton_Click(object sender, RoutedEventArgs e)
    {
        CreatePtPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void SaveCreatePtButton_Click(object sender, RoutedEventArgs e)
    {
        var fullName = CreateFullNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Vui lòng nhập Họ tên.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDateOfBirth(CreateDateOfBirthTextBox.Text, out var dateOfBirth))
        {
            MessageBox.Show("Ngày sinh không hợp lệ. Định dạng đề xuất: dd-MM-yyyy.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var request = new CreatePtRequest
        {
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            PhoneNumber = NormalizeNullable(CreatePhoneNumberTextBox.Text),
            Email = NormalizeNullable(CreateEmailTextBox.Text),
            CitizenId = NormalizeNullable(CreateCitizenIdTextBox.Text),
            Address = NormalizeNullable(CreateAddressTextBox.Text)
        };

        try
        {
            var response = await HttpClient.PostAsJsonAsync("api/pts", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Tạo PT thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để tạo PT.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadPtsAsync();
        CreatePtPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private void ViewPtDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not PT pt)
        {
            return;
        }

        _selectedPt = pt;
        FillDetailInputs(pt);
        UpdateToggleActiveButton(pt.IsActive);
        SetDetailEditingState(false);
        PtDetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private void ClosePtDetailPopupButton_Click(object sender, RoutedEventArgs e)
    {
        PtDetailPopupOverlay.Visibility = Visibility.Collapsed;
        _selectedPt = null;
        _editingBackupPt = null;
        SetDetailEditingState(false);
    }

    private void StartEditPtButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPt is null)
        {
            return;
        }

        _editingBackupPt = ClonePt(_selectedPt);
        SetDetailEditingState(true);
    }

    private void CancelEditPtButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingBackupPt is not null)
        {
            FillDetailInputs(_editingBackupPt);
            _selectedPt = ClonePt(_editingBackupPt);
        }

        SetDetailEditingState(false);
    }

    private async void SaveEditPtButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPt is null)
        {
            return;
        }

        var fullName = DetailFullNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Vui lòng nhập Họ tên.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDateOfBirth(DetailDateOfBirthTextBox.Text, out var dateOfBirth))
        {
            MessageBox.Show("Ngày sinh không hợp lệ. Định dạng đề xuất: dd-MM-yyyy.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var request = new UpdatePtRequest
        {
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            PhoneNumber = NormalizeNullable(DetailPhoneNumberTextBox.Text),
            Email = NormalizeNullable(DetailEmailTextBox.Text),
            CitizenId = NormalizeNullable(DetailCitizenIdTextBox.Text),
            Address = NormalizeNullable(DetailAddressTextBox.Text),
            IsActive = _selectedPt.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/pts/{_selectedPt.PTId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật PT thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật PT.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadPtsAsync();

        var refreshedPt = _pts.FirstOrDefault(x => x.PTId == _selectedPt.PTId);
        if (refreshedPt is not null)
        {
            _selectedPt = refreshedPt;
            FillDetailInputs(refreshedPt);
            UpdateToggleActiveButton(refreshedPt.IsActive);
        }

        SetDetailEditingState(false);
    }

    private async void TogglePtActiveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedPt is null || _currentRole != UserRole.Admin)
        {
            return;
        }

        var request = new UpdatePtRequest
        {
            FullName = _selectedPt.FullName,
            DateOfBirth = _selectedPt.DateOfBirth,
            PhoneNumber = _selectedPt.PhoneNumber,
            Email = _selectedPt.Email,
            CitizenId = _selectedPt.CitizenId,
            Address = _selectedPt.Address,
            IsActive = !_selectedPt.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/pts/{_selectedPt.PTId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật trạng thái PT thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật trạng thái PT.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadPtsAsync();

        var refreshedPt = _pts.FirstOrDefault(x => x.PTId == _selectedPt.PTId);
        if (refreshedPt is not null)
        {
            _selectedPt = refreshedPt;
            FillDetailInputs(refreshedPt);
            UpdateToggleActiveButton(refreshedPt.IsActive);
        }
    }

    private void FillDetailInputs(PT pt)
    {
        DetailPtIdTextBox.Text = pt.PTId.ToString();
        DetailFullNameTextBox.Text = pt.FullName;
        DetailDateOfBirthTextBox.Text = pt.DateOfBirth?.ToString("dd-MM-yyyy") ?? string.Empty;
        DetailPhoneNumberTextBox.Text = pt.PhoneNumber ?? string.Empty;
        DetailEmailTextBox.Text = pt.Email ?? string.Empty;
        DetailCitizenIdTextBox.Text = pt.CitizenId ?? string.Empty;
        DetailAddressTextBox.Text = pt.Address ?? string.Empty;
        DetailCreatedAtTextBox.Text = FormatCreatedAtForDisplay(pt.CreatedAt);
    }

    private static string FormatCreatedAtForDisplay(DateTime createdAt)
    {
        var local = createdAt.Kind == DateTimeKind.Utc ? createdAt.ToLocalTime() : createdAt;
        return local.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private void SetDetailEditingState(bool isEditing)
    {
        DetailFullNameTextBox.IsReadOnly = !isEditing;
        DetailDateOfBirthTextBox.IsReadOnly = !isEditing;
        DetailPhoneNumberTextBox.IsReadOnly = !isEditing;
        DetailEmailTextBox.IsReadOnly = !isEditing;
        DetailCitizenIdTextBox.IsReadOnly = !isEditing;
        DetailAddressTextBox.IsReadOnly = !isEditing;

        DetailViewModePanel.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
        DetailEditModePanel.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateToggleActiveButton(bool isActive)
    {
        ToggleActivePtButton.Content = isActive ? "Vô hiệu hóa" : "Kích hoạt";
        ToggleActivePtButton.Style = isActive
            ? (Style)FindResource("Style.Button.Danger")
            : (Style)FindResource("Style.Button.Success");
    }

    private void ClearCreatePtInputs()
    {
        CreateFullNameTextBox.Text = string.Empty;
        CreateDateOfBirthTextBox.Text = string.Empty;
        CreatePhoneNumberTextBox.Text = string.Empty;
        CreateEmailTextBox.Text = string.Empty;
        CreateCitizenIdTextBox.Text = string.Empty;
        CreateAddressTextBox.Text = string.Empty;
    }

    private static string? NormalizeNullable(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool TryParseDateOfBirth(string input, out DateOnly? dateOfBirth)
    {
        var normalizedInput = input.Trim();
        if (string.IsNullOrWhiteSpace(normalizedInput))
        {
            dateOfBirth = null;
            return true;
        }

        var supportedFormats = new[] { "dd-MM-yyyy", "d-M-yyyy", "yyyy-MM-dd", "yyyy-M-d" };
        foreach (var format in supportedFormats)
        {
            if (DateOnly.TryParseExact(normalizedInput, format, null, DateTimeStyles.None, out var parsedDateOfBirth))
            {
                dateOfBirth = parsedDateOfBirth;
                return true;
            }
        }

        dateOfBirth = null;
        return false;
    }

    private static PT ClonePt(PT pt)
    {
        return new PT
        {
            PTId = pt.PTId,
            FullName = pt.FullName,
            DateOfBirth = pt.DateOfBirth,
            PhoneNumber = pt.PhoneNumber,
            Email = pt.Email,
            CitizenId = pt.CitizenId,
            Address = pt.Address,
            CreatedAt = pt.CreatedAt,
            IsActive = pt.IsActive
        };
    }

    private static PT ToPtModel(PtApiResponse response)
    {
        return new PT
        {
            PTId = response.PtId,
            FullName = response.FullName,
            DateOfBirth = response.DateOfBirth,
            PhoneNumber = response.PhoneNumber,
            Email = response.Email,
            CitizenId = response.CitizenId,
            Address = response.Address,
            CreatedAt = response.CreatedAt,
            IsActive = response.IsActive
        };
    }

    private class PtApiResponse
    {
        public int PtId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }

    private class CreatePtRequest
    {
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
    }

    private class UpdatePtRequest
    {
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
    }

    private static string BuildPtsQueryUri(string searchTerm, bool onlyActive)
    {
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            queryParts.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");
        }

        queryParts.Add(onlyActive ? "onlyActive=true" : "onlyActive=false");

        return queryParts.Count == 0 ? "api/pts" : $"api/pts?{string.Join("&", queryParts)}";
    }
}

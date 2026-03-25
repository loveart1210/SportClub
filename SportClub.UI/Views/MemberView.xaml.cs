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

public partial class MemberView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<Member> _members = new();
    private readonly UserRole _currentRole;
    private readonly DispatcherTimer _searchDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _isFormattingDateInput;
    private Member? _selectedMember;
    private Member? _editingBackupMember;

    public MemberView(UserRole currentRole)
    {
        _currentRole = currentRole;
        InitializeComponent();
        MembersGrid.ItemsSource = _members;
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SetDetailEditingState(false);
        await LoadMembersAsync();
    }

    private async Task LoadMembersAsync()
    {
        try
        {
            var searchTerm = SearchTextBox.Text.Trim();
            var onlyActive = OnlyActiveMembersCheckBox.IsChecked == true;
            var requestUri = BuildMembersQueryUri(searchTerm, onlyActive);
            var membersFromApi = await HttpClient.GetFromJsonAsync<List<MemberApiResponse>>(requestUri);
            _members.Clear();

            foreach (var member in membersFromApi ?? [])
            {
                _members.Add(ToMemberModel(member));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể tải danh sách Member từ backend.\nChi tiết: {ex.Message}",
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
        await LoadMembersAsync();
    }

    private async void OnlyActiveMembersCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        await LoadMembersAsync();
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

    private void MembersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid)
        {
            dataGrid.SelectedItem = null;
        }
    }

    private void OpenCreateMemberPopupButton_Click(object sender, RoutedEventArgs e)
    {
        ClearCreateMemberInputs();
        CreateMemberPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreateMemberPopupButton_Click(object sender, RoutedEventArgs e)
    {
        CreateMemberPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void SaveCreateMemberButton_Click(object sender, RoutedEventArgs e)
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

        var request = new CreateMemberRequest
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
            var response = await HttpClient.PostAsJsonAsync("api/members", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Tạo Member thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để tạo Member.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadMembersAsync();
        CreateMemberPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private void ViewMemberDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not Member member)
        {
            return;
        }

        _selectedMember = member;
        FillDetailInputs(member);
        UpdateToggleActiveButton(member.IsActive);
        ApplyMemberActiveToggleForRole(member);
        SetDetailEditingState(false);
        MemberDetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CloseMemberDetailPopupButton_Click(object sender, RoutedEventArgs e)
    {
        MemberDetailPopupOverlay.Visibility = Visibility.Collapsed;
        _selectedMember = null;
        _editingBackupMember = null;
        SetDetailEditingState(false);
    }

    private void StartEditMemberButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMember is null)
        {
            return;
        }

        _editingBackupMember = CloneMember(_selectedMember);
        SetDetailEditingState(true);
    }

    private void CancelEditMemberButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingBackupMember is not null)
        {
            FillDetailInputs(_editingBackupMember);
            _selectedMember = CloneMember(_editingBackupMember);
        }

        SetDetailEditingState(false);
    }

    private async void SaveEditMemberButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMember is null)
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

        var request = new UpdateMemberRequest
        {
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            PhoneNumber = NormalizeNullable(DetailPhoneNumberTextBox.Text),
            Email = NormalizeNullable(DetailEmailTextBox.Text),
            CitizenId = NormalizeNullable(DetailCitizenIdTextBox.Text),
            Address = NormalizeNullable(DetailAddressTextBox.Text),
            IsActive = _selectedMember.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/members/{_selectedMember.MemberId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật Member thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật Member.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadMembersAsync();

        var refreshedMember = _members.FirstOrDefault(x => x.MemberId == _selectedMember.MemberId);
        if (refreshedMember is not null)
        {
            _selectedMember = refreshedMember;
            FillDetailInputs(refreshedMember);
            UpdateToggleActiveButton(refreshedMember.IsActive);
            ApplyMemberActiveToggleForRole(refreshedMember);
        }

        SetDetailEditingState(false);
    }

    private async void ToggleMemberActiveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedMember is null)
        {
            return;
        }

        if (_currentRole == UserRole.Receptionist && _selectedMember.IsActive)
        {
            MessageBox.Show("Bạn không có quyền vô hiệu hóa thành viên.", "Không có quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var request = new UpdateMemberRequest
        {
            FullName = _selectedMember.FullName,
            DateOfBirth = _selectedMember.DateOfBirth,
            PhoneNumber = _selectedMember.PhoneNumber,
            Email = _selectedMember.Email,
            CitizenId = _selectedMember.CitizenId,
            Address = _selectedMember.Address,
            IsActive = !_selectedMember.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/members/{_selectedMember.MemberId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật trạng thái Member thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật trạng thái Member.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadMembersAsync();

        var refreshedMember = _members.FirstOrDefault(x => x.MemberId == _selectedMember.MemberId);
        if (refreshedMember is not null)
        {
            _selectedMember = refreshedMember;
            FillDetailInputs(refreshedMember);
            UpdateToggleActiveButton(refreshedMember.IsActive);
            ApplyMemberActiveToggleForRole(refreshedMember);
        }
    }

    private void ApplyMemberActiveToggleForRole(Member member)
    {
        if (_currentRole == UserRole.Admin)
        {
            ToggleActiveMemberButton.Visibility = Visibility.Visible;
            return;
        }

        ToggleActiveMemberButton.Visibility = member.IsActive ? Visibility.Collapsed : Visibility.Visible;
    }

    private void FillDetailInputs(Member member)
    {
        DetailMemberIdTextBox.Text = member.MemberId.ToString();
        DetailFullNameTextBox.Text = member.FullName;
        DetailDateOfBirthTextBox.Text = member.DateOfBirth?.ToString("dd-MM-yyyy") ?? string.Empty;
        DetailPhoneNumberTextBox.Text = member.PhoneNumber ?? string.Empty;
        DetailEmailTextBox.Text = member.Email ?? string.Empty;
        DetailCitizenIdTextBox.Text = member.CitizenId ?? string.Empty;
        DetailAddressTextBox.Text = member.Address ?? string.Empty;
        DetailCreatedAtTextBox.Text = FormatCreatedAtForDisplay(member.CreatedAt);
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
        ToggleActiveMemberButton.Content = isActive ? "Vô hiệu hóa" : "Kích hoạt";
        ToggleActiveMemberButton.Style = isActive
            ? (Style)FindResource("Style.Button.Danger")
            : (Style)FindResource("Style.Button.Success");
    }

    private void ClearCreateMemberInputs()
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
            if (DateOnly.TryParseExact(normalizedInput, format, null, System.Globalization.DateTimeStyles.None, out var parsedDateOfBirth))
            {
                dateOfBirth = parsedDateOfBirth;
                return true;
            }
        }

        dateOfBirth = null;
        return false;
    }

    private static Member CloneMember(Member member)
    {
        return new Member
        {
            MemberId = member.MemberId,
            FullName = member.FullName,
            DateOfBirth = member.DateOfBirth,
            PhoneNumber = member.PhoneNumber,
            Email = member.Email,
            CitizenId = member.CitizenId,
            Address = member.Address,
            CreatedAt = member.CreatedAt,
            IsActive = member.IsActive
        };
    }

    private static Member ToMemberModel(MemberApiResponse response)
    {
        return new Member
        {
            MemberId = response.MemberId,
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

    private class MemberApiResponse
    {
        public int MemberId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }

    private class CreateMemberRequest
    {
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
    }

    private class UpdateMemberRequest
    {
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
    }

    private static string BuildMembersQueryUri(string searchTerm, bool onlyActive)
    {
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            queryParts.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");
        }

        queryParts.Add(onlyActive ? "onlyActive=true" : "onlyActive=false");

        return queryParts.Count == 0 ? "api/members" : $"api/members?{string.Join("&", queryParts)}";
    }
}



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

namespace SportClub.UI.Views.Admin;

public partial class AccountView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<Account> _accounts = new();
    private readonly UserRole _currentRole;
    private readonly DispatcherTimer _searchDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _isFormattingDateInput;
    private Account? _selectedAccount;
    private Account? _editingBackupAccount;

    public AccountView(UserRole currentRole)
    {
        _currentRole = currentRole;
        InitializeComponent();

        if (_currentRole != UserRole.Admin)
        {
            SetAccessDeniedUi();
            return;
        }

        AccountsGrid.ItemsSource = _accounts;
        CreateRoleComboBox.ItemsSource = Enum.GetValues(typeof(UserRole)).Cast<UserRole>().ToList();
        DetailRoleComboBox.ItemsSource = Enum.GetValues(typeof(UserRole)).Cast<UserRole>().ToList();

        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;
        Loaded += OnLoaded;
    }

    private void SetAccessDeniedUi()
    {
        AccessDeniedTextBlock.Visibility = Visibility.Visible;
        MainContentGrid.Visibility = Visibility.Collapsed;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            return;
        }

        SetDetailEditingState(false);
        await LoadAccountsAsync();
    }

    private async Task LoadAccountsAsync()
    {
        try
        {
            var searchTerm = SearchTextBox.Text.Trim();
            var onlyActive = OnlyActiveAccountsCheckBox.IsChecked == true;
            var requestUri = BuildAccountsQueryUri(searchTerm, onlyActive);
            var accountsFromApi = await HttpClient.GetFromJsonAsync<List<AccountApiResponse>>(requestUri);
            _accounts.Clear();

            foreach (var item in accountsFromApi ?? [])
            {
                _accounts.Add(ToAccountModel(item));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể tải danh sách tài khoản từ backend.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            return;
        }

        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _searchDebounceTimer.Stop();
        await LoadAccountsAsync();
    }

    private async void OnlyActiveAccountsCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (_currentRole != UserRole.Admin)
        {
            return;
        }

        await LoadAccountsAsync();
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

    private void AccountsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid)
        {
            dataGrid.SelectedItem = null;
        }
    }

    private void OpenCreateAccountPopupButton_Click(object sender, RoutedEventArgs e)
    {
        ClearCreateAccountInputs();
        CreateAccountPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreateAccountPopupButton_Click(object sender, RoutedEventArgs e)
    {
        CreateAccountPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void SaveCreateAccountButton_Click(object sender, RoutedEventArgs e)
    {
        var username = CreateUsernameTextBox.Text.Trim();
        var fullName = CreateFullNameTextBox.Text.Trim();
        var password = CreatePasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username))
        {
            MessageBox.Show("Vui lòng nhập Username.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Vui lòng nhập Họ tên.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Vui lòng nhập mật khẩu cho tài khoản mới.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CreateRoleComboBox.SelectedItem is not UserRole role)
        {
            MessageBox.Show("Vui lòng chọn vai trò.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDateOfBirth(CreateDateOfBirthTextBox.Text, out var dateOfBirth))
        {
            MessageBox.Show("Ngày sinh không hợp lệ. Định dạng đề xuất: dd-MM-yyyy.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var request = new CreateAccountRequest
        {
            Username = username,
            Password = password,
            FullName = fullName,
            Role = role,
            DateOfBirth = dateOfBirth,
            PhoneNumber = NormalizeNullable(CreatePhoneNumberTextBox.Text),
            Email = NormalizeNullable(CreateEmailTextBox.Text),
            CitizenId = NormalizeNullable(CreateCitizenIdTextBox.Text),
            Address = NormalizeNullable(CreateAddressTextBox.Text)
        };

        try
        {
            var response = await HttpClient.PostAsJsonAsync("api/accounts", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Tạo tài khoản thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để tạo tài khoản.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadAccountsAsync();
        CreateAccountPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private void ViewAccountDetailButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element || element.DataContext is not Account account)
        {
            return;
        }

        _selectedAccount = account;
        FillDetailInputs(account);
        UpdateToggleActiveButton(account.IsActive);
        SetDetailEditingState(false);
        AccountDetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private void CloseAccountDetailPopupButton_Click(object sender, RoutedEventArgs e)
    {
        AccountDetailPopupOverlay.Visibility = Visibility.Collapsed;
        _selectedAccount = null;
        _editingBackupAccount = null;
        SetDetailEditingState(false);
    }

    private void StartEditAccountButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAccount is null)
        {
            return;
        }

        _editingBackupAccount = CloneAccount(_selectedAccount);
        SetDetailEditingState(true);
    }

    private void CancelEditAccountButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingBackupAccount is not null)
        {
            FillDetailInputs(_editingBackupAccount);
            _selectedAccount = CloneAccount(_editingBackupAccount);
        }

        SetDetailEditingState(false);
    }

    private async void SaveEditAccountButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAccount is null)
        {
            return;
        }

        var username = DetailUsernameTextBox.Text.Trim();
        var fullName = DetailFullNameTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(username))
        {
            MessageBox.Show("Vui lòng nhập Username.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            MessageBox.Show("Vui lòng nhập Họ tên.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (DetailRoleComboBox.SelectedItem is not UserRole role)
        {
            MessageBox.Show("Vui lòng chọn vai trò.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDateOfBirth(DetailDateOfBirthTextBox.Text, out var dateOfBirth))
        {
            MessageBox.Show("Ngày sinh không hợp lệ. Định dạng đề xuất: dd-MM-yyyy.", "Dữ liệu không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var passwordTrimmed = DetailPasswordBox.Password.Trim();
        var request = new UpdateAccountRequest
        {
            Username = username,
            Password = string.IsNullOrWhiteSpace(passwordTrimmed) ? null : passwordTrimmed,
            FullName = fullName,
            Role = role,
            DateOfBirth = dateOfBirth,
            PhoneNumber = NormalizeNullable(DetailPhoneNumberTextBox.Text),
            Email = NormalizeNullable(DetailEmailTextBox.Text),
            CitizenId = NormalizeNullable(DetailCitizenIdTextBox.Text),
            Address = NormalizeNullable(DetailAddressTextBox.Text),
            IsActive = _selectedAccount.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/accounts/{_selectedAccount.AccountId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật tài khoản thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật tài khoản.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadAccountsAsync();

        var refreshed = _accounts.FirstOrDefault(x => x.AccountId == _selectedAccount.AccountId);
        if (refreshed is not null)
        {
            _selectedAccount = refreshed;
            FillDetailInputs(refreshed);
            UpdateToggleActiveButton(refreshed.IsActive);
        }

        SetDetailEditingState(false);
    }

    private async void ToggleAccountActiveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAccount is null)
        {
            return;
        }

        var request = new UpdateAccountRequest
        {
            Username = _selectedAccount.Username,
            Password = null,
            FullName = _selectedAccount.FullName,
            Role = _selectedAccount.Role,
            DateOfBirth = _selectedAccount.DateOfBirth,
            PhoneNumber = _selectedAccount.PhoneNumber,
            Email = _selectedAccount.Email,
            CitizenId = _selectedAccount.CitizenId,
            Address = _selectedAccount.Address,
            IsActive = !_selectedAccount.IsActive
        };

        try
        {
            var response = await HttpClient.PutAsJsonAsync($"api/accounts/{_selectedAccount.AccountId}", request);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                MessageBox.Show(
                    $"Cập nhật trạng thái tài khoản thất bại. Mã lỗi: {(int)response.StatusCode}\n{responseBody}",
                    "Lỗi backend",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không thể gọi backend để cập nhật trạng thái.\nChi tiết: {ex.Message}",
                "Lỗi kết nối backend",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        await LoadAccountsAsync();

        var refreshed = _accounts.FirstOrDefault(x => x.AccountId == _selectedAccount.AccountId);
        if (refreshed is not null)
        {
            _selectedAccount = refreshed;
            FillDetailInputs(refreshed);
            UpdateToggleActiveButton(refreshed.IsActive);
        }
    }

    private void FillDetailInputs(Account account)
    {
        DetailAccountIdTextBox.Text = account.AccountId.ToString();
        DetailUsernameTextBox.Text = account.Username;
        DetailFullNameTextBox.Text = account.FullName;
        DetailRoleComboBox.SelectedItem = account.Role;
        DetailDateOfBirthTextBox.Text = account.DateOfBirth?.ToString("dd-MM-yyyy") ?? string.Empty;
        DetailPhoneNumberTextBox.Text = account.PhoneNumber ?? string.Empty;
        DetailEmailTextBox.Text = account.Email ?? string.Empty;
        DetailCitizenIdTextBox.Text = account.CitizenId ?? string.Empty;
        DetailAddressTextBox.Text = account.Address ?? string.Empty;
        DetailCreatedAtTextBox.Text = FormatCreatedAtForDisplay(account.CreatedAt);
        DetailPasswordBox.Password = string.Empty;
    }

    private static string FormatCreatedAtForDisplay(DateTime createdAt)
    {
        var local = createdAt.Kind == DateTimeKind.Utc ? createdAt.ToLocalTime() : createdAt;
        return local.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private void SetDetailEditingState(bool isEditing)
    {
        DetailUsernameTextBox.IsReadOnly = !isEditing;
        DetailFullNameTextBox.IsReadOnly = !isEditing;
        DetailDateOfBirthTextBox.IsReadOnly = !isEditing;
        DetailPhoneNumberTextBox.IsReadOnly = !isEditing;
        DetailEmailTextBox.IsReadOnly = !isEditing;
        DetailCitizenIdTextBox.IsReadOnly = !isEditing;
        DetailAddressTextBox.IsReadOnly = !isEditing;
        DetailRoleComboBox.IsEnabled = isEditing;
        DetailPasswordPanel.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
        if (!isEditing)
        {
            DetailPasswordBox.Password = string.Empty;
        }

        DetailViewModePanel.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
        DetailEditModePanel.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateToggleActiveButton(bool isActive)
    {
        ToggleActiveAccountButton.Content = isActive ? "Vô hiệu hóa" : "Kích hoạt";
        ToggleActiveAccountButton.Style = isActive
            ? (Style)FindResource("Style.Button.Danger")
            : (Style)FindResource("Style.Button.Success");
    }

    private void ClearCreateAccountInputs()
    {
        CreateUsernameTextBox.Text = string.Empty;
        CreatePasswordBox.Password = string.Empty;
        CreateFullNameTextBox.Text = string.Empty;
        CreateRoleComboBox.SelectedItem = UserRole.Receptionist;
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
            if (DateOnly.TryParseExact(normalizedInput, format, null, DateTimeStyles.None, out var parsed))
            {
                dateOfBirth = parsed;
                return true;
            }
        }

        dateOfBirth = null;
        return false;
    }

    private static Account CloneAccount(Account account)
    {
        return new Account
        {
            AccountId = account.AccountId,
            Username = account.Username,
            PasswordHash = account.PasswordHash,
            FullName = account.FullName,
            DateOfBirth = account.DateOfBirth,
            PhoneNumber = account.PhoneNumber,
            Email = account.Email,
            CitizenId = account.CitizenId,
            Address = account.Address,
            Role = account.Role,
            CreatedAt = account.CreatedAt,
            IsActive = account.IsActive
        };
    }

    private static Account ToAccountModel(AccountApiResponse response)
    {
        return new Account
        {
            AccountId = response.AccountId,
            Username = response.Username,
            PasswordHash = string.Empty,
            FullName = response.FullName,
            DateOfBirth = response.DateOfBirth,
            PhoneNumber = response.PhoneNumber,
            Email = response.Email,
            CitizenId = response.CitizenId,
            Address = response.Address,
            Role = response.Role,
            CreatedAt = response.CreatedAt,
            IsActive = response.IsActive
        };
    }

    private class AccountApiResponse
    {
        public int AccountId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    private class CreateAccountRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
    }

    private class UpdateAccountRequest
    {
        public string Username { get; set; } = string.Empty;
        public string? Password { get; set; }
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? CitizenId { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; }
    }

    private static string BuildAccountsQueryUri(string searchTerm, bool onlyActive)
    {
        var queryParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            queryParts.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");
        }

        queryParts.Add(onlyActive ? "onlyActive=true" : "onlyActive=false");

        return queryParts.Count == 0 ? "api/accounts" : $"api/accounts?{string.Join("&", queryParts)}";
    }
}

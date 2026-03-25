using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class MemberScheduleView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<MemberScheduleRow> _rows = new();
    private readonly ObservableCollection<MemberPackageOption> _createMemberPackageOptions = new();
    private readonly ObservableCollection<PtOption> _createPtOptions = new();
    private List<ScheduleOption> _allCreateScheduleOptions = [];
    private readonly int _currentAccountId;
    private bool _suppressFilter;
    private MemberScheduleRow? _currentDetail;

    public MemberScheduleView(UserRole _, int currentAccountId)
    {
        _currentAccountId = currentAccountId;
        InitializeComponent();
        MemberSchedulesGrid.ItemsSource = _rows;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadFiltersAsync();
        await LoadRowsAsync();
    }

    private async Task LoadFiltersAsync()
    {
        try
        {
            _suppressFilter = true;
            var members = await HttpClient.GetFromJsonAsync<List<MemberApiItem>>("api/members");
            var memberOptions = new ObservableCollection<MemberOption> { new(0, "Tất cả Member") };
            foreach (var member in members ?? [])
            {
                memberOptions.Add(new MemberOption(member.MemberId, $"{member.FullName} ({member.PhoneNumber ?? "-"})"));
            }

            MemberComboBox.ItemsSource = memberOptions;
            MemberComboBox.SelectedValue = 0;
            CreateMemberComboBox.ItemsSource = memberOptions.Where(x => x.MemberId > 0).ToList();
            CreateMemberPackageComboBox.ItemsSource = _createMemberPackageOptions;
            CreatePtComboBox.ItemsSource = _createPtOptions;

            var schedules = await HttpClient.GetFromJsonAsync<List<ScheduleApiItem>>("api/schedules");
            var scheduleOptions = new ObservableCollection<ScheduleOption> { new(0, "Tất cả phiên PT", 0, string.Empty, string.Empty) };
            foreach (var schedule in schedules ?? [])
            {
                scheduleOptions.Add(new ScheduleOption(
                    schedule.AttendanceSessionId,
                    $"#{schedule.AttendanceSessionId} - PT #{schedule.PtId} ({schedule.PtName}) - {schedule.SessionDate}",
                    schedule.PtId,
                    schedule.PtName,
                    schedule.SessionDate));
            }

            _createPtOptions.Clear();
            foreach (var pt in scheduleOptions
                         .Where(x => x.PtId > 0)
                         .GroupBy(x => new { x.PtId, x.PtName })
                         .Select(g => g.Key)
                         .OrderBy(x => x.PtName))
            {
                _createPtOptions.Add(new PtOption(pt.PtId, $"{pt.PtName} (PT #{pt.PtId})"));
            }

            ScheduleComboBox.ItemsSource = scheduleOptions;
            ScheduleComboBox.SelectedValue = 0;
            _allCreateScheduleOptions = scheduleOptions.Where(x => x.AttendanceSessionId > 0).ToList();
            _suppressFilter = false;
        }
        catch (Exception ex)
        {
            _suppressFilter = false;
            MessageBox.Show($"Không thể tải dữ liệu bộ lọc.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadRowsAsync()
    {
        try
        {
            var queryParts = new List<string>();
            if (MemberComboBox.SelectedValue is int memberId && memberId > 0)
            {
                queryParts.Add($"memberId={memberId}");
            }

            if (ScheduleComboBox.SelectedValue is int attendanceSessionId && attendanceSessionId > 0)
            {
                queryParts.Add($"attendanceSessionId={attendanceSessionId}");
            }

            var uri = queryParts.Count == 0
                ? "api/member-training-schedules"
                : $"api/member-training-schedules?{string.Join("&", queryParts)}";

            var rows = await HttpClient.GetFromJsonAsync<List<ScheduleMemberApiResponse>>(uri);
            _rows.Clear();
            foreach (var row in rows ?? [])
            {
                _rows.Add(MemberScheduleRow.FromApi(row));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải danh sách lịch tập member.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFilter)
        {
            return;
        }

        await LoadRowsAsync();
    }

    private void OpenCreatePopupButton_Click(object sender, RoutedEventArgs e)
    {
        CreateMemberComboBox.SelectedIndex = -1;
        CreateMemberPackageComboBox.SelectedIndex = -1;
        CreateSessionDatePicker.SelectedDate = null;
        CreatePtComboBox.SelectedIndex = -1;
        CreatePackageNameTextBox.Text = string.Empty;
        CreateMemberPackageIdTextBox.Text = string.Empty;
        CreatePopupOverlay.Visibility = Visibility.Visible;
    }

    private void CancelCreatePopupButton_Click(object sender, RoutedEventArgs e)
    {
        CreatePopupOverlay.Visibility = Visibility.Collapsed;
    }

    private async void CreateMemberComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _createMemberPackageOptions.Clear();
        CreateMemberPackageIdTextBox.Text = string.Empty;
        CreatePackageNameTextBox.Text = string.Empty;

        if (CreateMemberComboBox.SelectedValue is not int memberId || memberId <= 0)
        {
            return;
        }

        try
        {
            var memberPackages = await HttpClient.GetFromJsonAsync<List<MemberPackageApiItem>>($"api/memberpackages?memberId={memberId}");
            foreach (var memberPackage in memberPackages ?? [])
            {
                _createMemberPackageOptions.Add(new MemberPackageOption(
                    memberPackage.MemberPackageId,
                    memberPackage.PackageName,
                    $"{memberPackage.PackageName} - MP#{memberPackage.MemberPackageId} (Còn {memberPackage.RemainingSessions} buổi)"));
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải gói member.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CreateMemberPackageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CreateMemberPackageComboBox.SelectedItem is MemberPackageOption memberPackageOption)
        {
            CreateMemberPackageIdTextBox.Text = memberPackageOption.MemberPackageId.ToString(CultureInfo.InvariantCulture);
            CreatePackageNameTextBox.Text = memberPackageOption.PackageName;
            return;
        }

        CreateMemberPackageIdTextBox.Text = string.Empty;
        CreatePackageNameTextBox.Text = string.Empty;
    }

    private void CreateSessionDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        _createPtOptions.Clear();
        CreatePtComboBox.SelectedIndex = -1;

        if (!CreateSessionDatePicker.SelectedDate.HasValue)
        {
            return;
        }

        var selectedDate = CreateSessionDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var ptOptions = _allCreateScheduleOptions
            .Where(x => x.SessionDate == selectedDate)
            .GroupBy(x => new { x.PtId, x.PtName })
            .Select(g => g.Key)
            .OrderBy(x => x.PtName)
            .ToList();

        foreach (var pt in ptOptions)
        {
            _createPtOptions.Add(new PtOption(pt.PtId, $"{pt.PtName} (PT #{pt.PtId})"));
        }
    }

    private async void SaveCreateButton_Click(object sender, RoutedEventArgs e)
    {
        if (CreateMemberComboBox.SelectedValue is not int memberId || memberId <= 0)
        {
            MessageBox.Show("Vui lòng chọn Member.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!CreateSessionDatePicker.SelectedDate.HasValue)
        {
            MessageBox.Show("Vui lòng chọn ngày tập đăng ký.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CreateMemberPackageComboBox.SelectedValue is not int memberPackageId || memberPackageId <= 0)
        {
            MessageBox.Show("Vui lòng chọn gói member đăng ký.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CreatePtComboBox.SelectedValue is not int assignedPtId || assignedPtId <= 0)
        {
            MessageBox.Show("Vui lòng chọn tên PT.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectedDate = CreateSessionDatePicker.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var selectedSchedule = _allCreateScheduleOptions
            .FirstOrDefault(x => x.PtId == assignedPtId && x.SessionDate == selectedDate);
        if (selectedSchedule is null)
        {
            MessageBox.Show("Không tìm thấy phiên PT theo ngày tập và PT đã chọn.", "Không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var attendanceSessionId = selectedSchedule.AttendanceSessionId;

        var payload = new
        {
            memberId,
            attendanceSessionId,
            memberPackageId,
            assignedPTId = assignedPtId
        };

        try
        {
            var response = await HttpClient.PostAsJsonAsync("api/member-training-schedules", payload);
            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể thêm mới lịch tập member.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        CreatePopupOverlay.Visibility = Visibility.Collapsed;
        await LoadRowsAsync();
    }

    private async void ViewMoreButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBlock { Tag: MemberScheduleRow row })
        {
            return;
        }

        try
        {
            var detail = await HttpClient.GetFromJsonAsync<ScheduleMemberApiResponse>($"api/member-training-schedules/{row.ScheduleMemberId}");
            if (detail is null)
            {
                MessageBox.Show("Không thể tải chi tiết lịch tập member.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _currentDetail = MemberScheduleRow.FromApi(detail);
            FillDetailPopup(_currentDetail);
            DetailPopupOverlay.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải chi tiết lịch tập member.\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnUnenrollClick(object sender, RoutedEventArgs e)
    {
        if (_currentDetail is null)
        {
            MessageBox.Show("Chưa chọn bản ghi cần hủy.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var response = await HttpClient.DeleteAsync($"api/member-training-schedules/{_currentDetail.ScheduleMemberId}");
            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        DetailPopupOverlay.Visibility = Visibility.Collapsed;
        _currentDetail = null;
        await LoadRowsAsync();
    }

    private async void OnCheckInClick(object sender, RoutedEventArgs e)
    {
        await CallAttendanceActionAsync("check-in", new { accountId = _currentAccountId });
    }

    private async void OnCheckOutClick(object sender, RoutedEventArgs e)
    {
        await CallAttendanceActionAsync("check-out", new { accountId = _currentAccountId });
    }

    private async Task CallAttendanceActionAsync(string action, object payload)
    {
        if (_currentDetail is null)
        {
            MessageBox.Show("Chưa chọn bản ghi thao tác.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var response = await HttpClient.PutAsJsonAsync($"api/member-training-schedules/{_currentDetail.ScheduleMemberId}/{action}", payload);
        if (!response.IsSuccessStatusCode)
        {
            MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        await LoadRowsAsync();
        var detail = await HttpClient.GetFromJsonAsync<ScheduleMemberApiResponse>($"api/member-training-schedules/{_currentDetail.ScheduleMemberId}");
        if (detail is null)
        {
            DetailPopupOverlay.Visibility = Visibility.Collapsed;
            _currentDetail = null;
            return;
        }

        _currentDetail = MemberScheduleRow.FromApi(detail);
        FillDetailPopup(_currentDetail);
    }

    private void FillDetailPopup(MemberScheduleRow row)
    {
        DetailScheduleMemberIdTextBox.Text = row.ScheduleMemberId.ToString(CultureInfo.InvariantCulture);
        DetailMemberIdTextBox.Text = row.MemberId.ToString(CultureInfo.InvariantCulture);
        DetailMemberNameTextBox.Text = row.MemberName;
        DetailMemberPackageIdTextBox.Text = row.MemberPackageId.ToString(CultureInfo.InvariantCulture);
        DetailPackageNameTextBox.Text = row.PackageName;
        DetailSessionPtIdTextBox.Text = row.SessionPtId.ToString(CultureInfo.InvariantCulture);
        DetailSessionPtNameTextBox.Text = row.SessionPtName;
        DetailSessionDateTextBox.Text = row.SessionDate;
        DetailStatusTextBox.Text = row.Status;
        DetailStatusTextBox.Foreground = GetStatusBrush(row.Status);
        DetailCheckInAtTextBox.Text = row.CheckInAtDisplay ?? "-";
        DetailCheckOutAtTextBox.Text = row.CheckOutAtDisplay ?? "-";
        DetailReceptionistCheckInTextBox.Text = row.ReceptionistCheckInNameDisplay;
        DetailReceptionistCheckOutTextBox.Text = row.ReceptionistCheckOutNameDisplay;

        DetailCheckInButton.IsEnabled = row.CanCheckIn;
        DetailCheckOutButton.IsEnabled = row.CanCheckOut;
    }

    private void CloseDetailButton_Click(object sender, RoutedEventArgs e)
    {
        _currentDetail = null;
        DetailPopupOverlay.Visibility = Visibility.Collapsed;
    }

    private void MemberSchedulesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dataGrid)
        {
            dataGrid.SelectedItem = null;
        }
    }

    private sealed class MemberScheduleRow
    {
        public int ScheduleMemberId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public int MemberPackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public int AttendanceSessionId { get; set; }
        public int SessionPtId { get; set; }
        public string SessionPtName { get; set; } = string.Empty;
        public int AssignedPTId { get; set; }
        public string SessionDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? CheckInAtDisplay { get; set; }
        public string? CheckOutAtDisplay { get; set; }
        public string ReceptionistCheckInNameDisplay { get; set; } = "-";
        public string ReceptionistCheckOutNameDisplay { get; set; } = "-";
        public string EnrolledAtDisplay { get; set; } = string.Empty;
        public bool CanCheckIn { get; set; }
        public bool CanCheckOut { get; set; }

        public static MemberScheduleRow FromApi(ScheduleMemberApiResponse response)
        {
            return new MemberScheduleRow
            {
                ScheduleMemberId = response.ScheduleMemberId,
                MemberId = response.MemberId,
                MemberName = response.MemberName,
                MemberPackageId = response.MemberPackageId,
                PackageName = response.PackageName,
                AttendanceSessionId = response.AttendanceSessionId,
                SessionPtId = response.SessionPtId,
                SessionPtName = response.SessionPtName,
                AssignedPTId = response.AssignedPTId,
                SessionDate = response.SessionDate,
                Status = response.Status,
                CheckInAtDisplay = FormatDateTime(response.CheckInAt),
                CheckOutAtDisplay = FormatDateTime(response.CheckOutAt),
                ReceptionistCheckInNameDisplay = BuildReceptionistDisplay(response.ReceptionistCheckInBy, response.ReceptionistCheckInName),
                ReceptionistCheckOutNameDisplay = BuildReceptionistDisplay(response.ReceptionistCheckOutBy, response.ReceptionistCheckOutName),
                EnrolledAtDisplay = FormatDateTime(response.EnrolledAt) ?? "-",
                CanCheckIn = response.Status is "Đã đặt lịch",
                CanCheckOut = response.Status is "Đã check-in"
            };
        }

        private static string BuildReceptionistDisplay(int? receptionistId, string? receptionistName)
        {
            if (receptionistId is null)
            {
                return "-";
            }

            return string.IsNullOrWhiteSpace(receptionistName)
                ? $"#{receptionistId.Value}"
                : receptionistName;
        }

        private static string? FormatDateTime(DateTime? value)
        {
            if (!value.HasValue)
            {
                return null;
            }

            var localTime = value.Value.Kind == DateTimeKind.Utc ? value.Value.ToLocalTime() : value.Value;
            return localTime.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        }
    }

    private sealed class ScheduleMemberApiResponse
    {
        public int ScheduleMemberId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string? MemberPhone { get; set; }
        public int AttendanceSessionId { get; set; }
        public int SessionPtId { get; set; }
        public string SessionPtName { get; set; } = string.Empty;
        public int MemberPackageId { get; set; }
        public int AssignedPTId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public string PtName { get; set; } = string.Empty;
        public string SessionDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
        public int? ReceptionistCheckInBy { get; set; }
        public string? ReceptionistCheckInName { get; set; }
        public int? ReceptionistCheckOutBy { get; set; }
        public string? ReceptionistCheckOutName { get; set; }
        public DateTime EnrolledAt { get; set; }
    }

    private sealed class MemberApiItem
    {
        public int MemberId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }

    private sealed class ScheduleApiItem
    {
        public int AttendanceSessionId { get; set; }
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string SessionDate { get; set; } = string.Empty;
    }

    private sealed class MemberPackageApiItem
    {
        public int MemberPackageId { get; set; }
        public string PackageName { get; set; } = string.Empty;
        public int RemainingSessions { get; set; }
    }

    private sealed record MemberOption(int MemberId, string Display);

    private sealed record ScheduleOption(int AttendanceSessionId, string Display, int PtId, string PtName, string SessionDate);

    private sealed record MemberPackageOption(int MemberPackageId, string PackageName, string Display);

    private sealed record PtOption(int PtId, string Display);

    private static Brush GetStatusBrush(string status)
    {
        return status switch
        {
            "Đã check-in" => Brushes.LimeGreen,
            "Đã check-out" => Brushes.Red,
            _ => Brushes.Goldenrod
        };
    }
}

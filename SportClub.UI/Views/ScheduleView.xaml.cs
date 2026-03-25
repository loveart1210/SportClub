using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SportClub.UI.Models;

namespace SportClub.UI.Views;

public partial class ScheduleView : UserControl
{
    private static readonly HttpClient HttpClient = new()
    {
        BaseAddress = new Uri("http://localhost:5099/")
    };

    private readonly ObservableCollection<PtDailyAttendanceRow> _rows = new();
    private readonly UserRole _currentRole;
    private readonly int _currentAccountId;
    private AttendanceSessionDetailApiResponse? _currentDetail;

    public ScheduleView(UserRole currentRole, int currentAccountId)
    {
        _currentRole = currentRole;
        _currentAccountId = currentAccountId;
        InitializeComponent();
        SchedulesGrid.ItemsSource = _rows;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        SessionDatePicker.SelectedDate = DateTime.Today;
        await LoadByDateAsync();
    }

    private async Task LoadByDateAsync()
    {
        var date = SessionDatePicker.SelectedDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            ?? DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var rows = await HttpClient.GetFromJsonAsync<List<PtDailyAttendanceApiResponse>>($"api/schedules/by-date?sessionDate={Uri.EscapeDataString(date)}");
        _rows.Clear();
        foreach (var row in rows ?? [])
        {
            _rows.Add(new PtDailyAttendanceRow
            {
                PtId = row.PtId,
                PtName = row.PtName,
                PtPhoneNumber = row.PtPhoneNumber,
                AttendanceSessionId = row.AttendanceSessionId,
                SessionDate = row.SessionDate,
                Status = row.Status,
                CanCheckIn = row.CanCheckIn,
                CanCheckOut = row.CanCheckOut
            });
        }
    }

    private async void ViewMoreButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not TextBlock { Tag: PtDailyAttendanceRow row })
        {
            return;
        }

        var ensureRequest = new
        {
            PtId = row.PtId,
            SessionDate = row.SessionDate,
            AccountId = _currentAccountId
        };
        var ensureResponse = await HttpClient.PostAsJsonAsync("api/schedules/ensure-session", ensureRequest);
        if (!ensureResponse.IsSuccessStatusCode)
        {
            MessageBox.Show(await ensureResponse.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var ensured = await ensureResponse.Content.ReadFromJsonAsync<EnsureSessionResponse>();
        if (ensured is null)
        {
            return;
        }

        await LoadDetailAsync(ensured.AttendanceSessionId);
        DetailPopupOverlay.Visibility = Visibility.Visible;
    }

    private async Task LoadDetailAsync(int attendanceSessionId)
    {
        var detail = await HttpClient.GetFromJsonAsync<AttendanceSessionDetailApiResponse>($"api/schedules/{attendanceSessionId}/detail");
        if (detail is null)
        {
            return;
        }

        _currentDetail = detail;
        FillDetailPopup(detail);
    }

    private void FillDetailPopup(AttendanceSessionDetailApiResponse detail)
    {
        DetailAttendanceSessionIdTextBox.Text = detail.AttendanceSessionId.ToString(CultureInfo.InvariantCulture);
        DetailPtIdTextBox.Text = detail.PtId.ToString(CultureInfo.InvariantCulture);
        DetailPtNameTextBox.Text = detail.PtName;
        DetailPtPhoneTextBox.Text = detail.PtPhoneNumber ?? string.Empty;
        DetailSessionDateTextBox.Text = detail.SessionDate;
        DetailStatusTextBox.Text = detail.Status;
        DetailStatusTextBox.Foreground = GetStatusBrush(detail.Status);
        DetailCheckInAtTextBox.Text = FormatDateTimeForDisplay(detail.CheckInAt);
        DetailCheckOutAtTextBox.Text = FormatDateTimeForDisplay(detail.CheckOutAt);
        DetailCreatedAtTextBox.Text = FormatDateTimeForDisplay(detail.CreatedAt);
        DetailUpdatedAtTextBox.Text = FormatDateTimeForDisplay(detail.UpdatedAt);
        DetailCheckInButton.IsEnabled = detail.CanCheckIn;
        DetailCheckOutButton.IsEnabled = detail.CanCheckOut;
    }

    private async void DetailCheckInButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDetail is null || !_currentDetail.CanCheckIn)
        {
            return;
        }

        var request = new PtAttendanceActionRequest
        {
            PtId = _currentDetail.PtId,
            SessionDate = _currentDetail.SessionDate,
            AccountId = _currentAccountId
        };
        var response = await HttpClient.PutAsJsonAsync("api/schedules/pt-attendance/check-in", request);
        if (!response.IsSuccessStatusCode)
        {
            MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var detail = await response.Content.ReadFromJsonAsync<AttendanceSessionDetailApiResponse>();
        if (detail is not null)
        {
            _currentDetail = detail;
            FillDetailPopup(detail);
        }
        await LoadByDateAsync();
    }

    private async void DetailCheckOutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDetail is null || !_currentDetail.CanCheckOut)
        {
            return;
        }

        var request = new PtAttendanceActionRequest
        {
            PtId = _currentDetail.PtId,
            SessionDate = _currentDetail.SessionDate,
            AccountId = _currentAccountId
        };
        var response = await HttpClient.PutAsJsonAsync("api/schedules/pt-attendance/check-out", request);
        if (!response.IsSuccessStatusCode)
        {
            MessageBox.Show(await response.Content.ReadAsStringAsync(), "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var detail = await response.Content.ReadFromJsonAsync<AttendanceSessionDetailApiResponse>();
        if (detail is not null)
        {
            _currentDetail = detail;
            FillDetailPopup(detail);
        }
        await LoadByDateAsync();
    }

    private void CloseDetailButton_Click(object sender, RoutedEventArgs e)
    {
        DetailPopupOverlay.Visibility = Visibility.Collapsed;
        _currentDetail = null;
    }

    private void SchedulesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is DataGrid dg)
        {
            dg.SelectedItem = null;
        }
    }

    private async void SessionDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        await LoadByDateAsync();
    }

    private sealed class PtDailyAttendanceApiResponse
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string? PtPhoneNumber { get; set; }
        public int? AttendanceSessionId { get; set; }
        public string SessionDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool CanCheckIn { get; set; }
        public bool CanCheckOut { get; set; }
    }

    private sealed class PtDailyAttendanceRow
    {
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string? PtPhoneNumber { get; set; }
        public int? AttendanceSessionId { get; set; }
        public string SessionDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool CanCheckIn { get; set; }
        public bool CanCheckOut { get; set; }
    }

    private sealed class PtAttendanceActionRequest
    {
        public int PtId { get; set; }
        public string SessionDate { get; set; } = string.Empty;
        public int? AccountId { get; set; }
    }

    private sealed class EnsureSessionResponse
    {
        public int AttendanceSessionId { get; set; }
    }

    private sealed class AttendanceSessionDetailApiResponse
    {
        public int AttendanceSessionId { get; set; }
        public int PtId { get; set; }
        public string PtName { get; set; } = string.Empty;
        public string? PtPhoneNumber { get; set; }
        public string SessionDate { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
        public bool CanCheckIn { get; set; }
        public bool CanCheckOut { get; set; }
    }

    private static string FormatDateTimeForDisplay(DateTime? value)
    {
        if (!value.HasValue)
        {
            return string.Empty;
        }

        var local = value.Value.Kind == DateTimeKind.Utc ? value.Value.ToLocalTime() : value.Value;
        return local.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
    }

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

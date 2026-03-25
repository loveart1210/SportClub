using System.Linq;
using System.Windows;
using System.Windows.Controls;
using SportClub.UI.Models;

namespace SportClub.UI;

public partial class MainWindow : Window
{
    private readonly UserRole _currentRole;
    private readonly int _currentAccountId;

    public MainWindow(UserRole currentRole, string currentUserFullName, int currentAccountId)
    {
        _currentRole = currentRole;
        _currentAccountId = currentAccountId;

        InitializeComponent();
        CurrentUserDisplayTextBlock.Text = $"Xin chào, {currentUserFullName}";
        ConfigureNavigationForRole();
        NavigationList.SelectionChanged += OnNavigationSelectionChanged;
        NavigateToModule("Member");
    }

    private void OnLogoutClick(object sender, RoutedEventArgs e)
    {
        var loginWindow = new LoginWindow();
        Application.Current.MainWindow = loginWindow;
        loginWindow.Show();
        Close();
    }

    private void OnNavigationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavigationList.SelectedItem is not ListBoxItem item)
        {
            return;
        }

        var label = item.Content?.ToString() ?? string.Empty;
        NavigateToModule(label);
    }

    private void NavigateToModule(string label)
    {
        switch (label)
        {
            case "Member":
                PageTitleTextBlock.Text = "Quản lý Member";
                PageSubtitleTextBlock.Text = "Thêm, tìm kiếm, chỉnh sửa và quản lý trạng thái thành viên.";
                MainContentHost.Content = new Views.MemberView(_currentRole);
                break;
            case "PT":
                PageTitleTextBlock.Text = "Quản lý PT";
                PageSubtitleTextBlock.Text = "Quản lý thông tin huấn luyện viên và lịch dạy.";
                MainContentHost.Content = new Views.PtView(_currentRole);
                break;
            case "Gói tập":
                PageTitleTextBlock.Text = "Quản lý gói tập";
                PageSubtitleTextBlock.Text = "Sub-module Gói tập hệ thống: tạo và chỉnh sửa danh mục gói.";
                MainContentHost.Content = new Views.PackageView(_currentRole);
                break;
            case "Gói tập thành viên":
                PageTitleTextBlock.Text = "Quản lý gói tập thành viên";
                PageSubtitleTextBlock.Text = "Sub-module Gói tập thành viên: theo dõi gói đã cấp sau thanh toán.";
                MainContentHost.Content = new Views.MemberPackageView();
                break;
            case "Chấm công":
                PageTitleTextBlock.Text = "Quản lý phiên chấm công";
                PageSubtitleTextBlock.Text = "Tạo phiên chấm công, phân công PT và ghi danh Member.";
                MainContentHost.Content = new Views.ScheduleView(_currentRole, _currentAccountId);
                break;
            case "Lịch tập Member":
                PageTitleTextBlock.Text = "Lịch tập Member";
                PageSubtitleTextBlock.Text = "Tra cứu lịch tập, ghi danh và cập nhật trạng thái tham gia của Member.";
                MainContentHost.Content = new Views.MemberScheduleView(_currentRole, _currentAccountId);
                break;
            case "Thanh toán":
                PageTitleTextBlock.Text = "Thanh toán";
                PageSubtitleTextBlock.Text = "Quản lý vòng đời thanh toán và tự động cấp gói cho member.";
                MainContentHost.Content = new Views.PaymentHistoryView(_currentRole, _currentAccountId);
                break;
            case "Tài khoản":
                PageTitleTextBlock.Text = "Quản lý tài khoản";
                PageSubtitleTextBlock.Text = "Tạo/cập nhật tài khoản đăng nhập hệ thống (chỉ Admin).";
                MainContentHost.Content = new Views.Admin.AccountView(_currentRole);
                break;
            case "Báo cáo":
                PageTitleTextBlock.Text = "Báo cáo & Xuất dữ liệu";
                PageSubtitleTextBlock.Text = "Lịch sử thanh toán và tổng hợp lương PT theo tháng.";
                MainContentHost.Content = new Views.ReportView(_currentRole, _currentAccountId);
                break;
            case "Lương PT":
                PageTitleTextBlock.Text = "Lương PT";
                PageSubtitleTextBlock.Text = "Cấu hình lương cứng, hoa hồng gói và tính lương PT theo tháng.";
                MainContentHost.Content = new Views.PayrollView();
                break;
            default:
                NavigateToModule("Member");
                break;
        }
    }

    private void ConfigureNavigationForRole()
    {
        if (_currentRole == UserRole.Admin)
        {
            return;
        }

        var adminOnlyLabels = new[] { "Lương PT", "Báo cáo", "Tài khoản" };

        var itemsToRemove = NavigationList.Items
            .OfType<ListBoxItem>()
            .Where(i => adminOnlyLabels.Contains(i.Content?.ToString() ?? string.Empty))
            .ToList();

        foreach (var item in itemsToRemove)
        {
            NavigationList.Items.Remove(item);
        }
    }
}

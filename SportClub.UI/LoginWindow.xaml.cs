using System;
using System.Linq;
using System.Windows;
using SportClub.UI.Data;
using SportClub.UI.Helpers;
using SportClub.UI.Models;

namespace SportClub.UI;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void OnLoginClick(object sender, RoutedEventArgs e)
    {
        ErrorTextBlock.Text = string.Empty;

        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password.Trim();
        var selectedRoleItem = RoleComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem;
        var roleText = selectedRoleItem?.Content?.ToString() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(roleText))
        {
            ErrorTextBlock.Text = "Vui lòng nhập đầy đủ thông tin đăng nhập và chọn vai trò.";
            return;
        }

        if (!Enum.TryParse<UserRole>(roleText, ignoreCase: false, out var expectedRole))
        {
            ErrorTextBlock.Text = "Vai trò đăng nhập không hợp lệ.";
            return;
        }

        using var context = new AppDbContext();

        var passwordHash = PasswordHasher.HashPassword(password);

        var account = context.Accounts
            .FirstOrDefault(a =>
                a.Username == username &&
                a.PasswordHash == passwordHash &&
                a.Role == expectedRole &&
                a.IsActive);

        if (account is null)
        {
            ErrorTextBlock.Text = "Thông tin đăng nhập hoặc vai trò không chính xác.";
            return;
        }

        var mainWindow = new MainWindow(account.Role, account.FullName, account.AccountId);

        mainWindow.Title = account.Role == UserRole.Admin
            ? "SportClub Management - Admin"
            : "SportClub Management - Receptionist";

        Application.Current.MainWindow = mainWindow;
        mainWindow.Show();

        Close();
    }
}


using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class UserManagementViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    [ObservableProperty]
    private ObservableCollection<User> _users = new();

    [ObservableProperty]
    private User? _selectedUser;

    [ObservableProperty]
    private string _newUsername = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private string _newFullName = string.Empty;

    [ObservableProperty]
    private string _newEmail = string.Empty;

    [ObservableProperty]
    private int _newRoleId;

    public UserManagementViewModel(AuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    public void LoadUsers()
    {
        try
        {
            Users = new ObservableCollection<User>(_authService.GetAllUsers());
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Users.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private async Task CreateUser()
    {
        await RunBusyAsync(() =>
        {
            if (_authService.CreateUser(NewUsername, NewPassword, NewFullName, NewEmail, NewRoleId))
            {
                SetStatus("User created successfully.");
                LoadUsers();
                NewUsername = string.Empty;
                NewPassword = string.Empty;
                NewFullName = string.Empty;
                NewEmail = string.Empty;
            }
            else
            {
                SetError("Username already exists.");
            }
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void ToggleStatus(User user)
    {
        _authService.ToggleUserStatus(user.Id);
        LoadUsers();
    }

    [RelayCommand]
    private void ToggleLock(User user)
    {
        _authService.ToggleUserLock(user.Id);
        LoadUsers();
    }

    [RelayCommand]
    private void ResetPassword(User user)
    {
        _authService.ResetPassword(user.Id, "Temp@123");
        SetStatus($"Password reset for {user.Username}.");
    }
}
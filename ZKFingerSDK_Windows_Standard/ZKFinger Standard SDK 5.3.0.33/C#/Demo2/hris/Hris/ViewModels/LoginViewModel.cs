using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;

namespace Hris.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _rememberMe;

    [ObservableProperty]
    private bool _showPassword;

    public bool LoginSuccess { get; private set; }

    public LoginViewModel(AuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    private async Task Login()
    {
        await RunBusyAsync(() =>
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                SetError("Please enter username and password.");
                return Task.CompletedTask;
            }

            var (success, message, user) = _authService.Login(Username, Password);
            if (success)
            {
                LoginSuccess = true;
                SetStatus(message);
            }
            else
            {
                SetError(message);
            }
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void TogglePassword()
    {
        ShowPassword = !ShowPassword;
    }

    public void Logout()
    {
        _authService.Logout();
        LoginSuccess = false;
        Username = string.Empty;
        Password = string.Empty;
    }
}
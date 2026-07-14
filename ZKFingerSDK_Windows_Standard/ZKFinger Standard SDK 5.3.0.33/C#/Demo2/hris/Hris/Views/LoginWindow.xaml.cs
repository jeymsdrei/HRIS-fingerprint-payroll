using System.Windows;
using System.Windows.Controls;
using Hris.Services;
using Hris.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Hris.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    private readonly AuthService _authService;

    public LoginWindow()
    {
        InitializeComponent();
        _viewModel = App.ServiceProvider.GetRequiredService<LoginViewModel>();
        _authService = App.ServiceProvider.GetRequiredService<AuthService>();
        DataContext = _viewModel;
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.Password = ((PasswordBox)sender).Password;
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        await _viewModel.LoginCommand.ExecuteAsync(null);

        if (_viewModel.LoginSuccess)
        {
            var mainVm = App.ServiceProvider.GetRequiredService<MainViewModel>();
            mainVm.SetCurrentUser(_authService.CurrentUser!);
            mainVm.RefreshDashboard();
            mainVm.NavigateCommand.Execute("Dashboard");
            var mainWindow = App.ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
            Close();
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}
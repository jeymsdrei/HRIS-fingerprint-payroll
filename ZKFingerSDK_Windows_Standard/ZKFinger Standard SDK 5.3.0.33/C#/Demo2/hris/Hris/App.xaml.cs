using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Hris.Data;
using Hris.Services;
using Hris.ViewModels;
using Hris.Views;


namespace Hris;

public partial class App : Application
{
    public static ServiceProvider ServiceProvider { get; private set; } = null!;

    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Dispatcher: {e.Exception}\n");
            MessageBox.Show($"An error occurred:\n{e.Exception.Message}\n\nDetails saved to hris_error.log", "HRIS Error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            File.AppendAllText("hris_error.log", $"[{DateTime.Now}] AppDomain: {e.ExceptionObject}\n");
        };

        var services = new ServiceCollection();

        services.AddSingleton<HrisDbContext>();
        services.AddSingleton<AuthService>();
        services.AddSingleton<NotificationService>();
        services.AddSingleton<EmployeeService>();
        services.AddSingleton<AttendanceService>();
        services.AddSingleton<PayrollService>();
        services.AddSingleton<LeaveService>();
        services.AddSingleton<ReportService>();
        services.AddSingleton<AuditLogService>();
        services.AddSingleton<FingerprintBridgeService>();

        services.AddTransient<LoginViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<EmployeeViewModel>();
        services.AddTransient<AttendanceViewModel>();
        services.AddTransient<PayrollViewModel>();
        services.AddTransient<LeaveViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<UserManagementViewModel>();
        services.AddTransient<AuditLogViewModel>();
        services.AddTransient<SettingsViewModel>();

        services.AddTransient<LoginWindow>();
        services.AddTransient<MainWindow>();

        ServiceProvider = services.BuildServiceProvider();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var context = ServiceProvider.GetRequiredService<HrisDbContext>();
            DatabaseInitializer.Initialize(context);

            var bridge = ServiceProvider.GetRequiredService<FingerprintBridgeService>();
            bridge.Start();
        }
        catch (Exception ex)
        {
            File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Startup: {ex}\n");
            MessageBox.Show($"Database initialization failed:\n{ex.Message}", "HRIS Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}
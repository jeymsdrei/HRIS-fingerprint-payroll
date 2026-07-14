using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;

using Microsoft.Extensions.DependencyInjection;

namespace Hris.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private readonly AttendanceService _attendanceService;
    private readonly EmployeeService _employeeService;
    private readonly LeaveService _leaveService;

    [ObservableProperty]
    private User? _currentUser;

    [ObservableProperty]
    private string _currentPage = "Dashboard";

    [ObservableProperty]
    private string _userDisplayName = string.Empty;

    [ObservableProperty]
    private string _userRole = string.Empty;

    [ObservableProperty]
    private int _notificationCount;

    [ObservableProperty]
    private int _presentToday;

    [ObservableProperty]
    private int _absentToday;

    [ObservableProperty]
    private int _lateToday;

    [ObservableProperty]
    private int _totalEmployees;

    [ObservableProperty]
    private int _pendingLeaves;

    [ObservableProperty]
    private object? _currentViewModel;

    public DashboardViewModel Dashboard { get; }
    public EmployeeViewModel Employee { get; }
    public AttendanceViewModel Attendance { get; }
    public PayrollViewModel Payroll { get; }
    public LeaveViewModel Leave { get; }
    public ReportsViewModel Reports { get; }
    public UserManagementViewModel UserManagement { get; }
    public AuditLogViewModel AuditLog { get; }
    public SettingsViewModel Settings { get; }
    public MainViewModel(
        AuthService authService,
        AttendanceService attendanceService,
        EmployeeService employeeService,
        LeaveService leaveService,
        DashboardViewModel dashboard,
        EmployeeViewModel employee,
        AttendanceViewModel attendance,
        PayrollViewModel payroll,
        LeaveViewModel leave,
        ReportsViewModel reports,
        UserManagementViewModel userManagement,
        AuditLogViewModel auditLog,
        SettingsViewModel settings)
    {
        _authService = authService;
        _attendanceService = attendanceService;
        _employeeService = employeeService;
        _leaveService = leaveService;

        Dashboard = dashboard;
        Employee = employee;
        Attendance = attendance;
        Payroll = payroll;
        Leave = leave;
        Reports = reports;
        UserManagement = userManagement;
        AuditLog = auditLog;
        Settings = settings;

        CurrentViewModel = Dashboard;
    }

    public void SetCurrentUser(User user)
    {
        CurrentUser = user;
        UserDisplayName = user.FullName;
        UserRole = user.Role.Name;
        RefreshDashboard();
    }

    public void RefreshDashboard()
    {
        try
        {
            PresentToday = _attendanceService.GetPresentToday();
            AbsentToday = _attendanceService.GetAbsentToday();
            LateToday = _attendanceService.GetLateToday();
            TotalEmployees = _employeeService.GetTotalEmployees();
            PendingLeaves = _leaveService.GetPendingLeaveCount();
            NotificationCount = 0;
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] RefreshDashboard: {ex}\n");
        }
    }

    [RelayCommand]
    private void Navigate(string page)
    {
        try
        {
            CurrentPage = page;

            switch (page)
            {
                case "Dashboard": CurrentViewModel = Dashboard; Dashboard.LoadData(); break;
                case "Employees": CurrentViewModel = Employee; Employee.LoadEmployees(); break;
                case "Attendance": CurrentViewModel = Attendance; Attendance.LoadData(); break;
                case "Payroll": CurrentViewModel = Payroll; Payroll.LoadPayrolls(); break;
                case "Leaves": CurrentViewModel = Leave; Leave.LoadLeaves(); break;
                case "Reports": CurrentViewModel = Reports; break;
                case "Users": CurrentViewModel = UserManagement; UserManagement.LoadUsers(); break;
                case "AuditLogs": CurrentViewModel = AuditLog; AuditLog.LoadLogs(); break;

                case "Settings": CurrentViewModel = Settings; Settings.LoadSettings(); break;
            }
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Navigate({page}): {ex}\n");
            SetError($"Failed to load {page}: {ex.Message}");
        }
    }

    [RelayCommand]
    private void Logout()
    {
        _authService.Logout();
        CurrentUser = null;
        foreach (System.Windows.Window window in System.Windows.Application.Current.Windows)
        {
            if (window is Views.MainWindow)
            {
                window.Hide();
                var login = App.ServiceProvider.GetRequiredService<Views.LoginWindow>();
                login.Show();
                window.Close();
                break;
            }
        }
    }
}
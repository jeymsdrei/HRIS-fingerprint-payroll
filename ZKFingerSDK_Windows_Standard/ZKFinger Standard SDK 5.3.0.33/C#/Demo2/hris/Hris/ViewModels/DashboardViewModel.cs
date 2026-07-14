using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;

namespace Hris.ViewModels;

public partial class DashboardViewModel : BaseViewModel
{
    private readonly AttendanceService _attendanceService;
    private readonly EmployeeService _employeeService;
    private readonly LeaveService _leaveService;

    [ObservableProperty]
    private int _presentToday;

    [ObservableProperty]
    private int _absentToday;

    [ObservableProperty]
    private int _lateToday;

    [ObservableProperty]
    private int _overtimeToday;

    [ObservableProperty]
    private int _totalEmployees;

    [ObservableProperty]
    private int _activeEmployees;

    [ObservableProperty]
    private int _pendingLeaves;

    [ObservableProperty]
    private int _newHiresThisMonth;

    [ObservableProperty]
    private List<Attendance> _recentAttendance = new();

    [ObservableProperty]
    private List<FingerprintLog> _recentFingerprintLogs = new();

    [ObservableProperty]
    private List<AttendanceTrend> _attendanceTrend = new();

    public DashboardViewModel(AttendanceService attendanceService, EmployeeService employeeService, LeaveService leaveService)
    {
        _attendanceService = attendanceService;
        _employeeService = employeeService;
        _leaveService = leaveService;
    }

    [RelayCommand]
    public void LoadData()
    {
        try
        {
            PresentToday = _attendanceService.GetPresentToday();
            AbsentToday = _attendanceService.GetAbsentToday();
            LateToday = _attendanceService.GetLateToday();
            OvertimeToday = _attendanceService.GetOvertimeToday();
            TotalEmployees = _employeeService.GetTotalEmployees();
            ActiveEmployees = _employeeService.GetActiveEmployees();
            PendingLeaves = _leaveService.GetPendingLeaveCount();
            NewHiresThisMonth = _employeeService.GetNewHiresThisMonth();
            RecentAttendance = _attendanceService.GetRecentAttendance(10);
            RecentFingerprintLogs = _attendanceService.GetRecentFingerprintLogs(10);
            AttendanceTrend = _attendanceService.GetAttendanceTrend(30);
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Dashboard.LoadData: {ex}\n");
        }
    }
}
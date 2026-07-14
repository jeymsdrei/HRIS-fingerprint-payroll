using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class AttendanceViewModel : BaseViewModel
{
    private readonly AttendanceService _attendanceService;
    private readonly EmployeeService _employeeService;
    private readonly ReportService _reportService;

    [ObservableProperty]
    private ObservableCollection<Attendance> _attendances = new();

    [ObservableProperty]
    private ObservableCollection<Attendance> _employeeAttendance = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private DateTime _filterFrom = DateTime.Today.AddDays(-30);

    [ObservableProperty]
    private DateTime _filterTo = DateTime.Today;

    [ObservableProperty]
    private int _presentToday;

    [ObservableProperty]
    private int _absentToday;

    [ObservableProperty]
    private int _lateToday;

    [ObservableProperty]
    private int _overtimeToday;

    [ObservableProperty]
    private string _selectedEmployeeCode = string.Empty;

    [ObservableProperty]
    private Employee? _selectedEmployee;

    [ObservableProperty]
    private string _actionMessage = string.Empty;

    public AttendanceViewModel(AttendanceService attendanceService, EmployeeService employeeService, ReportService reportService)
    {
        _attendanceService = attendanceService;
        _employeeService = employeeService;
        _reportService = reportService;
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
            LoadAttendance();
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Attendance.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private void LoadAttendance()
    {
        var all = _attendanceService.GetAllAttendances();
        if (!string.IsNullOrWhiteSpace(SearchText))
            all = all.Where(a =>
                a.Employee.FullName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                a.Employee.EmployeeCode.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();

        Attendances = new ObservableCollection<Attendance>(all);
    }

    [RelayCommand]
    private void LookupEmployee()
    {
        if (string.IsNullOrWhiteSpace(SelectedEmployeeCode)) return;
        SelectedEmployee = _employeeService.GetEmployeeByCode(SelectedEmployeeCode);
        if (SelectedEmployee != null)
        {
            EmployeeAttendance = new ObservableCollection<Attendance>(
                _attendanceService.GetEmployeeAttendances(SelectedEmployee.Id));
        }
    }

    [RelayCommand]
    private void RecordTimeIn()
    {
        if (SelectedEmployee == null) return;
        if (_attendanceService.RecordTimeIn(SelectedEmployee.Id, "HRIS Terminal", "Manual"))
        {
            ActionMessage = $"Time In recorded for {SelectedEmployee.FullName}";
            LookupEmployee();
            LoadData();
        }
        else
        {
            ActionMessage = "Time In already recorded for today.";
        }
    }

    [RelayCommand]
    private void RecordTimeOut()
    {
        if (SelectedEmployee == null) return;
        if (_attendanceService.RecordTimeOut(SelectedEmployee.Id, "HRIS Terminal", "Manual"))
        {
            ActionMessage = $"Time Out recorded for {SelectedEmployee.FullName}";
            LookupEmployee();
            LoadData();
        }
        else
        {
            ActionMessage = "No Time In record or Time Out already recorded.";
        }
    }

    [RelayCommand]
    private void ExportReport()
    {
        try
        {
            var data = _reportService.GenerateAttendanceReport(FilterFrom, FilterTo);
            var path = _reportService.ExportToCsv(data, "AttendanceReport");
            ActionMessage = $"Report exported to {path}";
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Attendance.Export: {ex}\n");
            ActionMessage = $"Export failed: {ex.Message}";
        }
    }
}
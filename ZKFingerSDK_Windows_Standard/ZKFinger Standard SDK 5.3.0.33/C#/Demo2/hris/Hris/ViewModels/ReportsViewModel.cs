using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class ReportsViewModel : BaseViewModel
{
    private readonly ReportService _reportService;
    private readonly EmployeeService _employeeService;

    [ObservableProperty]
    private DateTime _reportFrom = DateTime.Today.AddDays(-30);

    [ObservableProperty]
    private DateTime _reportTo = DateTime.Today;

    [ObservableProperty]
    private string _reportType = "Attendance";

    [ObservableProperty]
    private string _reportContent = string.Empty;

    [ObservableProperty]
    private string _exportPath = string.Empty;

    public ReportsViewModel(ReportService reportService, EmployeeService employeeService)
    {
        _reportService = reportService;
        _employeeService = employeeService;
    }

    [RelayCommand]
    private void GenerateReport()
    {
        try
        {
            ReportContent = ReportType switch
            {
                "Attendance" => _reportService.GenerateAttendanceReport(ReportFrom, ReportTo),
                "Payroll" => _reportService.GeneratePayrollReport(ReportFrom, ReportTo),
                "Leave" => _reportService.GenerateLeaveReport(ReportFrom, ReportTo),
                "Employee" => _reportService.GenerateEmployeeReport(),
                _ => "Select a report type"
            };
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Reports.Generate: {ex}\n");
        }
    }

    [RelayCommand]
    private void ExportReport()
    {
        if (string.IsNullOrWhiteSpace(ReportContent)) return;
        try
        {
            var path = _reportService.ExportToCsv(ReportContent, $"{ReportType}Report");
            ExportPath = path;
            SetStatus($"Report exported to {path}");
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Reports.Export: {ex}\n");
        }
    }
}
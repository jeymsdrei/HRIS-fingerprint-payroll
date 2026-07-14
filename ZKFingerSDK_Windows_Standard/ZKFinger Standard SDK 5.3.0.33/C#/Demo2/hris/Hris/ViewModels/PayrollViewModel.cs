using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class PayrollViewModel : BaseViewModel
{
    private readonly PayrollService _payrollService;
    private readonly EmployeeService _employeeService;
    private readonly ReportService _reportService;

    [ObservableProperty]
    private ObservableCollection<Payroll> _payrolls = new();

    [ObservableProperty]
    private Payroll? _selectedPayroll;

    [ObservableProperty]
    private ObservableCollection<Employee> _employees = new();

    [ObservableProperty]
    private int? _selectedEmployeeId;

    [ObservableProperty]
    private DateTime _periodStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

    [ObservableProperty]
    private DateTime _periodEnd = DateTime.Now;

    public PayrollViewModel(PayrollService payrollService, EmployeeService employeeService, ReportService reportService)
    {
        _payrollService = payrollService;
        _employeeService = employeeService;
        _reportService = reportService;
    }

    [RelayCommand]
    public void LoadPayrolls()
    {
        try
        {
            Payrolls = new ObservableCollection<Payroll>(_payrollService.GetAllPayrolls());
            Employees = new ObservableCollection<Employee>(_employeeService.GetAllEmployees());
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Payroll.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private async Task ProcessPayroll()
    {
        await RunBusyAsync(() =>
        {
            if (!SelectedEmployeeId.HasValue)
            {
                SetError("Please select an employee.");
                return Task.CompletedTask;
            }

            var payroll = _payrollService.ProcessPayroll(SelectedEmployeeId.Value, PeriodStart, PeriodEnd, 1);
            if (payroll != null)
            {
                SetStatus("Payroll processed successfully.");
                LoadPayrolls();
            }
            else
            {
                SetError("Failed to process payroll.");
            }
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void GeneratePayslip()
    {
        if (SelectedPayroll == null) return;
        var payslip = _payrollService.GeneratePayslip(SelectedPayroll.Id);
        SetStatus(payslip != null ? "Payslip generated." : "Failed to generate payslip.");
    }

    [RelayCommand]
    private void ExportReport()
    {
        try
        {
            var data = _reportService.GeneratePayrollReport(PeriodStart, PeriodEnd);
            var path = _reportService.ExportToCsv(data, "PayrollReport");
            SetStatus($"Report exported to {path}");
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Payroll.Export: {ex}\n");
        }
    }
}
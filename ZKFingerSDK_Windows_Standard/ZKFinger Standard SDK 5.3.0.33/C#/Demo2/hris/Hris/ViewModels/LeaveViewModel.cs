using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class LeaveViewModel : BaseViewModel
{
    private readonly LeaveService _leaveService;
    private readonly EmployeeService _employeeService;

    [ObservableProperty]
    private ObservableCollection<Leave> _leaves = new();

    [ObservableProperty]
    private ObservableCollection<Leave> _pendingLeaves = new();

    [ObservableProperty]
    private Leave? _selectedLeave;

    [ObservableProperty]
    private ObservableCollection<Employee> _employees = new();

    [ObservableProperty]
    private int? _selectedEmployeeId;

    [ObservableProperty]
    private string _leaveType = "Vacation";

    [ObservableProperty]
    private DateTime _leaveStart = DateTime.Today;

    [ObservableProperty]
    private DateTime _leaveEnd = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private decimal _leaveDays = 1;

    [ObservableProperty]
    private string _leaveReason = string.Empty;

    [ObservableProperty]
    private string _leaveStatus = string.Empty;

    public LeaveViewModel(LeaveService leaveService, EmployeeService employeeService)
    {
        _leaveService = leaveService;
        _employeeService = employeeService;
    }

    [RelayCommand]
    public void LoadLeaves()
    {
        try
        {
            Leaves = new ObservableCollection<Leave>(_leaveService.GetAllLeaves());
            PendingLeaves = new ObservableCollection<Leave>(_leaveService.GetPendingLeaves());
            Employees = new ObservableCollection<Employee>(_employeeService.GetAllEmployees());
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Leave.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private async Task RequestLeave()
    {
        await RunBusyAsync(() =>
        {
            if (!SelectedEmployeeId.HasValue)
            {
                SetError("Please select an employee.");
                return Task.CompletedTask;
            }

            var leave = new Leave
            {
                EmployeeId = SelectedEmployeeId.Value,
                LeaveType = LeaveType,
                StartDate = LeaveStart,
                EndDate = LeaveEnd,
                Days = LeaveDays,
                Reason = LeaveReason
            };

            if (_leaveService.RequestLeave(leave))
            {
                SetStatus("Leave request submitted.");
                LoadLeaves();
            }
            else
            {
                SetError("Insufficient leave balance.");
            }
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void ApproveLeave(Leave leave)
    {
        _leaveService.ApproveLeave(leave.Id, 1);
        SetStatus("Leave approved.");
        LoadLeaves();
    }

    [RelayCommand]
    private void RejectLeave(Leave leave)
    {
        _leaveService.RejectLeave(leave.Id, 1);
        SetStatus("Leave rejected.");
        LoadLeaves();
    }
}
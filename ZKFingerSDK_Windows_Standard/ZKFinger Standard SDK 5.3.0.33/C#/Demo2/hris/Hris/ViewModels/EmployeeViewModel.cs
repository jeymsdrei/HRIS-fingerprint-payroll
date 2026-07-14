using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class EmployeeViewModel : BaseViewModel
{
    private readonly EmployeeService _employeeService;
    private readonly LeaveService _leaveService;

    [ObservableProperty]
    private ObservableCollection<Employee> _employees = new();

    [ObservableProperty]
    private ObservableCollection<Department> _departments = new();

    [ObservableProperty]
    private ObservableCollection<Position> _positions = new();

    [ObservableProperty]
    private Employee? _selectedEmployee;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _newEmployeeCode = string.Empty;

    [ObservableProperty]
    private string _newFirstName = string.Empty;

    [ObservableProperty]
    private string _newMiddleName = string.Empty;

    [ObservableProperty]
    private string _newLastName = string.Empty;

    [ObservableProperty]
    private string _newEmail = string.Empty;

    [ObservableProperty]
    private string _newPhone = string.Empty;

    [ObservableProperty]
    private string _newAddress = string.Empty;

    [ObservableProperty]
    private int? _newDepartmentId;

    [ObservableProperty]
    private int? _newPositionId;

    [ObservableProperty]
    private string _newEmploymentStatus = "Regular";

    [ObservableProperty]
    private DateTime? _newDateHired = DateTime.Today;

    [ObservableProperty]
    private decimal _newBaseSalary;

    [ObservableProperty]
    private string _newGender = string.Empty;

    [ObservableProperty]
    private string _newCivilStatus = "Single";

    public EmployeeViewModel(EmployeeService employeeService, LeaveService leaveService)
    {
        _employeeService = employeeService;
        _leaveService = leaveService;
    }

    [RelayCommand]
    public void LoadEmployees()
    {
        try
        {
            var list = string.IsNullOrWhiteSpace(SearchText)
                ? _employeeService.GetAllEmployees()
                : _employeeService.GetAllEmployees().Where(e =>
                    e.FullName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    e.EmployeeCode.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    (e.Department?.Name?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

            Employees = new ObservableCollection<Employee>(list);
            Departments = new ObservableCollection<Department>(_employeeService.GetAllDepartments());
            Positions = new ObservableCollection<Position>(_employeeService.GetAllPositions());
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Employee.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private void NewEmployee()
    {
        IsEditing = true;
        NewEmployeeCode = $"EMP-{DateTime.Now:yyyyMMdd}-{new Random().Next(100, 999)}";
        NewFirstName = string.Empty;
        NewMiddleName = string.Empty;
        NewLastName = string.Empty;
        NewEmail = string.Empty;
        NewPhone = string.Empty;
        NewAddress = string.Empty;
        NewDepartmentId = null;
        NewPositionId = null;
        NewEmploymentStatus = "Regular";
        NewDateHired = DateTime.Today;
        NewBaseSalary = 0;
        NewGender = string.Empty;
        NewCivilStatus = "Single";
    }

    [RelayCommand]
    private async Task SaveEmployee()
    {
        await RunBusyAsync(() =>
        {
            if (string.IsNullOrWhiteSpace(NewFirstName) || string.IsNullOrWhiteSpace(NewLastName))
            {
                SetError("First name and last name are required.");
                return Task.CompletedTask;
            }

            var employee = new Employee
            {
                EmployeeCode = NewEmployeeCode,
                FirstName = NewFirstName,
                MiddleName = NewMiddleName,
                LastName = NewLastName,
                Email = NewEmail,
                Phone = NewPhone,
                Address = NewAddress,
                DepartmentId = NewDepartmentId,
                PositionId = NewPositionId,
                EmploymentStatus = NewEmploymentStatus,
                DateHired = NewDateHired,
                BaseSalary = NewBaseSalary,
                Gender = NewGender,
                CivilStatus = NewCivilStatus,
                IsActive = true
            };

            if (_employeeService.CreateEmployee(employee))
            {
                SetStatus("Employee created successfully.");
                IsEditing = false;
                LoadEmployees();
            }
            else
            {
                SetError("Employee code already exists.");
            }
            return Task.CompletedTask;
        });
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
    }
}
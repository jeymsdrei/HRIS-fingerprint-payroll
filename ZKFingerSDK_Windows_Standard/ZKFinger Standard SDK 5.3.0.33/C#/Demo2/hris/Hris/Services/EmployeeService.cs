using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class EmployeeService
{
    private readonly HrisDbContext _context;
    private readonly NotificationService _notificationService;

    public EmployeeService(HrisDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public List<Employee> GetAllEmployees()
        => _context.Employees.Include(e => e.Department).Include(e => e.Position).ToList();

    public Employee? GetEmployeeById(int id)
        => _context.Employees.Include(e => e.Department).Include(e => e.Position).FirstOrDefault(e => e.Id == id);

    public Employee? GetEmployeeByCode(string code)
        => _context.Employees.FirstOrDefault(e => e.EmployeeCode == code);

    public int GetTotalEmployees() => _context.Employees.Count(e => e.IsActive);
    public int GetActiveEmployees() => _context.Employees.Count(e => e.IsActive);
    public int GetNewHiresThisMonth() => _context.Employees.Count(e => e.DateHired.HasValue && e.DateHired.Value.Month == DateTime.Now.Month && e.DateHired.Value.Year == DateTime.Now.Year);

    public bool CreateEmployee(Employee employee)
    {
        if (_context.Employees.Any(e => e.EmployeeCode == employee.EmployeeCode))
            return false;

        employee.CreatedAt = DateTime.UtcNow;
        _context.Employees.Add(employee);
        _context.SaveChanges();

        _notificationService.CreateNotification(null, null, "New Employee", $"Employee {employee.FullName} has been registered.", "Employee", "Employees");
        return true;
    }

    public void UpdateEmployee(Employee employee)
    {
        employee.UpdatedAt = DateTime.UtcNow;
        _context.Employees.Update(employee);
        _context.SaveChanges();
    }

    public void DeleteEmployee(int id)
    {
        var emp = _context.Employees.Find(id);
        if (emp != null)
        {
            emp.IsActive = false;
            emp.DateResigned = DateTime.UtcNow;
            _context.SaveChanges();
        }
    }

    public List<Department> GetAllDepartments() => _context.Departments.Where(d => d.IsActive).ToList();
    public List<Position> GetAllPositions() => _context.Positions.Where(p => p.IsActive).ToList();

    public void CreateDepartment(Department dept)
    {
        _context.Departments.Add(dept);
        _context.SaveChanges();
    }

    public void CreatePosition(Position pos)
    {
        _context.Positions.Add(pos);
        _context.SaveChanges();
    }
}
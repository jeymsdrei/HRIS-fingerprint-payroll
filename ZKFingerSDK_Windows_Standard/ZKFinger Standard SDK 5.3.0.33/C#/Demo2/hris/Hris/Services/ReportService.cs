using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;
using System.Text;

namespace Hris.Services;

public class ReportService
{
    private readonly HrisDbContext _context;

    public ReportService(HrisDbContext context)
    {
        _context = context;
    }

    public string GenerateAttendanceReport(DateTime from, DateTime to, int? departmentId = null)
    {
        var query = _context.Attendances.Include(a => a.Employee).ThenInclude(e => e.Department).AsQueryable();
        query = query.Where(a => a.Date >= from && a.Date <= to);
        if (departmentId.HasValue)
            query = query.Where(a => a.Employee.DepartmentId == departmentId);

        var data = query.OrderBy(a => a.Date).ThenBy(a => a.Employee.LastName).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Attendance Report");
        sb.AppendLine($"Period: {from:d} to {to:d}");
        sb.AppendLine();
        sb.AppendLine("Employee,Department,Date,Time In,Time Out,Status");
        foreach (var a in data)
        {
            var status = a.IsLate ? "Late" : a.HasOvertime ? "Overtime" : a.IsUnderTime ? "Undertime" : "Present";
            sb.AppendLine($"{a.Employee.FullName},{a.Employee.Department?.Name},{a.Date:d},{a.TimeIn:t},{a.TimeOut:t},{status}");
        }
        return sb.ToString();
    }

    public string GeneratePayrollReport(DateTime from, DateTime to)
    {
        var data = _context.Payrolls.Include(p => p.Employee)
            .Where(p => p.PeriodStart >= from && p.PeriodEnd <= to)
            .OrderBy(p => p.Employee.LastName).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Payroll Report");
        sb.AppendLine($"Period: {from:d} to {to:d}");
        sb.AppendLine();
        sb.AppendLine("Employee,Period,Gross Pay,Deductions,Net Pay,Status");
        foreach (var p in data)
            sb.AppendLine($"{p.Employee.FullName},{p.PayrollPeriod},{p.GrossPay:C},{p.TotalDeductions:C},{p.NetPay:C},{p.Status}");
        return sb.ToString();
    }

    public string GenerateLeaveReport(DateTime from, DateTime to)
    {
        var data = _context.Leaves.Include(l => l.Employee)
            .Where(l => l.CreatedAt >= from && l.CreatedAt <= to)
            .OrderBy(l => l.Employee.LastName).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Leave Report");
        sb.AppendLine($"Period: {from:d} to {to:d}");
        sb.AppendLine();
        sb.AppendLine("Employee,Leave Type,Start,End,Days,Status");
        foreach (var l in data)
            sb.AppendLine($"{l.Employee.FullName},{l.LeaveType},{l.StartDate:d},{l.EndDate:d},{l.Days},{l.Status}");
        return sb.ToString();
    }

    public string GenerateEmployeeReport()
    {
        var data = _context.Employees.Include(e => e.Department).Include(e => e.Position)
            .Where(e => e.IsActive).OrderBy(e => e.LastName).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("Employee Report");
        sb.AppendLine();
        sb.AppendLine("Code,Name,Department,Position,Status,Date Hired");
        foreach (var e in data)
            sb.AppendLine($"{e.EmployeeCode},{e.FullName},{e.Department?.Name},{e.Position?.Title},{e.EmploymentStatus},{e.DateHired:d}");
        return sb.ToString();
    }

    public string ExportToCsv(string reportData, string reportName)
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "HRIS Reports");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, $"{reportName}_{DateTime.Now:yyyyMMddHHmmss}.csv");
        File.WriteAllText(path, reportData);
        return path;
    }
}
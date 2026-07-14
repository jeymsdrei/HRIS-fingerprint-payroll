using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class PayrollService
{
    private readonly HrisDbContext _context;
    private readonly NotificationService _notificationService;

    public PayrollService(HrisDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public List<Payroll> GetAllPayrolls()
        => _context.Payrolls.Include(p => p.Employee).OrderByDescending(p => p.ProcessedAt).ToList();

    public Payroll? GetPayrollById(int id)
        => _context.Payrolls.Include(p => p.Employee).Include(p => p.Deductions).FirstOrDefault(p => p.Id == id);

    public List<Payroll> GetEmployeePayrolls(int employeeId)
        => _context.Payrolls.Where(p => p.EmployeeId == employeeId).OrderByDescending(p => p.PeriodEnd).ToList();

    public Payroll? ProcessPayroll(int employeeId, DateTime periodStart, DateTime periodEnd, int processedByUserId)
    {
        var employee = _context.Employees.Find(employeeId);
        if (employee == null) return null;

        var attendances = _context.Attendances.Where(a =>
            a.EmployeeId == employeeId &&
            a.Date >= periodStart &&
            a.Date <= periodEnd).ToList();

        var regularDays = attendances.Count(a => a.TimeIn != null);
        var lateDays = attendances.Count(a => a.IsLate);
        var overtimeDays = attendances.Count(a => a.HasOvertime);
        var undertimeDays = attendances.Count(a => a.IsUnderTime);

        var totalLateMinutes = attendances.Where(a => a.LateMinutes.HasValue).Sum(a => a.LateMinutes.GetValueOrDefault().TotalMinutes);
        var totalOvertimeMinutes = attendances.Where(a => a.OvertimeMinutes.HasValue).Sum(a => a.OvertimeMinutes.GetValueOrDefault().TotalMinutes);
        var totalUndertimeMinutes = attendances.Where(a => a.UnderTimeMinutes.HasValue).Sum(a => a.UnderTimeMinutes.GetValueOrDefault().TotalMinutes);

        var hourlyRate = employee.HourlyRate > 0 ? employee.HourlyRate : employee.BaseSalary / 160;
        var dailyRate = hourlyRate * 8;

        var settings = _context.SystemSettings.ToDictionary(s => s.Key, s => s.Value);
        var lateRate = settings.TryGetValue("late_deduction_rate", out var lr) && decimal.TryParse(lr, out var lrd) ? lrd : 0.01m;
        var overtimeRate = settings.TryGetValue("overtime_rate", out var or) && decimal.TryParse(or, out var ord) ? ord : 1.25m;

        var grossPay = regularDays * dailyRate;
        var lateDeductions = (decimal)totalLateMinutes * hourlyRate * lateRate;
        var undertimeDeductions = (decimal)totalUndertimeMinutes * hourlyRate * lateRate;
        var overtimePay = (decimal)totalOvertimeMinutes * hourlyRate * overtimeRate / 60;

        var absenceDays = (periodEnd - periodStart).Days + 1 - regularDays;
        var absenceDeductions = absenceDays * dailyRate;

        var totalDeductions = lateDeductions + undertimeDeductions + absenceDeductions;
        var netPay = grossPay + overtimePay - totalDeductions;

        var payroll = new Payroll
        {
            EmployeeId = employeeId,
            PayrollPeriod = $"{periodStart:yyyy-MM-dd} to {periodEnd:yyyy-MM-dd}",
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            GrossPay = Math.Max(grossPay, 0),
            OvertimePay = Math.Max(overtimePay, 0),
            LateDeductions = Math.Max(lateDeductions, 0),
            AbsenceDeductions = Math.Max(absenceDeductions, 0),
            TotalDeductions = Math.Max(totalDeductions, 0),
            NetPay = Math.Max(netPay, 0),
            Status = "Processed",
            ProcessedAt = DateTime.UtcNow,
            ProcessedByUserId = processedByUserId
        };

        _context.Payrolls.Add(payroll);
        _context.SaveChanges();

        _notificationService.CreateNotification(employeeId, null, "Payroll Processed", $"Payroll for {employee.FullName} has been processed. Net Pay: {netPay:C}", "Payroll", "Payroll");

        _context.AuditLogs.Add(new AuditLog
        {
            Action = "PayrollProcessing",
            Module = "Payroll",
            Description = $"Payroll processed for {employee.FullName} ({employee.EmployeeCode}): Gross {grossPay:C}, Net {netPay:C}",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();

        return payroll;
    }

    public Payslip? GeneratePayslip(int payrollId)
    {
        var payroll = GetPayrollById(payrollId);
        if (payroll == null) return null;

        var payslip = new Payslip
        {
            PayrollId = payrollId,
            EmployeeId = payroll.EmployeeId,
            GeneratedAt = DateTime.UtcNow,
            PdfData = GeneratePayslipHtml(payroll)
        };

        _context.Payslips.Add(payslip);
        _context.SaveChanges();
        return payslip;
    }

    private string GeneratePayslipHtml(Payroll payroll)
    {
        var emp = _context.Employees.Find(payroll.EmployeeId);
        return $@"
            <html><body style='font-family:Arial;padding:20px'>
            <h2>Payslip</h2>
            <p><b>Employee:</b> {emp?.FullName} ({emp?.EmployeeCode})</p>
            <p><b>Period:</b> {payroll.PayrollPeriod}</p>
            <hr/>
            <p><b>Gross Pay:</b> {payroll.GrossPay:C}</p>
            <p><b>Overtime Pay:</b> {payroll.OvertimePay:C}</p>
            <p><b>Late Deductions:</b> ({payroll.LateDeductions:C})</p>
            <p><b>Absence Deductions:</b> ({payroll.AbsenceDeductions:C})</p>
            <p><b>Total Deductions:</b> ({payroll.TotalDeductions:C})</p>
            <hr/>
            <p><b>Net Pay:</b> {payroll.NetPay:C}</p>
            </body></html>";
    }

    public List<Benefit> GetAllBenefits() => _context.Benefits.Where(b => b.IsActive).ToList();
    public List<Deduction> GetAllDeductions() => _context.Deductions.Where(d => d.IsActive).ToList();
}
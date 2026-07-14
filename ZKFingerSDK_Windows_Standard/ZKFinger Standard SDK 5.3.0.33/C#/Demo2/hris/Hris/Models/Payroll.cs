namespace Hris.Models;

public class Payroll
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string PayrollPeriod { get; set; } = string.Empty;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal GrossPay { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal LateDeductions { get; set; }
    public decimal AbsenceDeductions { get; set; }
    public decimal Benefits { get; set; }
    public decimal Bonus { get; set; }
    public string? Status { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    public int? ProcessedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Employee Employee { get; set; } = null!;
    public User? ProcessedBy { get; set; }
    public ICollection<PayrollDeduction> Deductions { get; set; } = new List<PayrollDeduction>();
    public ICollection<Payslip> Payslips { get; set; } = new List<Payslip>();
}

public class PayrollDeduction
{
    public int Id { get; set; }
    public int PayrollId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public decimal Amount { get; set; }
    public string? Description { get; set; }

    public Payroll Payroll { get; set; } = null!;
}

public class Payslip
{
    public int Id { get; set; }
    public int PayrollId { get; set; }
    public int EmployeeId { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string? PdfData { get; set; }
    public bool IsDownloaded { get; set; }

    public Payroll Payroll { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}

public class Benefit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public decimal Amount { get; set; }
    public bool IsRecurring { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Deduction
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public decimal Amount { get; set; }
    public bool IsRecurring { get; set; }
    public string? Formula { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
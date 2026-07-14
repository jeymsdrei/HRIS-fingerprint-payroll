namespace Hris.Models;

public class Employee
{
    public int Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Suffix { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? CivilStatus { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int? DepartmentId { get; set; }
    public int? PositionId { get; set; }
    public string? EmploymentStatus { get; set; }
    public DateTime? DateHired { get; set; }
    public DateTime? DateRegularized { get; set; }
    public DateTime? DateResigned { get; set; }
    public string? PhotoPath { get; set; }
    public byte[]? PhotoData { get; set; }
    public string? Tin { get; set; }
    public string? Sss { get; set; }
    public string? Philhealth { get; set; }
    public string? Pagibig { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? EmergencyContactRelation { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal HourlyRate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Department? Department { get; set; }
    public Position? Position { get; set; }
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public ICollection<Fingerprint> Fingerprints { get; set; } = new List<Fingerprint>();
    public ICollection<Leave> Leaves { get; set; } = new List<Leave>();
    public ICollection<Payroll> Payrolls { get; set; } = new List<Payroll>();
    public ICollection<EmployeeDocument> Documents { get; set; } = new List<EmployeeDocument>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public string FullName => $"{FirstName} {MiddleName} {LastName}".Trim();
    public string FullNameWithCode => $"{EmployeeCode} - {FullName}";
}

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}

public class Position
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public decimal SalaryMin { get; set; }
    public decimal SalaryMax { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
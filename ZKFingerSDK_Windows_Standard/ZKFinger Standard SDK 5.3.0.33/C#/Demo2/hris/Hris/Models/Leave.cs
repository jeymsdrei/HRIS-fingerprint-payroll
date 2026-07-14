namespace Hris.Models;

public class Leave
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal Days { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = "Pending";
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Employee Employee { get; set; } = null!;
    public User? ApprovedBy { get; set; }
}

public class LeaveBalance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal RemainingDays => TotalDays - UsedDays;
    public int Year { get; set; } = DateTime.UtcNow.Year;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class MakeUpClass
{
    public int Id { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? InstructorId { get; set; }
    public DateTime ScheduleDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public string? Room { get; set; }
    public string Status { get; set; } = "Scheduled";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Employee? Instructor { get; set; }
    public ICollection<MakeUpClassAttendance> Attendances { get; set; } = new List<MakeUpClassAttendance>();
}

public class MakeUpClassAttendance
{
    public int Id { get; set; }
    public int MakeUpClassId { get; set; }
    public int EmployeeId { get; set; }
    public bool IsPresent { get; set; }
    public DateTime? TimeIn { get; set; }
    public DateTime? TimeOut { get; set; }

    public MakeUpClass MakeUpClass { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
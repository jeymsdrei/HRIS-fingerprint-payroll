namespace Hris.Models;

public class Attendance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public DateTime? TimeIn { get; set; }
    public DateTime? TimeOut { get; set; }
    public string? DeviceName { get; set; }
    public string? VerificationStatus { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Employee Employee { get; set; } = null!;

    public TimeSpan? TotalHours => TimeIn.HasValue && TimeOut.HasValue ? TimeOut.Value - TimeIn.Value : null;
    public bool IsLate { get; set; }
    public bool IsUnderTime { get; set; }
    public bool HasOvertime { get; set; }
    public TimeSpan? LateMinutes { get; set; }
    public TimeSpan? OvertimeMinutes { get; set; }
    public TimeSpan? UnderTimeMinutes { get; set; }
}

public class Fingerprint
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int SdkFid { get; set; }
    public string? FingerIndex { get; set; }
    public string? TemplateBase64 { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Employee Employee { get; set; } = null!;
}

public class FingerprintLog
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int? SdkFid { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? DeviceName { get; set; }
    public string? Status { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public Employee Employee { get; set; } = null!;
}
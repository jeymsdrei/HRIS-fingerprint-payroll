namespace Hris.Models;

public class EmployeeDocument
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Type { get; set; }
    public string? Category { get; set; }
    public string? FileName { get; set; }
    public byte[]? FileData { get; set; }
    public long FileSize { get; set; }
    public string? ContentType { get; set; }
    public string? Notes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public int? UploadedByUserId { get; set; }

    public Employee Employee { get; set; } = null!;
    public User? UploadedBy { get; set; }
}
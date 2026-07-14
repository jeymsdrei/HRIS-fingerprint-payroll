using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class AttendanceService
{
    private readonly HrisDbContext _context;
    private readonly NotificationService _notificationService;

    public AttendanceService(HrisDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public List<Attendance> GetAllAttendances()
        => _context.Attendances.Include(a => a.Employee).OrderByDescending(a => a.Date).ThenByDescending(a => a.TimeIn).ToList();

    public List<Attendance> GetAttendancesByDate(DateTime date)
        => _context.Attendances.Include(a => a.Employee).Where(a => a.Date.Date == date.Date).OrderBy(a => a.Employee.LastName).ToList();

    public List<Attendance> GetEmployeeAttendances(int employeeId)
        => _context.Attendances.Where(a => a.EmployeeId == employeeId).OrderByDescending(a => a.Date).ToList();

    public Attendance? GetTodayAttendance(int employeeId)
        => _context.Attendances.FirstOrDefault(a => a.EmployeeId == employeeId && a.Date.Date == DateTime.Today);

    public bool RecordTimeIn(int employeeId, string? deviceName = null, string? verificationStatus = null)
    {
        var existing = GetTodayAttendance(employeeId);
        if (existing?.TimeIn != null) return false;

        var now = DateTime.Now;
        var attendance = new Attendance
        {
            EmployeeId = employeeId,
            Date = now.Date,
            TimeIn = now,
            DeviceName = deviceName,
            VerificationStatus = verificationStatus,
            CreatedAt = DateTime.UtcNow
        };

        var settings = _context.SystemSettings.ToDictionary(s => s.Key, s => s.Value);
        if (settings.TryGetValue("time_in_start", out var start) && TimeSpan.TryParse(start, out var startTime))
        {
            var graceMinutes = settings.TryGetValue("time_in_grace", out var grace) && int.TryParse(grace, out var g) ? g : 15;
            if (now.TimeOfDay > startTime.Add(TimeSpan.FromMinutes(graceMinutes)))
            {
                attendance.IsLate = true;
                attendance.LateMinutes = now.TimeOfDay - startTime;
            }
        }

        _context.Attendances.Add(attendance);
        _context.SaveChanges();

        _notificationService.CreateNotification(employeeId, null, "Time In Recorded", "Your time in has been recorded.", "Attendance", "Attendance");
        return true;
    }

    public bool RecordTimeOut(int employeeId, string? deviceName = null, string? verificationStatus = null)
    {
        var today = GetTodayAttendance(employeeId);
        if (today == null || today.TimeOut != null) return false;

        var now = DateTime.Now;
        today.TimeOut = now;
        today.UpdatedAt = DateTime.UtcNow;

        if (today.TimeIn.HasValue)
        {
            var totalHours = (now - today.TimeIn.Value).TotalHours;
            var settings = _context.SystemSettings.ToDictionary(s => s.Key, s => s.Value);
            if (settings.TryGetValue("time_out_end", out var end) && TimeSpan.TryParse(end, out var endTime))
            {
                if (now.TimeOfDay < endTime)
                {
                    today.IsUnderTime = true;
                    today.UnderTimeMinutes = endTime - now.TimeOfDay;
                }
                if (now.TimeOfDay > endTime)
                {
                    today.HasOvertime = true;
                    today.OvertimeMinutes = now.TimeOfDay - endTime;
                }
            }
        }

        _context.SaveChanges();

        _notificationService.CreateNotification(employeeId, null, "Time Out Recorded", "Your time out has been recorded.", "Attendance", "Attendance");
        return true;
    }

    public int GetPresentToday()
        => _context.Attendances.Count(a => a.Date.Date == DateTime.Today && a.TimeIn != null);

    public int GetAbsentToday()
    {
        var activeEmployees = _context.Employees.Count(e => e.IsActive);
        var present = GetPresentToday();
        return activeEmployees - present;
    }

    public int GetLateToday()
        => _context.Attendances.Count(a => a.Date.Date == DateTime.Today && a.IsLate);

    public int GetOvertimeToday()
        => _context.Attendances.Count(a => a.Date.Date == DateTime.Today && a.HasOvertime);

    public List<Attendance> GetRecentAttendance(int count = 10)
        => _context.Attendances.Include(a => a.Employee).OrderByDescending(a => a.Date).ThenByDescending(a => a.TimeIn).Take(count).ToList();

    public List<FingerprintLog> GetRecentFingerprintLogs(int count = 10)
        => _context.FingerprintLogs.Include(f => f.Employee).OrderByDescending(f => f.Timestamp).Take(count).ToList();

    public void SyncAttendanceFromExternal(int employeeId, DateTime timestamp, string action, string? deviceName = null)
    {
        var date = timestamp.Date;
        var attendance = _context.Attendances.FirstOrDefault(a => a.EmployeeId == employeeId && a.Date == date);

        if (action == "Time In")
        {
            if (attendance == null)
            {
                attendance = new Attendance
                {
                    EmployeeId = employeeId,
                    Date = date,
                    TimeIn = timestamp,
                    DeviceName = deviceName,
                    VerificationStatus = "Fingerprint",
                    CreatedAt = DateTime.UtcNow
                };
                _context.Attendances.Add(attendance);
            }
            else if (attendance.TimeIn == null)
            {
                attendance.TimeIn = timestamp;
                attendance.UpdatedAt = DateTime.UtcNow;
            }
        }
        else if (action == "Time Out")
        {
            if (attendance != null && attendance.TimeOut == null)
            {
                attendance.TimeOut = timestamp;
                attendance.UpdatedAt = DateTime.UtcNow;
            }
        }

        _context.FingerprintLogs.Add(new FingerprintLog
        {
            EmployeeId = employeeId,
            Action = action,
            DeviceName = deviceName,
            Status = "Synced",
            Timestamp = DateTime.UtcNow
        });

        _context.SaveChanges();
    }

    public List<AttendanceTrend> GetAttendanceTrend(int days = 30)
    {
        var start = DateTime.Today.AddDays(-days);
        var data = _context.Attendances.Where(a => a.Date >= start)
            .GroupBy(a => a.Date)
            .Select(g => new AttendanceTrend
            {
                Date = g.Key,
                Present = g.Count(),
                Late = g.Count(a => a.IsLate),
                Overtime = g.Count(a => a.HasOvertime)
            })
            .OrderBy(a => a.Date)
            .ToList();
        return data;
    }
}

public class AttendanceTrend
{
    public DateTime Date { get; set; }
    public int Present { get; set; }
    public int Late { get; set; }
    public int Overtime { get; set; }
}
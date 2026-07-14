using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class LeaveService
{
    private readonly HrisDbContext _context;
    private readonly NotificationService _notificationService;

    public LeaveService(HrisDbContext context, NotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public List<Leave> GetAllLeaves()
        => _context.Leaves.Include(l => l.Employee).OrderByDescending(l => l.CreatedAt).ToList();

    public List<Leave> GetEmployeeLeaves(int employeeId)
        => _context.Leaves.Where(l => l.EmployeeId == employeeId).OrderByDescending(l => l.CreatedAt).ToList();

    public List<Leave> GetPendingLeaves()
        => _context.Leaves.Include(l => l.Employee).Where(l => l.Status == "Pending").OrderByDescending(l => l.CreatedAt).ToList();

    public int GetPendingLeaveCount()
        => _context.Leaves.Count(l => l.Status == "Pending");

    public bool RequestLeave(Leave leave)
    {
        var balance = _context.LeaveBalances
            .FirstOrDefault(lb => lb.EmployeeId == leave.EmployeeId && lb.LeaveType == leave.LeaveType && lb.Year == leave.StartDate.Year);

        if (balance != null && balance.RemainingDays < leave.Days)
            return false;

        leave.Status = "Pending";
        leave.CreatedAt = DateTime.UtcNow;
        _context.Leaves.Add(leave);
        _context.SaveChanges();

        _notificationService.CreateNotification(leave.EmployeeId, null, "Leave Requested", $"Leave request for {leave.LeaveType} from {leave.StartDate:d} to {leave.EndDate:d}", "Leave", "Leaves");
        return true;
    }

    public void ApproveLeave(int leaveId, int approvedByUserId)
    {
        var leave = _context.Leaves.Find(leaveId);
        if (leave == null) return;

        leave.Status = "Approved";
        leave.ApprovedByUserId = approvedByUserId;
        leave.ApprovedAt = DateTime.UtcNow;
        leave.UpdatedAt = DateTime.UtcNow;

        var balance = _context.LeaveBalances
            .FirstOrDefault(lb => lb.EmployeeId == leave.EmployeeId && lb.LeaveType == leave.LeaveType && lb.Year == leave.StartDate.Year);
        if (balance != null)
            balance.UsedDays += leave.Days;

        _context.SaveChanges();

        _notificationService.CreateNotification(leave.EmployeeId, null, "Leave Approved", $"Your {leave.LeaveType} leave has been approved.", "Leave", "Leaves");

        _context.AuditLogs.Add(new AuditLog
        {
            Action = "LeaveApproval",
            Module = "Leaves",
            Description = $"Leave {leave.LeaveType} for {leave.Employee?.FullName} approved",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();
    }

    public void RejectLeave(int leaveId, int approvedByUserId, string? remarks = null)
    {
        var leave = _context.Leaves.Find(leaveId);
        if (leave == null) return;

        leave.Status = "Rejected";
        leave.ApprovedByUserId = approvedByUserId;
        leave.Remarks = remarks;
        leave.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();

        _notificationService.CreateNotification(leave.EmployeeId, null, "Leave Rejected", $"Your {leave.LeaveType} leave has been rejected.", "Leave", "Leaves");
    }

    public LeaveBalance? GetLeaveBalance(int employeeId, string leaveType, int year)
        => _context.LeaveBalances.FirstOrDefault(lb => lb.EmployeeId == employeeId && lb.LeaveType == leaveType && lb.Year == year);

    public List<LeaveBalance> GetAllLeaveBalances(int employeeId)
        => _context.LeaveBalances.Where(lb => lb.EmployeeId == employeeId).ToList();

    public void InitializeLeaveBalances(int employeeId)
    {
        var types = new[] { "Vacation", "Sick", "Emergency", "Maternity", "Paternity" };
        var year = DateTime.Now.Year;
        foreach (var type in types)
        {
            if (!_context.LeaveBalances.Any(lb => lb.EmployeeId == employeeId && lb.LeaveType == type && lb.Year == year))
            {
                _context.LeaveBalances.Add(new LeaveBalance
                {
                    EmployeeId = employeeId,
                    LeaveType = type,
                    TotalDays = type switch { "Vacation" => 15, "Sick" => 15, "Emergency" => 5, "Maternity" => 105, "Paternity" => 10, _ => 10 },
                    Year = year
                });
            }
        }
        _context.SaveChanges();
    }
}
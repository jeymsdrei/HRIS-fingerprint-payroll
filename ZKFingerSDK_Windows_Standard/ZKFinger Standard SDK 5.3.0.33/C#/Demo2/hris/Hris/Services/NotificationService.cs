using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class NotificationService
{
    private readonly HrisDbContext _context;

    public NotificationService(HrisDbContext context)
    {
        _context = context;
    }

    public void CreateNotification(int? employeeId, int? userId, string title, string message, string type, string module)
    {
        var notification = new Notification
        {
            EmployeeId = employeeId,
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            Module = module,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Notifications.Add(notification);
        _context.SaveChanges();
    }

    public List<Notification> GetNotifications(int? employeeId, int? userId, int count = 20)
    {
        var query = _context.Notifications.AsQueryable();
        if (employeeId.HasValue)
            query = query.Where(n => n.EmployeeId == employeeId);
        if (userId.HasValue)
            query = query.Where(n => n.UserId == userId);
        return query.OrderByDescending(n => n.CreatedAt).Take(count).ToList();
    }

    public int GetUnreadCount(int? employeeId, int? userId)
    {
        var query = _context.Notifications.AsQueryable();
        if (employeeId.HasValue)
            query = query.Where(n => n.EmployeeId == employeeId);
        if (userId.HasValue)
            query = query.Where(n => n.UserId == userId);
        return query.Count(n => !n.IsRead);
    }

    public void MarkAsRead(int notificationId)
    {
        var notif = _context.Notifications.Find(notificationId);
        if (notif != null)
        {
            notif.IsRead = true;
            notif.ReadAt = DateTime.UtcNow;
            _context.SaveChanges();
        }
    }

    public void MarkAllAsRead(int? employeeId, int? userId)
    {
        var query = _context.Notifications.AsQueryable();
        if (employeeId.HasValue)
            query = query.Where(n => n.EmployeeId == employeeId);
        if (userId.HasValue)
            query = query.Where(n => n.UserId == userId);

        foreach (var n in query.Where(n => !n.IsRead))
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
        }
        _context.SaveChanges();
    }

    public void DeleteNotification(int notificationId)
    {
        var notif = _context.Notifications.Find(notificationId);
        if (notif != null)
        {
            _context.Notifications.Remove(notif);
            _context.SaveChanges();
        }
    }
}
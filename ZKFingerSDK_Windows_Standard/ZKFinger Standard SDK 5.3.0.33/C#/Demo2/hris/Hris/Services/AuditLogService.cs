using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class AuditLogService
{
    private readonly HrisDbContext _context;

    public AuditLogService(HrisDbContext context)
    {
        _context = context;
    }

    public List<AuditLog> GetAuditLogs(int count = 100)
        => _context.AuditLogs.Include(a => a.User).OrderByDescending(a => a.Timestamp).Take(count).ToList();

    public List<AuditLog> SearchAuditLogs(string keyword)
        => _context.AuditLogs.Include(a => a.User)
            .Where(a => a.Action.Contains(keyword) || a.Module.Contains(keyword) || a.Username.Contains(keyword) || a.Description!.Contains(keyword))
            .OrderByDescending(a => a.Timestamp).Take(100).ToList();

    public List<AuditLog> GetAuditLogsByModule(string module, int count = 50)
        => _context.AuditLogs.Include(a => a.User)
            .Where(a => a.Module == module)
            .OrderByDescending(a => a.Timestamp).Take(count).ToList();

    public void Log(string action, string module, string description, int? userId = null, string? username = null)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Username = username ?? "system",
            Action = action,
            Module = module,
            Description = description,
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();
    }
}
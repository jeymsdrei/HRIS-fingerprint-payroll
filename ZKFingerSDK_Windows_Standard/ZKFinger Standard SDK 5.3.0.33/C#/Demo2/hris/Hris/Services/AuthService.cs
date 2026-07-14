using Microsoft.EntityFrameworkCore;
using Hris.Data;
using Hris.Models;

namespace Hris.Services;

public class AuthService
{
    private readonly HrisDbContext _context;

    public User? CurrentUser { get; private set; }
    public List<string> CurrentPermissions { get; private set; } = new();

    public AuthService(HrisDbContext context)
    {
        _context = context;
    }

    public (bool success, string message, User? user) Login(string username, string password)
    {
        var user = _context.Users.Include(u => u.Role).ThenInclude(r => r.RolePermissions).ThenInclude(rp => rp.Permission)
            .FirstOrDefault(u => u.Username == username);

        if (user == null)
            return (false, "User not found", null);

        if (!user.IsActive)
            return (false, "Account is deactivated", null);

        if (user.IsLocked)
            return (false, "Account is locked. Contact administrator.", null);

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return (false, "Invalid password", null);

        user.LastLogin = DateTime.UtcNow;
        _context.SaveChanges();

        CurrentUser = user;
        CurrentPermissions = user.Role.RolePermissions
            .Select(rp => rp.Permission.Code)
            .ToList();

        _context.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Username = user.Username,
            Action = "Login",
            Module = "Auth",
            Description = $"{user.FullName} logged in",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();

        return (true, "Login successful", user);
    }

    public void Logout()
    {
        if (CurrentUser != null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = CurrentUser.Id,
                Username = CurrentUser.Username,
                Action = "Logout",
                Module = "Auth",
                Description = $"{CurrentUser.FullName} logged out",
                Timestamp = DateTime.UtcNow
            });
            _context.SaveChanges();
        }
        CurrentUser = null;
        CurrentPermissions.Clear();
    }

    public bool ChangePassword(int userId, string currentPassword, string newPassword)
    {
        var user = _context.Users.Find(userId);
        if (user == null || !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            return false;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();

        _context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Username = user.Username,
            Action = "ChangePassword",
            Module = "Auth",
            Description = $"{user.FullName} changed password",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();
        return true;
    }

    public void ResetPassword(int userId, string newPassword)
    {
        var user = _context.Users.Find(userId);
        if (user == null) return;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.IsLocked = false;
        user.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();

        _context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Username = user.Username,
            Action = "ResetPassword",
            Module = "Auth",
            Description = $"Password reset for {user.FullName}",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();
    }

    public List<User> GetAllUsers()
        => _context.Users.Include(u => u.Role).ToList();

    public User? GetUserById(int id)
        => _context.Users.Include(u => u.Role).FirstOrDefault(u => u.Id == id);

    public bool CreateUser(string username, string password, string fullName, string email, int roleId)
    {
        if (_context.Users.Any(u => u.Username == username))
            return false;

        var user = new User
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            FullName = fullName,
            Email = email,
            RoleId = roleId,
            IsActive = true
        };
        _context.Users.Add(user);
        _context.SaveChanges();

        _context.AuditLogs.Add(new AuditLog
        {
            Username = CurrentUser?.Username ?? "system",
            Action = "Create",
            Module = "Users",
            Description = $"Created user {username}",
            Timestamp = DateTime.UtcNow
        });
        _context.SaveChanges();
        return true;
    }

    public void ToggleUserStatus(int userId)
    {
        var user = _context.Users.Find(userId);
        if (user == null) return;
        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();
    }

    public void ToggleUserLock(int userId)
    {
        var user = _context.Users.Find(userId);
        if (user == null) return;
        user.IsLocked = !user.IsLocked;
        user.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();
    }

    public void UpdateUser(int userId, string fullName, string email, int roleId)
    {
        var user = _context.Users.Find(userId);
        if (user == null) return;
        user.FullName = fullName;
        user.Email = email;
        user.RoleId = roleId;
        user.UpdatedAt = DateTime.UtcNow;
        _context.SaveChanges();
    }
}
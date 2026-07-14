using Microsoft.EntityFrameworkCore;
using Hris.Models;

namespace Hris.Data;

public static class DatabaseInitializer
{
    public static void Initialize(HrisDbContext context)
    {
        context.Database.EnsureCreated();
        SeedRoles(context);
        SeedPermissions(context);
        SeedRolePermissions(context);
        SeedUsers(context);
        SeedDepartments(context);
        SeedPositions(context);
        SeedSettings(context);
    }

    private static void SeedRoles(HrisDbContext context)
    {
        if (context.Roles.Any()) return;
        context.Roles.AddRange(
            new Role { Name = "Administrator", Description = "Full system access" },
            new Role { Name = "Registrar", Description = "Employee and attendance records management" },
            new Role { Name = "HR Personnel", Description = "Human resource operations" },
            new Role { Name = "Accounting", Description = "Payroll and compensation" },
            new Role { Name = "Employee", Description = "Self-service portal" }
        );
        context.SaveChanges();
    }

    private static void SeedPermissions(HrisDbContext context)
    {
        if (context.Permissions.Any()) return;
        var perms = new List<Permission>();
        var modules = new[] { "Dashboard", "Employees", "Attendance", "Payroll", "Leaves",
                              "Reports", "Users", "Settings", "AuditLogs", "BackupRestore",
                              "Fingerprint", "Documents", "MakeUpClasses", "Notifications" };
        int id = 1;
        foreach (var module in modules)
        {
            perms.Add(new Permission { Id = id++, Name = $"View {module}", Code = $"VIEW_{module.ToUpper()}", Module = module });
            perms.Add(new Permission { Id = id++, Name = $"Create {module}", Code = $"CREATE_{module.ToUpper()}", Module = module });
            perms.Add(new Permission { Id = id++, Name = $"Edit {module}", Code = $"EDIT_{module.ToUpper()}", Module = module });
            perms.Add(new Permission { Id = id++, Name = $"Delete {module}", Code = $"DELETE_{module.ToUpper()}", Module = module });
        }
        context.Permissions.AddRange(perms);
        context.SaveChanges();
    }

    private static void SeedRolePermissions(HrisDbContext context)
    {
        if (context.RolePermissions.Any()) return;
        var allPerms = context.Permissions.ToList();
        var roles = context.Roles.ToDictionary(r => r.Name, r => r.Id);

        var adminPerms = allPerms.Select(p => new RolePermission { RoleId = roles["Administrator"], PermissionId = p.Id }).ToList();

        var registrarAccess = new[] { "Dashboard", "Employees", "Attendance", "Leaves", "Reports", "Documents", "MakeUpClasses", "Notifications", "Fingerprint" };
        var registrarPerms = allPerms.Where(p => registrarAccess.Contains(p.Module)).Select(p => new RolePermission { RoleId = roles["Registrar"], PermissionId = p.Id }).ToList();

        var hrAccess = new[] { "Dashboard", "Employees", "Attendance", "Leaves", "Reports", "Documents", "Notifications", "MakeUpClasses" };
        var hrPerms = allPerms.Where(p => hrAccess.Contains(p.Module)).Select(p => new RolePermission { RoleId = roles["HR Personnel"], PermissionId = p.Id }).ToList();

        var accountingAccess = new[] { "Dashboard", "Payroll", "Reports" };
        var accountingPerms = allPerms.Where(p => accountingAccess.Contains(p.Module)).Select(p => new RolePermission { RoleId = roles["Accounting"], PermissionId = p.Id }).ToList();

        var employeeAccess = new[] { "Dashboard", "Notifications" };
        var employeePerms = allPerms.Where(p => employeeAccess.Contains(p.Module) && (p.Code.StartsWith("VIEW_"))).Select(p => new RolePermission { RoleId = roles["Employee"], PermissionId = p.Id }).ToList();

        context.RolePermissions.AddRange(adminPerms);
        context.RolePermissions.AddRange(registrarPerms);
        context.RolePermissions.AddRange(hrPerms);
        context.RolePermissions.AddRange(accountingPerms);
        context.RolePermissions.AddRange(employeePerms);
        context.SaveChanges();
    }

    private static void SeedUsers(HrisDbContext context)
    {
        if (context.Users.Any()) return;
        var roles = context.Roles.ToDictionary(r => r.Name, r => r.Id);
        context.Users.AddRange(
            new User { Username = "admin", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"), FullName = "System Administrator", Email = "admin@hris.local", RoleId = roles["Administrator"], IsActive = true },
            new User { Username = "registrar", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Registrar@123"), FullName = "Registrar User", Email = "registrar@hris.local", RoleId = roles["Registrar"], IsActive = true },
            new User { Username = "hr", PasswordHash = BCrypt.Net.BCrypt.HashPassword("HR@123"), FullName = "HR Personnel", Email = "hr@hris.local", RoleId = roles["HR Personnel"], IsActive = true },
            new User { Username = "accounting", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Accounting@123"), FullName = "Accounting User", Email = "accounting@hris.local", RoleId = roles["Accounting"], IsActive = true },
            new User { Username = "employee", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee@123"), FullName = "Employee User", Email = "employee@hris.local", RoleId = roles["Employee"], IsActive = true }
        );
        context.SaveChanges();
    }

    private static void SeedDepartments(HrisDbContext context)
    {
        if (context.Departments.Any()) return;
        context.Departments.AddRange(
            new Department { Name = "Human Resources", Code = "HR", Description = "Human Resources Department" },
            new Department { Name = "Finance", Code = "FIN", Description = "Finance and Accounting" },
            new Department { Name = "Information Technology", Code = "IT", Description = "IT Department" },
            new Department { Name = "Administration", Code = "ADMIN", Description = "Administration" },
            new Department { Name = "Academic", Code = "ACAD", Description = "Academic Affairs" }
        );
        context.SaveChanges();
    }

    private static void SeedPositions(HrisDbContext context)
    {
        if (context.Positions.Any()) return;
        context.Positions.AddRange(
            new Position { Title = "HR Manager", Code = "HRMGR", SalaryMin = 50000, SalaryMax = 80000 },
            new Position { Title = "Accountant", Code = "ACC", SalaryMin = 35000, SalaryMax = 55000 },
            new Position { Title = "IT Specialist", Code = "ITSP", SalaryMin = 30000, SalaryMax = 60000 },
            new Position { Title = "Registrar", Code = "REG", SalaryMin = 40000, SalaryMax = 65000 },
            new Position { Title = "Professor", Code = "PROF", SalaryMin = 40000, SalaryMax = 70000 },
            new Position { Title = "Administrative Assistant", Code = "ADMA", SalaryMin = 25000, SalaryMax = 35000 }
        );
        context.SaveChanges();
    }

    private static void SeedSettings(HrisDbContext context)
    {
        if (context.SystemSettings.Any()) return;
        context.SystemSettings.AddRange(
            new SystemSetting { Key = "company_name", Value = "HRIS Enterprise", Category = "General" },
            new SystemSetting { Key = "company_address", Value = "", Category = "General" },
            new SystemSetting { Key = "time_in_start", Value = "08:00", Category = "Attendance", Description = "Start of morning shift" },
            new SystemSetting { Key = "time_in_grace", Value = "15", Category = "Attendance", Description = "Grace period in minutes" },
            new SystemSetting { Key = "time_out_end", Value = "17:00", Category = "Attendance", Description = "End of shift" },
            new SystemSetting { Key = "late_deduction_rate", Value = "0.01", Category = "Payroll", Description = "Per minute late deduction rate" },
            new SystemSetting { Key = "overtime_rate", Value = "1.25", Category = "Payroll", Description = "Overtime multiplier" },
            new SystemSetting { Key = "automatic_backup_enabled", Value = "true", Category = "Backup" },
            new SystemSetting { Key = "automatic_backup_interval", Value = "24", Category = "Backup", Description = "Hours between backups" },
            new SystemSetting { Key = "theme", Value = "Light", Category = "Appearance" }
        );
        context.SaveChanges();
    }

    public static void BackupDatabase(string sourcePath, string backupPath)
    {
        var dir = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
        File.Copy(sourcePath, backupPath, true);
    }

    public static void RestoreDatabase(string backupPath, string targetPath)
    {
        File.Copy(backupPath, targetPath, true);
    }

    public static bool VerifyDatabaseIntegrity(string dbPath)
    {
        try
        {
            using var conn = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check";
            var result = cmd.ExecuteScalar()?.ToString();
            return result == "ok";
        }
        catch { return false; }
    }
}
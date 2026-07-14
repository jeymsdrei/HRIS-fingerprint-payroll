using Microsoft.EntityFrameworkCore;
using Hris.Models;

namespace Hris.Data;

public class HrisDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Fingerprint> Fingerprints => Set<Fingerprint>();
    public DbSet<FingerprintLog> FingerprintLogs => Set<FingerprintLog>();
    public DbSet<Payroll> Payrolls => Set<Payroll>();
    public DbSet<PayrollDeduction> PayrollDeductions => Set<PayrollDeduction>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<Benefit> Benefits => Set<Benefit>();
    public DbSet<Deduction> Deductions => Set<Deduction>();
    public DbSet<Leave> Leaves => Set<Leave>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<MakeUpClass> MakeUpClasses => Set<MakeUpClass>();
    public DbSet<MakeUpClassAttendance> MakeUpClassAttendances => Set<MakeUpClassAttendance>();
    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<BackupHistory> BackupHistories => Set<BackupHistory>();

    private readonly string _dbPath;

    public HrisDbContext()
    {
        _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hris.db");
    }

    public HrisDbContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={_dbPath}");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.HasOne(u => u.Role).WithMany(r => r.Users).HasForeignKey(u => u.RoleId);
        });

        modelBuilder.Entity<RolePermission>(e =>
        {
            e.HasKey(rp => new { rp.RoleId, rp.PermissionId });
            e.HasOne(rp => rp.Role).WithMany(r => r.RolePermissions).HasForeignKey(rp => rp.RoleId);
            e.HasOne(rp => rp.Permission).WithMany(p => p.RolePermissions).HasForeignKey(rp => rp.PermissionId);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.HasIndex(emp => emp.EmployeeCode).IsUnique();
            e.HasOne(emp => emp.Department).WithMany(d => d.Employees).HasForeignKey(emp => emp.DepartmentId);
            e.HasOne(emp => emp.Position).WithMany(p => p.Employees).HasForeignKey(emp => emp.PositionId);
        });

        modelBuilder.Entity<Attendance>(e =>
        {
            e.HasOne(a => a.Employee).WithMany(emp => emp.Attendances).HasForeignKey(a => a.EmployeeId);
            e.HasIndex(a => new { a.EmployeeId, a.Date });
        });

        modelBuilder.Entity<Fingerprint>(e =>
        {
            e.HasOne(f => f.Employee).WithMany(emp => emp.Fingerprints).HasForeignKey(f => f.EmployeeId);
        });

        modelBuilder.Entity<FingerprintLog>(e =>
        {
            e.HasOne(f => f.Employee).WithMany().HasForeignKey(f => f.EmployeeId);
        });

        modelBuilder.Entity<Payroll>(e =>
        {
            e.HasOne(p => p.Employee).WithMany(emp => emp.Payrolls).HasForeignKey(p => p.EmployeeId);
            e.HasOne(p => p.ProcessedBy).WithMany().HasForeignKey(p => p.ProcessedByUserId);
        });

        modelBuilder.Entity<PayrollDeduction>(e =>
        {
            e.HasOne(pd => pd.Payroll).WithMany(p => p.Deductions).HasForeignKey(pd => pd.PayrollId);
        });

        modelBuilder.Entity<Payslip>(e =>
        {
            e.HasOne(p => p.Payroll).WithMany(pay => pay.Payslips).HasForeignKey(p => p.PayrollId);
            e.HasOne(p => p.Employee).WithMany().HasForeignKey(p => p.EmployeeId);
        });

        modelBuilder.Entity<Leave>(e =>
        {
            e.HasOne(l => l.Employee).WithMany(emp => emp.Leaves).HasForeignKey(l => l.EmployeeId);
            e.HasOne(l => l.ApprovedBy).WithMany().HasForeignKey(l => l.ApprovedByUserId);
        });

        modelBuilder.Entity<MakeUpClass>(e =>
        {
            e.HasOne(m => m.Instructor).WithMany().HasForeignKey(m => m.InstructorId);
        });

        modelBuilder.Entity<MakeUpClassAttendance>(e =>
        {
            e.HasOne(m => m.MakeUpClass).WithMany(mc => mc.Attendances).HasForeignKey(m => m.MakeUpClassId);
            e.HasOne(m => m.Employee).WithMany().HasForeignKey(m => m.EmployeeId);
        });

        modelBuilder.Entity<EmployeeDocument>(e =>
        {
            e.HasOne(d => d.Employee).WithMany(emp => emp.Documents).HasForeignKey(d => d.EmployeeId);
            e.HasOne(d => d.UploadedBy).WithMany().HasForeignKey(d => d.UploadedByUserId);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.HasOne(n => n.Employee).WithMany(emp => emp.Notifications).HasForeignKey(n => n.EmployeeId);
            e.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId);
        });

        modelBuilder.Entity<SystemSetting>(e =>
        {
            e.HasIndex(s => s.Key).IsUnique();
        });

        modelBuilder.Entity<LeaveBalance>(e =>
        {
            e.HasIndex(lb => new { lb.EmployeeId, lb.LeaveType, lb.Year }).IsUnique();
        });
    }
}
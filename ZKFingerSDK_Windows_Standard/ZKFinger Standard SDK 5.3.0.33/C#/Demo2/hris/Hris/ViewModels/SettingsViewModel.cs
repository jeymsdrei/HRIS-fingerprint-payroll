using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Data;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly HrisDbContext _context;

    [ObservableProperty]
    private bool _isDarkMode;

    [ObservableProperty]
    private string _companyName = string.Empty;

    [ObservableProperty]
    private string _companyAddress = string.Empty;

    [ObservableProperty]
    private string _timeInStart = "08:00";

    [ObservableProperty]
    private string _timeInGrace = "15";

    [ObservableProperty]
    private string _timeOutEnd = "17:00";

    [ObservableProperty]
    private string _lateRate = "0.01";

    [ObservableProperty]
    private string _overtimeRate = "1.25";

    [ObservableProperty]
    private bool _autoBackup;

    [ObservableProperty]
    private string _backupInterval = "24";

    [ObservableProperty]
    private ObservableCollection<BackupHistory> _backupHistory = new();

    public SettingsViewModel(HrisDbContext context)
    {
        _context = context;
    }

    [RelayCommand]
    public void LoadSettings()
    {
        try
        {
            var settings = _context.SystemSettings.ToDictionary(s => s.Key, s => s.Value);

            CompanyName = settings.GetValueOrDefault("company_name", "HRIS Enterprise");
            CompanyAddress = settings.GetValueOrDefault("company_address", "");
            TimeInStart = settings.GetValueOrDefault("time_in_start", "08:00");
            TimeInGrace = settings.GetValueOrDefault("time_in_grace", "15");
            TimeOutEnd = settings.GetValueOrDefault("time_out_end", "17:00");
            LateRate = settings.GetValueOrDefault("late_deduction_rate", "0.01");
            OvertimeRate = settings.GetValueOrDefault("overtime_rate", "1.25");
            AutoBackup = settings.GetValueOrDefault("automatic_backup_enabled", "true") == "true";
            BackupInterval = settings.GetValueOrDefault("automatic_backup_interval", "24");
            IsDarkMode = settings.GetValueOrDefault("theme", "Light") == "Dark";

            BackupHistory = new ObservableCollection<BackupHistory>(
                _context.BackupHistories.OrderByDescending(b => b.CreatedAt).Take(20).ToList());
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Settings.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private void SaveSettings()
    {
        try
        {
            SaveSetting("company_name", CompanyName);
            SaveSetting("company_address", CompanyAddress);
            SaveSetting("time_in_start", TimeInStart);
            SaveSetting("time_in_grace", TimeInGrace);
            SaveSetting("time_out_end", TimeOutEnd);
            SaveSetting("late_deduction_rate", LateRate);
            SaveSetting("overtime_rate", OvertimeRate);
            SaveSetting("automatic_backup_enabled", AutoBackup ? "true" : "false");
            SaveSetting("automatic_backup_interval", BackupInterval);
            SaveSetting("theme", IsDarkMode ? "Dark" : "Light");

            _context.SaveChanges();
            SetStatus("Settings saved successfully.");
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Settings.Save: {ex}\n");
            SetError($"Failed to save: {ex.Message}");
        }
    }

    private void SaveSetting(string key, string value)
    {
        var setting = _context.SystemSettings.FirstOrDefault(s => s.Key == key);
        if (setting != null)
        {
            setting.Value = value;
            setting.UpdatedAt = DateTime.UtcNow;
        }
    }

    [RelayCommand]
    private void CreateBackup()
    {
        try
        {
            var backupDir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
            System.IO.Directory.CreateDirectory(backupDir);
            var backupPath = System.IO.Path.Combine(backupDir, $"hris_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db");
            var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hris.db");

            DatabaseInitializer.BackupDatabase(dbPath, backupPath);

            var info = new System.IO.FileInfo(backupPath);
            _context.BackupHistories.Add(new BackupHistory
            {
                FileName = info.Name,
                FilePath = backupPath,
                FileSize = info.Length,
                Type = "Manual",
                Status = "Success",
                CreatedAt = DateTime.UtcNow
            });
            _context.SaveChanges();

            SetStatus($"Backup created: {info.Name}");
            LoadSettings();
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Backup: {ex}\n");
            SetError($"Backup failed: {ex.Message}");
        }
    }

    [RelayCommand]
    private void VerifyIntegrity()
    {
        try
        {
            var dbPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hris.db");
            var ok = DatabaseInitializer.VerifyDatabaseIntegrity(dbPath);
            SetStatus(ok ? "Database integrity check: PASSED" : "Database integrity check: FAILED");
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] Integrity: {ex}\n");
        }
    }
}
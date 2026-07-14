using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hris.Services;
using Hris.Models;
using System.Collections.ObjectModel;

namespace Hris.ViewModels;

public partial class AuditLogViewModel : BaseViewModel
{
    private readonly AuditLogService _auditLogService;

    [ObservableProperty]
    private ObservableCollection<AuditLog> _auditLogs = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedModule = "All";

    public List<string> Modules { get; } = new()
    { "All", "Auth", "Users", "Employees", "Attendance", "Payroll", "Leaves", "Reports", "Settings" };

    public AuditLogViewModel(AuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [RelayCommand]
    public void LoadLogs()
    {
        try
        {
            AuditLogs = new ObservableCollection<AuditLog>(_auditLogService.GetAuditLogs(200));
        }
        catch (Exception ex)
        {
            System.IO.File.AppendAllText("hris_error.log", $"[{DateTime.Now}] AuditLog.Load: {ex}\n");
        }
    }

    [RelayCommand]
    private void Search()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            LoadLogs();
        else
            AuditLogs = new ObservableCollection<AuditLog>(_auditLogService.SearchAuditLogs(SearchText));
    }

    [RelayCommand]
    private void FilterByModule()
    {
        if (SelectedModule == "All")
            LoadLogs();
        else
            AuditLogs = new ObservableCollection<AuditLog>(_auditLogService.GetAuditLogsByModule(SelectedModule));
    }
}
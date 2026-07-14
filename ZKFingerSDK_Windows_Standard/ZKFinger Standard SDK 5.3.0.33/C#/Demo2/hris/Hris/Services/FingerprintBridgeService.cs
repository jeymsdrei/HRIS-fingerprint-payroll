using Hris.Data;
using Hris.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Hris.Services;

public class FingerprintBridgeService : IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _bridgeDir;
    private readonly string _bridgePath;
    private readonly string _processedPath;
    private FileSystemWatcher? _watcher;
    private Timer? _fallbackTimer;
    private long _lastReadPosition;
    private bool _disposed;
    private readonly object _lock = new();

    public FingerprintBridgeService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        _bridgeDir = Path.Combine(Path.GetTempPath(), "BiometricBridge");
        _bridgePath = Path.Combine(_bridgeDir, "fingerprint_bridge.json");
        _processedPath = Path.Combine(_bridgeDir, "fingerprint_bridge.position");
    }

    public void Start()
    {
        Directory.CreateDirectory(_bridgeDir);
        _lastReadPosition = LoadProcessedPosition();

        if (!File.Exists(_bridgePath))
            File.WriteAllText(_bridgePath, "");

        _watcher = new FileSystemWatcher(_bridgeDir, "fingerprint_bridge.json")
        {
            NotifyFilter = NotifyFilters.Size | NotifyFilters.LastWrite,
            EnableRaisingEvents = true
        };
        _watcher.Changed += OnBridgeFileChanged;

        _fallbackTimer = new Timer(_ => PollBridge(), null, 1000, 1000);

        ProcessExistingLines();
    }

    private void OnBridgeFileChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            Thread.Sleep(100);
            PollBridge();
        }
        catch { }
    }

    private long LoadProcessedPosition()
    {
        try
        {
            if (File.Exists(_processedPath))
            {
                var text = File.ReadAllText(_processedPath);
                if (long.TryParse(text.Trim(), out var pos))
                    return pos;
            }
        }
        catch { }
        return 0;
    }

    private void SaveProcessedPosition(long position)
    {
        try
        {
            Directory.CreateDirectory(_bridgeDir);
            File.WriteAllText(_processedPath, position.ToString());
        }
        catch { }
    }

    private void ProcessExistingLines()
    {
        try
        {
            if (!File.Exists(_bridgePath)) return;
            PollBridge();
        }
        catch { }
    }

    private void PollBridge()
    {
        lock (_lock)
        {
            try
            {
                if (_disposed) return;

                using var fs = new FileStream(_bridgePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (fs.Length <= _lastReadPosition)
                    return;

                fs.Seek(_lastReadPosition, SeekOrigin.Begin);
                using var reader = new StreamReader(fs);
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    ProcessBridgeLine(line.Trim());
                }

                _lastReadPosition = fs.Length;
                SaveProcessedPosition(_lastReadPosition);
            }
            catch (Exception ex)
            {
                File.AppendAllText("hris_error.log", $"[{DateTime.Now}] FingerprintBridge.Poll: {ex}\n");
            }
        }
    }

    private void ProcessBridgeLine(string json)
    {
        try
        {
            var parts = json.TrimStart('{').TrimEnd('}').Split(',');
            string? employeeCode = null, dateTimeStr = null, action = null;
            string? firstName = null, lastName = null;

            foreach (var part in parts)
            {
                var kv = part.Split(':', 2);
                if (kv.Length != 2) continue;
                var key = kv[0].Trim().Trim('"');
                var value = kv[1].Trim().Trim('"');
                switch (key)
                {
                    case "EmployeeID": employeeCode = value; break;
                    case "DateTime": dateTimeStr = value; break;
                    case "Action": action = value; break;
                    case "FirstName": firstName = value; break;
                    case "LastName": lastName = value; break;
                }
            }

            if (string.IsNullOrEmpty(employeeCode) || string.IsNullOrEmpty(action))
                return;

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HrisDbContext>();
            var attendanceService = scope.ServiceProvider.GetRequiredService<AttendanceService>();

            if (action == "Register")
            {
                var exists = context.Employees.Any(e => e.EmployeeCode == employeeCode);
                if (!exists)
                {
                    context.Employees.Add(new Employee
                    {
                        EmployeeCode = employeeCode,
                        FirstName = firstName ?? "Fingerprint",
                        LastName = lastName ?? $"User #{employeeCode}",
                        EmploymentStatus = "Active",
                        IsActive = true,
                        DateHired = DateTime.Today,
                        CreatedAt = DateTime.UtcNow
                    });
                    context.SaveChanges();
                }
                return;
            }

            var emp = context.Employees.FirstOrDefault(e => e.EmployeeCode == employeeCode);

            if (emp == null)
            {
                emp = new Employee
                {
                    EmployeeCode = employeeCode,
                    FirstName = firstName ?? "Fingerprint",
                    LastName = lastName ?? $"User #{employeeCode}",
                    EmploymentStatus = "Active",
                    IsActive = true,
                    DateHired = DateTime.Today,
                    CreatedAt = DateTime.UtcNow
                };
                context.Employees.Add(emp);
                context.SaveChanges();
            }

            if (!string.IsNullOrEmpty(dateTimeStr) && DateTime.TryParse(dateTimeStr, out var timestamp))
            {
                attendanceService.SyncAttendanceFromExternal(emp.Id, timestamp, action, "Fingerprint Scanner");
            }
        }
        catch (Exception ex)
        {
            File.AppendAllText("hris_error.log", $"[{DateTime.Now}] FingerprintBridge.ProcessLine: {ex}\n");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _watcher?.Dispose();
        _fallbackTimer?.Dispose();
    }
}

# HRIS System Info

## Accounts

| Username    | Password          | Role          |
|-------------|-------------------|---------------|
| admin       | Admin@123         | Administrator |
| registrar   | Registrar@123     | Registrar     |
| hr          | HR@123            | HR Personnel  |
| accounting  | Accounting@123    | Accounting    |
| employee    | Employee@123      | Employee      |

All accounts are seeded on first run.

## Technology Stack

| Component        | Technology                   |
|------------------|------------------------------|
| Framework        | .NET 8 WPF (`net8.0-windows`) |
| Language         | C#                           |
| UI Pattern       | MVVM (CommunityToolkit.Mvvm) |
| Database         | SQLite                       |
| ORM              | EF Core 8.0.11               |
| Auth             | BCrypt password hashing      |
| DI               | Microsoft.Extensions.DI      |
| Fingerprint SDK  | ZKTeco ZK Fingerprint SDK    |
| Barcode          | ZXing.Net                    |

## Database

- **File:** `hris.db` (auto-created in the app executable directory)
- **Connection:** `Data Source=<appdir>/hris.db`

## Roles & Permissions

| Role          | Access Level                                                |
|---------------|-------------------------------------------------------------|
| Administrator | Full system access (all modules CRUD)                       |
| Registrar     | Employees, Attendance, Leaves, Reports, Documents, Fingerprint |
| HR Personnel  | Employees, Attendance, Leaves, Reports, Documents           |
| Accounting    | Dashboard, Payroll, Reports                                 |
| Employee      | Dashboard, Notifications (read-only)                        |

## Startup

- App launches `LoginWindow` on start
- On successful login, `MainWindow` opens
- Logout returns to `LoginWindow`

## Repo Location

```
C#\Demo2\hris\Hris\
```

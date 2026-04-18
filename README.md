# PAS (Project Approval System)

ASP.NET Core MVC application for the PUSL2020 coursework brief:
- Blind matching of student proposals with supervisors
- Identity reveal only after confirmed match
- Role-based access for Student, Supervisor, Admin/WebMaster
- EF Core SQL Server + migrations

## Stack
- .NET 8
- ASP.NET Core MVC + Identity
- Entity Framework Core (SQL Server)
- xUnit tests (unit + integration + functional)

## Run
1. Start SQL Edge locally:
   - `./scripts/start_sql_edge.sh`
2. Run the app:
   - `export PATH="$HOME/.dotnet:$PATH"`
   - `dotnet run --project PAS.Web`

## One-Click Setup
- Windows (double-click): `ONE_CLICK_SETUP_WINDOWS.bat`
- Windows (terminal): `powershell -ExecutionPolicy Bypass -File .\scripts\setup_and_run_windows.ps1`
- macOS/Linux (terminal): `./scripts/setup_and_run.sh`

Notes:
- Windows script starts SQL Server container `pas-sql` using `mcr.microsoft.com/mssql/server:2022-latest`.
- macOS script uses `start_sql_edge.sh` (container `pas-sql-edge`) when `colima` is installed.
- Both scripts run the app on `http://localhost:5145`.

## Seeded Accounts
Default password for all seeded users: `Pass@1234`
- `admin@pas.local` (Admin)
- `student1@pas.local` (Student)
- `supervisor1@pas.local` (Supervisor)

## Tests
- `dotnet test PAS.sln`
- `python3 scripts/e2e_smoke_test.py` (app must be running on `http://localhost:5145`)

## Coursework Mapping
- Student features: submit/edit/withdraw + status tracking + reveal after match
- Supervisor features: expertise tags + blind dashboard + interest + confirm match
- Admin features: research area management + allocation oversight + user creation + reassignment
- Security/engineering: Identity login, RBAC, EF Core migrations, testing suite

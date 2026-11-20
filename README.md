# CareFlow - Diagnostic Booking Management

ITSD81 Performance Task 4. A small Avalonia desktop application that lets staff view the remaining
daily capacity of diagnostic services, book **one to three services for one patient in a single
all-or-nothing transaction**, and look up previously confirmed bookings. Data is stored in SQLite
through Entity Framework Core and survives application restarts.

**Team members:** `<Member 1 full name>` and `<Member 2 full name>`   <!-- TODO: fill in -->

---

## 1. Requirements

| Tool | Version |
|---|---|
| .NET SDK | 8.0 or newer - the projects target `net8.0`, and newer SDKs build that target |
| Visual Studio 2022 | 17.8 or newer - optional; the SDK and `dotnet run` are enough, and Avalonia comes from NuGet. The **.NET desktop development** workload is only needed if you want the Package Manager Console |
| *(optional)* DB Browser for SQLite | to inspect the database file |

All fictional patient data is created by the seed data. There are no passwords or credentials anywhere.

## 2. First-time setup (Visual Studio)

**Step 1 - Open and restore.** Open `CareFlow.sln`. Visual Studio restores the NuGet packages automatically.
Right-click **CareFlow.Desktop** > *Set as Startup Project*. Build the solution (Ctrl+Shift+B).

**Step 2 - The initial migration is already in the repository.** `src/CareFlow.Infrastructure/Migrations`
holds the committed `InitialCreate` migration (tables, constraints, and seed data), so there is nothing to
generate before the first run. Do **not** run `Add-Migration InitialCreate` again - that name already exists
and you would end up with a second, empty migration.

Only when you change the entity model or its configuration do you need a new migration. Open
*Tools > NuGet Package Manager > Package Manager Console* and run:

```powershell
Add-Migration <DescriptiveName> -Project CareFlow.Infrastructure -StartupProject CareFlow.Desktop -OutputDir Migrations
```

Command-line alternative (from the solution folder):

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11     # only once per machine
dotnet ef migrations add <DescriptiveName> --project src/CareFlow.Infrastructure --startup-project src/CareFlow.Desktop --output-dir Migrations
```

Commit every migration you add, together with `CareFlowDbContextModelSnapshot.cs` - the database is
reproduced from that history.

**Step 3 - Run.** Press F5 (or `dotnet run --project src/CareFlow.Desktop`).
On start-up the app applies the migrations: it creates the database and the seed data on the first run and
keeps all existing bookings afterwards. The database is never deleted or recreated automatically.

- Database file: `%LocalAppData%\CareFlow\careflow.db`
- Use another file by setting the `CAREFLOW_DB_PATH` environment variable before starting the app.
- To apply migrations manually to that same file:
  ```powershell
  $env:CAREFLOW_DB_PATH = "$env:LOCALAPPDATA\CareFlow\careflow.db"
  dotnet ef database update --project src/CareFlow.Infrastructure --startup-project src/CareFlow.Desktop
  ```
- To start from a clean database, close the app and delete the `.db` file; the next start recreates it from the migrations.

**Step 4 - Run the tests.** *Test > Run All Tests* (Test Explorer) or `dotnet test`.
The tests create a temporary SQLite file per test, so they never touch your real data.

### Sample data (seeded by the migration)

| Patients | Diagnostic services (daily capacity) |
|---|---|
| P-0001 Maria Santos | Complete Blood Count (5) |
| P-0002 Juan Dela Cruz | Urinalysis (5) |
| P-0003 Ana Reyes | Chest X-Ray (3) |
| P-0004 Carlos Mendoza | ECG (**2**) |
| P-0005 Liza Ramirez | |

Capacities are small on purpose: two ECG bookings fill a day, which makes "fully booked" easy to demonstrate.

## 3. Using the application

**New Booking tab**
1. Pick a patient and a date. The list on the right shows each service's remaining capacity **for that date**, read from the database.
2. Tick one to three services and press **Confirm booking**.
3. A green message confirms the booking; a red message explains why it was rejected. A rejected request records nothing.

**Confirmed Bookings tab** - a list of all bookings; select one to see the patient, date, and every service in it.

## 4. Architecture

```
CareFlow.Desktop  (Avalonia Views + ViewModels, composition root)
        |                         |
        v                         v
CareFlow.Application  <------ CareFlow.Infrastructure  (EF Core, SQLite, repositories, migrations)
        |                         |
        +----------> CareFlow.Domain <----------+
```

| Project | Responsibility |
|---|---|
| **Domain** | Entities (`Patient`, `DiagnosticService`, `Booking`, `BookingItem`) and the pure business rules (`BookingRules`). No framework dependencies. |
| **Application** | Use cases (`BookingService`, `AvailabilityService`, `BookingQueryService`), the repository / unit-of-work interfaces, and **the transaction boundary**. |
| **Infrastructure** | `CareFlowDbContext`, entity configurations, seed data, migrations, EF Core repositories, `EfUnitOfWork`. |
| **Desktop** | XAML Views and ViewModels. They call application services only - no SQL, no `DbContext`, no EF Core configuration. |
| **Tests** | xunit tests for the rules and the acceptance scenarios, run against a real SQLite file. |

Dependency injection is wired in one place: `App.axaml.cs` (`ConfigureServices`).

### Where each business rule is enforced

| Rule | Enforced in |
|---|---|
| BR-01 patient exists | `BookingService` (patient lookup inside the transaction) + foreign key `Bookings.PatientId` |
| BR-02 one to three distinct services | `BookingRules.ValidateRequest` (also re-checked in the `Booking` constructor) |
| BR-03 date not in the past | `BookingRules.ValidateRequest`, using an injected `TimeProvider` (local date) |
| BR-04 / BR-05 one unit per service, never above capacity | `BookingRules.HasCapacity`, evaluated by `BookingService` against persisted counts |
| BR-06 no repeated service | `BookingRules.ValidateRequest` + composite primary key `(BookingId, DiagnosticServiceId)` |
| BR-07 commit together or not at all | One transaction opened and committed by `BookingService` through `IUnitOfWork` |
| BR-08 recheck at confirmation | `BookingService` re-reads the booked counts **inside the transaction**, ignoring what the screen showed |
| BR-09 persistence | SQLite file + EF Core migrations |
| BR-10 understandable feedback | `BookingResult.Message` is shown in the UI; failures are never presented as success |

### Transaction strategy (BR-07, BR-08)

`BookingService.CreateBookingAsync` runs these steps:

1. Validate what needs no database (BR-02, BR-03, BR-06). Nothing is opened or written yet.
2. `BeginTransactionAsync()`.
3. Check the patient and services exist, then **recount the booked units per service for the chosen date**.
4. If any selected service has no free unit, `RollbackAsync()` and reject the **entire** request.
5. Otherwise add the booking and all its items, `SaveChangesAsync()`, then `CommitAsync()`.
6. Any exception after step 2 triggers a rollback and the user sees a "nothing was recorded" message.

The booking header and its items are therefore written together or not at all, and capacity can only be consumed
by a committed booking. SQLite allows one writer at a time, so the check and the insert are not interleaved with
another writer's commit. Advanced distributed concurrency is outside this task's scope.

## 5. Project layout

```
CareFlow.sln
README.md
docs/relational-design.md        Entity diagram, keys, constraints
docs/verification-checklist.md   Acceptance scenarios and how each was checked
src/CareFlow.Domain/
src/CareFlow.Application/        Common (DTOs), Interfaces, Services
src/CareFlow.Infrastructure/     Persistence (DbContext, Configurations, SeedData), Repositories, Migrations
src/CareFlow.Desktop/            Views, ViewModels, App.axaml(.cs)
tests/CareFlow.Tests/
```

## 6. Acknowledgement of AI-assisted work

`<TODO: edit this paragraph so it is true for your team before submitting.>`

The initial source code, tests, and documentation for this project were drafted with **Claude (Anthropic's AI
assistant)** at the team's request, using the team's earlier Laboratory Activity solutions (Avalonia/MVVM/EF Core
structure) as a starting point. The team then `<built, ran, and tested the application; generated the migration;
and verified the acceptance scenarios as recorded in docs/verification-checklist.md>`. Both team members are
responsible for the submitted work and can explain it.

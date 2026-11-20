# CareFlow - Relational Design

SQLite database managed by EF Core migrations. Tables are created from the model in
`CareFlow.Infrastructure/Persistence`.

## Entity relationship diagram

```mermaid
erDiagram
    Patients ||--o{ Bookings : "has"
    Bookings ||--|{ BookingItems : "contains (1 to 3)"
    DiagnosticServices ||--o{ BookingItems : "is requested in"

    Patients {
        int Id PK
        text PatientNumber UK "max 20"
        text FullName "max 120"
    }
    DiagnosticServices {
        int Id PK
        text Name UK "max 100"
        int DailyCapacity "CHECK > 0"
    }
    Bookings {
        int Id PK
        int PatientId FK
        text BookingDate "date (yyyy-MM-dd)"
        text CreatedAtUtc "UTC timestamp"
    }
    BookingItems {
        int BookingId PK, FK
        int DiagnosticServiceId PK, FK
    }
```

Plain-text version (for viewers that do not render Mermaid):

```
Patients (Id PK, PatientNumber UK, FullName)
     1
     |
     | has                           DiagnosticServices (Id PK, Name UK, DailyCapacity)
     *                                      1
Bookings (Id PK, PatientId FK,              |
          BookingDate, CreatedAtUtc)        | is requested in
     1                                      *
     |  contains               BookingItems (BookingId PK/FK, DiagnosticServiceId PK/FK)
     +------------------------------------> *
```

## Tables, keys, and constraints

| Table | Primary key | Foreign keys | Other constraints / indexes |
|---|---|---|---|
| `Patients` | `Id` | - | `PatientNumber` unique, required (max 20); `FullName` required (max 120) |
| `DiagnosticServices` | `Id` | - | `Name` unique, required (max 100); `CHECK ("DailyCapacity" > 0)` |
| `Bookings` | `Id` (auto-increment) | `PatientId` -> `Patients.Id` (**restrict** delete) | index on `BookingDate` (availability per date); index on `PatientId` |
| `BookingItems` | composite `(BookingId, DiagnosticServiceId)` | `BookingId` -> `Bookings.Id` (**cascade**); `DiagnosticServiceId` -> `DiagnosticServices.Id` (**restrict**) | index on `DiagnosticServiceId` (capacity count) |

## Design decisions

- **One booking, many items.** A booking is the header (patient + date); each selected service is one row in
  `BookingItems`. This models "one booking with one to three services" without repeating patient or date information.
- **Composite primary key on `BookingItems`.** The same service cannot appear twice in one booking, so BR-06 is
  guaranteed by the database as well as by the application.
- **No stored "remaining capacity" column.** Remaining capacity = `DailyCapacity` - the number of `BookingItems`
  whose booking is on that date and that service. Deriving it avoids a counter that could drift out of sync with the
  real bookings, and it is exactly what is recounted inside the transaction (BR-08).
- **Restrict deletes toward reference data**, cascade from booking to its items (items have no meaning without their booking).
- **Seed data** (5 patients, 4 services) is part of the first migration, so a fresh database is usable immediately.

## Capacity query (used for display and re-checked at confirmation)

```sql
SELECT bi."DiagnosticServiceId", COUNT(*) AS Booked
FROM "BookingItems" AS bi
JOIN "Bookings" AS b ON b."Id" = bi."BookingId"
WHERE b."BookingDate" = '2026-11-21'
GROUP BY bi."DiagnosticServiceId";
```

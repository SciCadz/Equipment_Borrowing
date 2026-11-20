# CareFlow - Verification Checklist

Fill in the **Result** column after running each check. Mark anything not verified as *Incomplete*.
Row counts in the automated tests are read with plain SQL against the SQLite file, so they check what is
actually persisted, not just what the application reports.

Run the automated tests: *Test > Run All Tests* in Visual Studio, or `dotnet test`.

| ID | Scenario | Automated check (tests/CareFlow.Tests) | Manual check in the app | Result / date / initials |
|---|---|---|---|---|
| AC-01 | Remaining capacity for a selected date | `AC01_Availability_IsCalculatedFromPersistedBookings` | New Booking tab: change the date; capacities change only for dates that have bookings | |
| AC-02 | Multi-service booking is recorded | `AC02_MultiServiceBooking_RecordsOneBookingWithEverySelectedService` | Tick 3 services, confirm; open *Confirmed Bookings* and check all 3 are listed | |
| AC-03 | Full service / invalid data rejected, nothing recorded | `AC03_FullyBookedService_RejectsTheWholeRequest`, `AC03_UnknownPatient_IsRejectedWithoutRecords`, `AC03_InvalidRequests_AreRejectedWithoutRecords`, `BookingRulesTests` | Book ECG twice for one date, then try CBC + Urinalysis + ECG: it is refused and CBC/Urinalysis counts do not change. Also try 0 services, a past date, no patient | |
| AC-04 | Stale availability is revalidated | `AC04_StaleAvailability_IsRevalidatedAtConfirmation` | Start two instances of the app on the same database. In A and B load the same date with 1 ECG slot left. Book it in B, then confirm in A: A is refused and its list refreshes | |
| AC-05 | Database failure leaves no partial booking | `AC05_DatabaseFailureMidWrite_LeavesNoPartialBooking` (forces a failure while the booking items are inserted, after the booking row was written; checks both tables are empty and the DB is still usable) | Source evidence: `BookingService.CreateBookingAsync` (transaction boundary) and `EfUnitOfWork` | **Passed** 2026-11-20 · `<initials>` · `dotnet test --filter AC05_DatabaseFailureMidWrite_LeavesNoPartialBooking` → total 1, failed 0, succeeded 1, 2.4 s. Test evidence only; AC-05 is not exercised through the UI. |
| AC-06 | Bookings survive a restart | `AC06_ConfirmedBookings_SurviveARestart` | Confirm a booking, close the app completely, start it again: the booking and its services are still listed | |
| BR-03 | Today is allowed, yesterday is not | `BR03_BookingForToday_IsAccepted`, `BookingRulesTests` | - | |
| BR-01 (DB) | Foreign key blocks a booking for an unknown patient | `Database_RejectsABookingForAnUnknownPatient` | - | |

## Notes

- The seed data makes AC-03 / AC-04 quick to reproduce: ECG has a daily capacity of 2.
- AC-04 only needs a controlled stale-availability scenario (two app instances, or the automated test); no concurrent-user simulation is required.
- Verified so far: **AC-05** (automated test, 2026-11-20).
- Still to verify: **AC-01, AC-02, AC-03, AC-04, AC-06** in the running application, plus the whole automated
  suite (`dotnet test`, 18 test methods / 21 cases) so the remaining rows can cite their test names.

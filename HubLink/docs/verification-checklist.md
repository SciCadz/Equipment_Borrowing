# HubLink — Verification Checklist

Recorded on **22 November 2026** against the instructor-provided local service
(`http://127.0.0.1:5080`), using the real fixture data. Every result below comes from an executed
test run or an inspected output file, not from a screenshot.

- Full suite: `dotnet test` → **36 passed, 0 failed** (about 4 s). The run is saved in
  [test-run.txt](test-run.txt).
- Integration tests require `Start-HubLink.cmd` to be running; they fail with an explanatory message
  if it is not.
- The 9 integration tests speak HTTP to `127.0.0.1:5080`; the remaining 27 use a fake client so the
  expected values are exact.

| ID | Scenario | How it was verified | Evidence | Result |
|---|---|---|---|---|
| AC-01 | Retrieve shipments for the configured branch | Real HTTP GET to `/api/shipments?branchCode=BR-001`; asserted 5 shipments, unique tracking numbers, every field populated, known status values. Also checked `BR-002` (2) and `BR-003` (1) return their own records only. | `ApiIntegrationTests.AC01_Retrieves_The_Branch_Shipments_Over_Http`, `AC01_Other_Branches_Return_Their_Own_Records` | **Passed** |
| AC-02 | Status filters and the All option | Filtered the retrieved set to InTransit (2 rows), Pending (1), then All (5); asserted each row matches the selected status and that no additional HTTP request occurs while filtering. | `ViewModelTests.AC02_Filter_Shows_Only_Matching_Rows_And_All_Restores_Them`, `AC02_Filtering_Does_Not_Cost_Another_Http_Request`, `AC02_FilterOptions_Include_All_And_The_Four_Statuses` | **Passed** |
| AC-03 | Operational summary | Counts asserted against the retrieved set: total 5, Pending 1, InTransit 2, Delivered 1, Exception 1. Also asserted the summary still describes all 5 while an Exception filter shows a single row. | `ViewModelTests.AC03_Summary_Counts_Match_The_Retrieved_Records`, `AC03_Summary_Describes_All_Retrieved_Shipments_While_A_Filter_Is_Active` | **Passed** |
| AC-04 | Refresh, responsiveness, loading state | Started a refresh against a 150 ms client, asserted `IsBusy` was already true and commands disabled before the await completed, then false with data refreshed afterwards. Asserted a second overlapping refresh is ignored (1 HTTP call, not 2). | `ViewModelTests.AC04_Refresh_Reports_Busy_Then_Completes_And_Updates_The_Data`, `AC04_Overlapping_Refresh_Is_Ignored_While_One_Is_In_Progress` | **Passed** |
| AC-05 | Unavailable service, timeout, unsuccessful HTTP status | Four live failures: HTTP 500 (`mode=server-error`), HTTP 400 (`mode=bad-request`), connection refused on an unused port, and a 2 s timeout against `mode=delay`. Each maps to its own failure kind and message; the view model shows the error, keeps no new data, and does not report success. A failed refresh after a success keeps the old rows but sets the "previously loaded" flag. | `ApiIntegrationTests.AC05_*` (4 tests), `ViewModelTests.AC05_Http_Error_Is_Shown_And_Not_Treated_As_Success`, `AC05_A_Failed_Refresh_Keeps_Previous_Rows_Only_When_Flagged_As_Previous` | **Passed** |
| AC-06 | Empty and invalid responses | `mode=empty` returns HTTP 200 with no shipments and is treated as a successful empty result (no error, "no shipments" message, empty-state UI). `mode=invalid-json` (truncated body) produces an unreadable-response error and displays nothing. A malformed branch (`br-001`) is rejected by the service with HTTP 400 and its own message. | `ApiIntegrationTests.AC06_*` (3 tests), `ViewModelTests.AC06_Empty_Result_Is_Not_Shown_As_An_Error`, `AC06_Invalid_Response_Is_Shown_As_An_Error` | **Passed** |
| AC-07 | Export under an active filter | Exported with the InTransit filter: file contained the 5-column header plus exactly 2 rows, all InTransit. Real-data export escapes the fixture's `Butuan, Agusan del Norte` and `Depot "North"` values correctly. Additional unit tests cover quoting, CRLF endings, ISO 8601 UTC formatting and empty-list export. | `ViewModelTests.AC07_Export_Writes_Only_The_Displayed_Rows`, `AC07_Export_From_Real_Data_Escapes_Commas_And_Quotes`, `CsvExportTests` (12 cases), [sample-export.csv](sample-export.csv) | **Passed** |
| AC-08 | Export that cannot be completed | Export folder set to a non-existent drive (`Z:\…`) → failure reported ("could not be written"), no path recorded as a success. Export with nothing displayed (valid empty result) → "no shipments to export" message and no file created. | `ViewModelTests.AC08_Export_To_An_Unwritable_Folder_Reports_Failure`, `AC08_Export_With_Nothing_Displayed_Does_Not_Create_A_File` | **Passed** |

## Operational rules

| Rule | Where it is enforced |
|---|---|
| OR-01 actual HTTP request | `HubLinkClient.GetShipmentsAsync` is the only data source; no fixture or hard-coded list exists in the application |
| OR-02 configured branch | `HubLinkOptions.BranchCode` → `branchCode` query parameter |
| OR-03 JSON → application data | `Shipment`/`ShipmentResponse` deserialization inside `HubLinkClient` |
| OR-04 filters and summary accuracy | `ShipmentFilter`, `ShipmentSummary.From`, asserted in AC-02/AC-03 tests |
| OR-05 no false success | `HubLinkFailure` kinds; `MainWindowViewModel.IsError`; no rows are added on failure |
| OR-06 no blocking UI | every call is `async`/`await`; no `.Result` or `.Wait()` in the application path |
| OR-07 empty ≠ failure | `mode=empty` returns 200/empty list → `IsEmptyResult`, not `IsError` |
| OR-08 export = displayed rows | `ExportAsync` passes `Shipments` (the filtered collection) to the exporter |
| OR-09 valid CSV | `ShipmentCsvExporter` — fixed header order, RFC 4180 quoting, CRLF |
| OR-10 understandable feedback | success message with full path; failure message naming the folder or the service error |

## Sample export

[docs/sample-export.csv](sample-export.csv) was produced by the application itself against the live
service:

```powershell
HubLink.Desktop.exe --export "docs\sample-export.csv" --status All
```

It contains the header plus all 5 BR-001 shipments, including the escaped
`"Butuan, Agusan del Norte"` / `"Depot ""North"""` row.

## Not verified / known gaps

- **No screenshot is shipped.** The window was observed running on this machine: it displays the
  retrieved BR-001 rows, the summary counts (5 / 1 / 2 / 1 / 1), the status filter and the export
  button. A screenshot could not be captured without also photographing the rest of the desktop, so
  add one with `Win+Shift+S` while the application is open if the submission needs a visual.
- **High-DPI cosmetic limitation.** This display runs at 125% scaling (1920×1080), and Avalonia
  11.1 opens the window 980 units wide while laying the content out for a 1.25× larger surface, so
  the right-most summary card is clipped until the window is widened or maximised. The shipment
  list, filter, summary values and export all remain usable. Behaviour is unaffected; this is
  cosmetic and does not occur at 100% scaling.
- **UI responsiveness** is established by construction (async/await, `IsBusy`, no blocking calls)
  and by the asserted loading state, not by measuring frame timing on this machine.
- Scenarios were verified on this machine against the local service; the instructor's LAN host was
  not available to test.

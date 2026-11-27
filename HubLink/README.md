# HubLink — Regional Logistics Data Exchange

ITSD81 Performance Task 5. A desktop client that reads shipment information from the
instructor-provided HubLink REST service, filters and summarises it for one branch, and exports the
displayed records to CSV.

HubLink is read-only by design: it retrieves shipments, never creates or modifies them, and keeps no
local database.

---

## 1. Requirements

| Tool | Version |
|---|---|
| .NET SDK | 8.0 or newer (projects target `net8.0`) |
| Windows | x64, to run the supplied local service |

The Avalonia and MVVM packages are restored by NuGet on first build.

## 2. Start the service

1. Extract `HubLink-PT5-Local-Server-Windows-x64.zip` to a normal folder.
2. Double-click **Start-HubLink.cmd** and leave its window open. It listens on `http://127.0.0.1:5080`.
   If port 5080 is busy, use **Start-HubLink-5081.cmd** and change the address in step 3 to port 5081.
3. Confirm it is running by opening
   <http://127.0.0.1:5080/api/shipments?branchCode=BR-001> — you should see five shipments.

The fixtures: `BR-001` has 5 shipments (1 Pending, 2 InTransit, 1 Delivered, 1 Exception), `BR-002`
has 2, `BR-003` has 1, and `BR-999` is a valid branch with no records.

## 3. Configure the service address and branch

Settings live in [src/HubLink.Desktop/appsettings.json](src/HubLink.Desktop/appsettings.json) — no
code change is needed:

```json
{
  "HubLink": {
    "BaseAddress": "http://127.0.0.1:5080",
    "BranchCode": "BR-001",
    "EndpointPath": "/api/shipments",
    "TestMode": null,
    "TimeoutSeconds": 10,
    "ExportFolder": null
  }
}
```

| Setting | Meaning |
|---|---|
| `BaseAddress` | Where the service runs. Use the instructor's host and port for a LAN service. |
| `BranchCode` | Branch asked about, e.g. `BR-001`. Sent as `branchCode`. |
| `EndpointPath` | `/api/shipments` normally; `/api/test/shipments` to use the controlled test endpoint. |
| `TestMode` | Test endpoint mode: `normal`, `empty`, `bad-request`, `server-error`, `invalid-json`, `delay`. `null` adds no `mode` parameter. |
| `TimeoutSeconds` | Request timeout. Set it below 10 to exercise the `delay` mode. |
| `ExportFolder` | Where CSV files are written. `null` means `%USERPROFILE%\Documents\HubLink`. |

Each setting can also be overridden without touching the file:

```powershell
$env:HUBLINK_BASE_URL = "http://192.168.1.20:5080"
$env:HUBLINK_BRANCH_CODE = "BR-002"
$env:HUBLINK_ENDPOINT_PATH = "/api/test/shipments"
$env:HUBLINK_TEST_MODE = "server-error"
$env:HUBLINK_TIMEOUT_SECONDS = "3"
$env:HUBLINK_EXPORT_FOLDER = "C:\Reports"
```

or per launch: `--base-url http://127.0.0.1:5081 --branch BR-002 --mode server-error --timeout 3`.

## 4. Run the application

```powershell
dotnet run --project src/HubLink.Desktop
```

or start `src\HubLink.Desktop\bin\Debug\net8.0\HubLink.Desktop.exe` after a build.

**Using it**

1. On start, HubLink retrieves the branch's shipments asynchronously and shows a progress bar while
   the request is in flight.
2. **Status** filters the list without another request; **All** restores every retrieved shipment.
3. The five summary cards always describe *all* retrieved shipments, not the filtered view.
4. **Export CSV** writes the currently displayed rows to the export folder and reports the full path.
5. **Refresh** retrieves again. If it fails, the error is shown and any rows still on screen are
   labelled as previously loaded by an amber banner.

## 5. Verify

With the service running:

```powershell
dotnet test
```

36 tests: 27 exercise filtering, summary, refresh state and CSV export without a network; 9 make
real HTTP requests, including HTTP 500, HTTP 400, connection refused, a 2-second timeout, an empty
result and a truncated JSON body. See [docs/verification-checklist.md](docs/verification-checklist.md)
for which acceptance scenario each test covers and the exact commands used.

To watch a failure in the UI, set `EndpointPath` to `/api/test/shipments` and `TestMode` to
`server-error` (or `invalid-json`, `empty`, `delay`), then press Refresh. Restore
`EndpointPath` to `/api/shipments` and `TestMode` to `null` afterwards.

## 6. CSV export

Files are written as `hublink-export-yyyyMMdd-HHmmss.csv` with a header row and one row per displayed
shipment:

```csv
TrackingNumber,Origin,Destination,Status,LastUpdatedUtc
HUB-1001,Cagayan de Oro,Valencia,InTransit,2026-11-10T08:30:00Z
HUB-1004,"Butuan, Agusan del Norte","Depot ""North""",Exception,2026-11-07T09:00:00Z
```

Values containing a comma, a quotation mark, a line break, or surrounding spaces are quoted and inner
quotation marks are doubled, per RFC 4180. Timestamps are ISO 8601 UTC, exactly as the service
supplies them. A sample produced by the application from the live service is at
[docs/sample-export.csv](docs/sample-export.csv).

The same export can be produced without opening a window, which is how that sample was generated:

```powershell
HubLink.Desktop.exe --export "C:\Reports\branch.csv" --status InTransit
```

## 7. Project layout

```
HubLink.sln
src/HubLink.Core/          Models, HubLinkClient (HttpClient + JSON), options loader, CSV exporter
src/HubLink.Desktop/       Avalonia views, view models, appsettings.json, composition root
tests/HubLink.Tests/       CSV rules, view-model behaviour, live HTTP integration tests
docs/                      verification checklist, sample export
```

`HubLink.Core` has no Avalonia reference: HTTP, JSON interpretation and CSV formatting are testable
without a UI. Views and view models never see an `HttpClient`, a status code, or a JSON document.

## 8. Notes and limitations

- Read-only: no shipment creation, editing, deletion or synchronisation (out of scope).
- No local database and no EF Core, as the task allows.
- The service must be running; otherwise HubLink reports that it could not reach the address.
- Errors are surfaced, never swallowed: a failed refresh is never reported as a successful one, and
  an empty success is never reported as a failure.
- `--export` is an automation convenience for demonstrating the export path; the graded behaviour is
  the Export button in the window.
- On a display scaled above 100% (for example 125%), Avalonia 11.1 opens the window narrower than the
  layout expects, so the right-most summary card is cut off until you widen or maximise the window.
  The list, filter and export are unaffected; at 100% scaling the window opens correctly.

**Team members:** `Enot, Charles Matthew M.` and `Cadigal, Sciro Elric A.`

**AI acknowledgement:** `<"The initial implementation was drafted with
an AI assistant at the team's request; the team reviewed, built, tested and verified it.">`

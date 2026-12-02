# HubLink — Shipment Monitor

HubLink is a read-only desktop application for retrieving shipment information from the instructor-provided REST API, filtering and summarizing shipments, and exporting the displayed records to CSV.

## Requirements

- Windows x64 for the supplied local test service
- .NET 8 SDK or newer

## Start the test API

Use the local API package supplied by your instructor. Extract the complete ZIP to a normal folder, then run `Start-HubLink.cmd` from that folder and leave its window open while using the app. Keep `HubLink-Service` beside the start script. If the package is already extracted in `_server`, run `_server\Start-HubLink.cmd`. The service listens at `http://127.0.0.1:5080`.

If port 5080 is unavailable, use `Start-HubLink-5081.cmd` from the extracted package and update the app's address to port 5081.

You can check the service by opening `http://127.0.0.1:5080/api/shipments?branchCode=BR-001` in a browser. The normal test data contains five shipments for `BR-001`.

## Configure the API address and branch

Edit `src/HubLink.Desktop/appsettings.json`:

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

- `BaseAddress` is the API server address. Use the address provided by your instructor if it differs.
- `BranchCode` selects which branch's shipments to retrieve.
- `EndpointPath` should normally remain `/api/shipments`. Controlled test scenarios use `/api/test/shipments` and a test mode; use the API reference supplied by your instructor for available test modes.
- `ExportFolder` can specify where CSV files are saved. When it is `null`, exports go to your Documents folder under `HubLink`.

## Restore, build, and run

Open PowerShell in the folder containing `HubLink.sln`, then run:

```powershell
dotnet restore .\HubLink.sln
dotnet build .\HubLink.sln
dotnet run --project .\src\HubLink.Desktop
```

The app retrieves shipments when it opens. Use **Refresh** to retrieve them again, **Status** to filter the list, and **Export CSV** to save the currently displayed shipments.

## Verify the application

Keep the local API service running, open PowerShell in the solution folder, and run:

```powershell
dotnet test .\HubLink.sln
```

The integration tests make real HTTP requests to the local service. The recorded results and acceptance-scenario checklist are in `docs/test-run.txt` and `docs/verification-checklist.md`. A sample CSV export is in `docs/sample-export.csv`.

For manual checks of service failures and invalid responses, use the controlled test modes documented in the API reference supplied by your instructor.

## Team members

- Enot, Charles Matthew M.
- Cadigal, Sciro Elric A.

## AI assistance

The initial implementation was drafted with AI assistance at the team's request. The team reviewed, built, and verified the project and is responsible for the submitted work.

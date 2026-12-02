using HubLink.Core;

namespace HubLink.Tests;

/// <summary>
/// Shared helpers. The integration tests talk to the real instructor-provided service; start
/// Start-HubLink.cmd first. Override the address with HUBLINK_BASE_URL if the service runs on
/// another port (for example 5081).
/// </summary>
internal static class TestConfig
{
    public static string BaseAddress =>
        Environment.GetEnvironmentVariable("HUBLINK_BASE_URL") ?? "http://127.0.0.1:5080";

    public static HubLinkOptions Options(int timeoutSeconds = 10, string? mode = null) => new()
    {
        BaseAddress = BaseAddress,
        BranchCode = "BR-001",
        EndpointPath = mode is null ? "/api/shipments" : "/api/test/shipments",
        TestMode = mode,
        TimeoutSeconds = timeoutSeconds,
        ExportFolder = Path.Combine(Path.GetTempPath(), "hublink-tests-" + Guid.NewGuid().ToString("N"))
    };

    public static HubLinkClient Client(int timeoutSeconds = 10, string? mode = null) =>
        new(Options(timeoutSeconds, mode));
}

/// <summary>A client that returns a prepared response (or throws) and counts calls.</summary>
internal sealed class FakeClient : IHubLinkClient
{
    private readonly Func<CancellationToken, Task<ShipmentResponse>> _handler;

    public FakeClient(ShipmentResponse response) : this(_ => Task.FromResult(response))
    {
    }

    public FakeClient(Func<CancellationToken, Task<ShipmentResponse>> handler) => _handler = handler;

    /// <summary>A client whose request always fails with the given exception.</summary>
    public static FakeClient Throws(HubLinkException exception) =>
        new(_ => Task.FromException<ShipmentResponse>(exception));

    public int Calls { get; private set; }

    public async Task<ShipmentResponse> GetShipmentsAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return await _handler(cancellationToken);
    }
}

internal static class SampleData
{
    /// <summary>The same shape and status mix as the BR-001 fixture.</summary>
    public static ShipmentResponse Branch001() => new()
    {
        BranchCode = "BR-001",
        Shipments = new List<Shipment>
        {
            Make("HUB-1001", "Cagayan de Oro", "Valencia", ShipmentStatuses.InTransit, "2026-11-10T08:30:00Z"),
            Make("HUB-1002", "Iligan", "Malaybalay", ShipmentStatuses.Pending, "2026-11-09T13:15:00Z"),
            Make("HUB-1003", "Valencia", "Cagayan de Oro", ShipmentStatuses.Delivered, "2026-11-08T06:45:00Z"),
            Make("HUB-1004", "Butuan, Agusan del Norte", "Depot \"North\"", ShipmentStatuses.Exception, "2026-11-07T09:00:00Z"),
            Make("HUB-1005", "Manolo Fortich", "Valencia", ShipmentStatuses.InTransit, "2026-11-06T12:00:00Z")
        }
    };

    public static Shipment Make(string tracking, string origin, string destination, string status, string updatedUtc) => new()
    {
        TrackingNumber = tracking,
        BranchCode = "BR-001",
        Origin = origin,
        Destination = destination,
        Status = status,
        LastUpdatedUtc = DateTimeOffset.Parse(updatedUtc)
    };
}

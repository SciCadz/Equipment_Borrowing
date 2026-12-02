using System.Text.Json.Serialization;

namespace HubLink.Core;

/// <summary>One shipment as returned by the central provider. Read-only: HubLink never modifies records.</summary>
public sealed class Shipment
{
    [JsonPropertyName("trackingNumber")]
    public string TrackingNumber { get; init; } = string.Empty;

    [JsonPropertyName("branchCode")]
    public string BranchCode { get; init; } = string.Empty;

    [JsonPropertyName("origin")]
    public string Origin { get; init; } = string.Empty;

    [JsonPropertyName("destination")]
    public string Destination { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("lastUpdatedUtc")]
    public DateTimeOffset LastUpdatedUtc { get; init; }

    public DateTimeOffset LastUpdatedLocal => LastUpdatedUtc.ToLocalTime();
}

/// <summary>The envelope returned by both endpoints.</summary>
public sealed class ShipmentResponse
{
    [JsonPropertyName("branchCode")]
    public string BranchCode { get; init; } = string.Empty;

    [JsonPropertyName("shipments")]
    public List<Shipment> Shipments { get; init; } = new();
}

/// <summary>Status values defined by the provider's data contract.</summary>
public static class ShipmentStatuses
{
    public const string Pending = "Pending";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";
    public const string Exception = "Exception";

    /// <summary>The "no filter" option used by the interface.</summary>
    public const string All = "All";

    public static readonly IReadOnlyList<string> FilterOptions = new[]
    {
        All, Pending, InTransit, Delivered, Exception
    };
}

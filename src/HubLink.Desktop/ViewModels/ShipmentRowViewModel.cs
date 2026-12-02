using Avalonia.Media;
using HubLink.Core;

namespace HubLink.Desktop.ViewModels;

/// <summary>
/// One row in the shipment list. It exposes exactly the five columns the task requires plus a
/// colour hint for the status, and it never performs I/O.
/// </summary>
public sealed class ShipmentRowViewModel
{
    public ShipmentRowViewModel(Shipment shipment)
    {
        Shipment = shipment;
    }

    public Shipment Shipment { get; }

    public string TrackingNumber => Shipment.TrackingNumber;
    public string Origin => Shipment.Origin;
    public string Destination => Shipment.Destination;
    public string Status => Shipment.Status;

    /// <summary>Local time, so operations staff read the timestamp in their own zone.</summary>
    public string LastUpdatedText => Shipment.LastUpdatedLocal.ToString("dd MMM yyyy, HH:mm");

    public string LastUpdatedTooltip => Shipment.LastUpdatedUtc.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'") + " (UTC)";

    public IBrush StatusBrush => Shipment.Status switch
    {
        ShipmentStatuses.Pending => new SolidColorBrush(Color.Parse("#B26A00")),
        ShipmentStatuses.InTransit => new SolidColorBrush(Color.Parse("#1B5FB0")),
        ShipmentStatuses.Delivered => new SolidColorBrush(Color.Parse("#2E7D4F")),
        ShipmentStatuses.Exception => new SolidColorBrush(Color.Parse("#B3261E")),
        _ => new SolidColorBrush(Color.Parse("#4A4A4A"))
    };
}

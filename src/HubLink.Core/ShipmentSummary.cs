namespace HubLink.Core;

/// <summary>
/// Operational summary of the shipments retrieved for the branch. It is always computed from the
/// full retrieved set, never from the filtered list, and never from stored or entered totals.
/// </summary>
public sealed record ShipmentSummary(
    int Total,
    int Pending,
    int InTransit,
    int Delivered,
    int Exception)
{
    public static readonly ShipmentSummary Empty = new(0, 0, 0, 0, 0);

    public static ShipmentSummary From(IEnumerable<Shipment> shipments)
    {
        ArgumentNullException.ThrowIfNull(shipments);

        int total = 0, pending = 0, inTransit = 0, delivered = 0, exception = 0;

        foreach (var shipment in shipments)
        {
            total++;
            switch (shipment.Status)
            {
                case ShipmentStatuses.Pending:
                    pending++;
                    break;
                case ShipmentStatuses.InTransit:
                    inTransit++;
                    break;
                case ShipmentStatuses.Delivered:
                    delivered++;
                    break;
                case ShipmentStatuses.Exception:
                    exception++;
                    break;
                default:
                    // Unknown statuses still count towards the total; they simply have no bucket.
                    break;
            }
        }

        return new ShipmentSummary(total, pending, inTransit, delivered, exception);
    }
}

/// <summary>Applies the status filter to an already retrieved list. No HTTP request is involved.</summary>
public static class ShipmentFilter
{
    public static IReadOnlyList<Shipment> Apply(IEnumerable<Shipment> shipments, string? status)
    {
        ArgumentNullException.ThrowIfNull(shipments);

        if (string.IsNullOrWhiteSpace(status) ||
            string.Equals(status, ShipmentStatuses.All, StringComparison.OrdinalIgnoreCase))
        {
            return shipments.ToList();
        }

        return shipments
            .Where(s => string.Equals(s.Status, status, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}

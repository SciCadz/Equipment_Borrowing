using System.Globalization;
using System.Text;

namespace HubLink.Core;

/// <summary>
/// Writes shipment records as RFC 4180 style CSV: fixed column order, one header row, CRLF line
/// endings, and every value quoted when it contains a comma, a quotation mark, a line break, or
/// leading/trailing whitespace. The provider's fixture data deliberately includes a location with
/// both a comma and quotation marks, so this escaping is exercised by the real data.
/// </summary>
public static class ShipmentCsvExporter
{
    public static readonly IReadOnlyList<string> Columns = new[]
    {
        "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc"
    };

    public static string ToCsv(IEnumerable<Shipment> shipments)
    {
        ArgumentNullException.ThrowIfNull(shipments);

        var builder = new StringBuilder();
        builder.Append(string.Join(",", Columns)).Append("\r\n");

        foreach (var shipment in shipments)
        {
            builder
                .Append(Escape(shipment.TrackingNumber)).Append(',')
                .Append(Escape(shipment.Origin)).Append(',')
                .Append(Escape(shipment.Destination)).Append(',')
                .Append(Escape(shipment.Status)).Append(',')
                .Append(Escape(FormatUtc(shipment.LastUpdatedUtc)))
                .Append("\r\n");
        }

        return builder.ToString();
    }

    /// <summary>Formats a timestamp the way the provider sends it: ISO 8601, UTC, seconds precision.</summary>
    public static string FormatUtc(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    /// <summary>Quotes a value only when it needs it, doubling any embedded quotation marks.</summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var needsQuotes =
            value.Contains(',') ||
            value.Contains('"') ||
            value.Contains('\r') ||
            value.Contains('\n') ||
            value != value.Trim();

        if (!needsQuotes)
            return value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    public static string BuildFileName(DateTimeOffset now) =>
        $"hublink-export-{now:yyyyMMdd-HHmmss}.csv";

    /// <summary>
    /// Writes the CSV into <paramref name="folder"/> and returns the full path of the created file.
    /// Any I/O problem is reported as <see cref="HubLinkFailure.ExportFailed"/>.
    /// </summary>
    public static async Task<string> WriteAsync(
        string folder,
        IEnumerable<Shipment> shipments,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new HubLinkException(HubLinkFailure.ExportFailed, "No export folder is configured.");

        var path = Path.Combine(folder, BuildFileName(now));

        try
        {
            Directory.CreateDirectory(folder);
            var csv = ToCsv(shipments);
            await File.WriteAllTextAsync(path, csv, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new HubLinkException(
                HubLinkFailure.ExportFailed,
                $"The report could not be written to {folder}.",
                null,
                ex);
        }
    }
}

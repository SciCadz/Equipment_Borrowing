using HubLink.Core;
using Xunit;

namespace HubLink.Tests;

/// <summary>
/// Pure CSV rules. These do not touch the network: they pin the exact format the export must have
/// regardless of what the service returns.
/// </summary>
public class CsvExportTests
{
    private static Shipment Sample(string origin = "Iligan", string destination = "Valencia") => new()
    {
        TrackingNumber = "HUB-1002",
        BranchCode = "BR-001",
        Origin = origin,
        Destination = destination,
        Status = ShipmentStatuses.Pending,
        LastUpdatedUtc = new DateTimeOffset(2026, 11, 9, 13, 15, 0, TimeSpan.Zero)
    };

    [Fact]
    public void Header_Is_The_Five_Required_Columns_In_Order()
    {
        var csv = ShipmentCsvExporter.ToCsv(Array.Empty<Shipment>());
        Assert.Equal("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc", FirstLine(csv));
    }

    [Fact]
    public void Every_Row_Has_The_Five_Columns_In_Order()
    {
        var csv = ShipmentCsvExporter.ToCsv(new[] { Sample() });
        var rows = Rows(csv);

        Assert.Equal(2, rows.Length);
        Assert.Equal("HUB-1002,Iligan,Valencia,Pending,2026-11-09T13:15:00Z", rows[1]);
    }

    [Fact]
    public void Timestamp_Is_Written_As_Iso_8601_Utc()
    {
        var value = new DateTimeOffset(2026, 11, 10, 16, 30, 0, TimeSpan.FromHours(8));
        Assert.Equal("2026-11-10T08:30:00Z", ShipmentCsvExporter.FormatUtc(value));
    }

    [Theory]
    [InlineData("Iligan", "Iligan")]
    [InlineData("Butuan, Agusan del Norte", "\"Butuan, Agusan del Norte\"")]
    [InlineData("Depot \"North\"", "\"Depot \"\"North\"\"\"")]
    [InlineData("Line\r\nBreak", "\"Line\r\nBreak\"")]
    [InlineData("  padded  ", "\"  padded  \"")]
    [InlineData("", "")]
    public void Values_Are_Quoted_Only_When_Needed(string input, string expected) =>
        Assert.Equal(expected, ShipmentCsvExporter.Escape(input));

    [Fact]
    public void A_Row_With_A_Comma_And_A_Quote_Stays_One_Physical_Row()
    {
        var csv = ShipmentCsvExporter.ToCsv(new[]
        {
            Sample("Butuan, Agusan del Norte", "Depot \"North\"")
        });

        var rows = Rows(csv);
        Assert.Equal(2, rows.Length);
        Assert.Equal(
            "HUB-1002,\"Butuan, Agusan del Norte\",\"Depot \"\"North\"\"\",Pending,2026-11-09T13:15:00Z",
            rows[1]);
    }

    [Fact]
    public void Line_Endings_Are_CrLf_As_Rfc4180_Expects()
    {
        var csv = ShipmentCsvExporter.ToCsv(new[] { Sample() });
        Assert.Contains("\r\n", csv);
        Assert.DoesNotContain("\n", csv.Replace("\r\n", string.Empty));
    }

    [Fact]
    public void File_Name_Uses_A_Sortable_Utc_Timestamp()
    {
        var name = ShipmentCsvExporter.BuildFileName(new DateTimeOffset(2026, 11, 22, 18, 5, 9, TimeSpan.Zero));
        Assert.Equal("hublink-export-20261122-180509.csv", name);
    }

    private static string FirstLine(string csv) => csv.Split("\r\n")[0];

    private static string[] Rows(string csv) =>
        csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
}

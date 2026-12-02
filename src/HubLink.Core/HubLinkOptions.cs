namespace HubLink.Core;

/// <summary>
/// Everything the application needs to know about the external service. Bound from
/// appsettings.json and overridable by environment variables or command-line switches, so the
/// address and branch never have to be edited in code.
/// </summary>
public sealed class HubLinkOptions
{
    public string BaseAddress { get; set; } = "http://127.0.0.1:5080";

    /// <summary>Branch identifier sent as the <c>branchCode</c> query parameter, e.g. BR-001.</summary>
    public string BranchCode { get; set; } = "BR-001";

    /// <summary>Normal retrieval path. Swap to /api/test/shipments to use the controlled test endpoint.</summary>
    public string EndpointPath { get; set; } = "/api/shipments";

    /// <summary>
    /// Optional <c>mode</c> query value for the controlled test endpoint
    /// (normal, empty, bad-request, server-error, invalid-json, delay). Null means no mode parameter.
    /// </summary>
    public string? TestMode { get; set; }

    /// <summary>Per-request timeout. Keep it below 10 seconds to exercise the delay test mode.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>Folder the CSV export is written to. Created on demand.</summary>
    public string ExportFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "HubLink");

    /// <summary>Builds the complete request URI, including the branch and optional test mode.</summary>
    public Uri BuildRequestUri()
    {
        var normalizedBase = BaseAddress.EndsWith('/') ? BaseAddress : BaseAddress + "/";
        var baseUri = new Uri(normalizedBase, UriKind.Absolute);

        var path = EndpointPath.TrimStart('/');
        var query = "branchCode=" + Uri.EscapeDataString(BranchCode);

        if (!string.IsNullOrWhiteSpace(TestMode))
            query += "&mode=" + Uri.EscapeDataString(TestMode);

        return new Uri(baseUri, path + "?" + query);
    }

    public HubLinkOptions Clone() => (HubLinkOptions)MemberwiseClone();
}

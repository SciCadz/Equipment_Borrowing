namespace HubLink.Core;

/// <summary>Which kind of failure occurred, so the interface can explain it in plain language.</summary>
public enum HubLinkFailure
{
    /// <summary>The service could not be reached (no listener, DNS failure, network down).</summary>
    Unreachable,

    /// <summary>The request exceeded the configured timeout, or was cancelled.</summary>
    Timeout,

    /// <summary>The service answered with a non-success HTTP status.</summary>
    HttpError,

    /// <summary>The response body was not the expected shipment JSON.</summary>
    InvalidResponse,

    /// <summary>The response could not be written to, or the export file could not be created.</summary>
    ExportFailed,

    Configuration
}

/// <summary>
/// The single exception type the client throws. Everything the user sees about a failed request is
/// derived from <see cref="Kind"/>, <see cref="StatusCode"/> and <see cref="Message"/>.
/// </summary>
public sealed class HubLinkException : Exception
{
    public HubLinkException(HubLinkFailure kind, string message, int? statusCode = null, Exception? inner = null)
        : base(message, inner)
    {
        Kind = kind;
        StatusCode = statusCode;
    }

    public HubLinkFailure Kind { get; }

    public int? StatusCode { get; }
}

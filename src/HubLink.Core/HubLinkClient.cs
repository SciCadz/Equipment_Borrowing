using System.Net;
using System.Text.Json;

namespace HubLink.Core;

public interface IHubLinkClient
{
    /// <summary>Retrieves the shipments for the configured branch. Always performs a real HTTP request.</summary>
    Task<ShipmentResponse> GetShipmentsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// The only place that knows about HTTP and JSON. The interface layer never sees a status code,
/// a header, or a JSON document - it receives <see cref="ShipmentResponse"/> or a
/// <see cref="HubLinkException"/> with a user-readable message.
/// </summary>
public sealed class HubLinkClient : IHubLinkClient, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;
    private readonly HubLinkOptions _options;
    private readonly bool _ownsClient;

    public HubLinkClient(HubLinkOptions options, HttpClient? httpClient = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));

        if (httpClient is null)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds)) };
            _ownsClient = true;
        }
        else
        {
            _http = httpClient;
            _ownsClient = false;
        }
    }

    public async Task<ShipmentResponse> GetShipmentsAsync(CancellationToken cancellationToken = default)
    {
        var uri = _options.BuildRequestUri();

        HttpResponseMessage response;
        try
        {
            response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HubLinkException(
                HubLinkFailure.Timeout,
                $"The shipment service did not respond within {Math.Max(1, _options.TimeoutSeconds)} seconds.",
                null,
                ex);
        }
        catch (HttpRequestException ex)
        {
            throw new HubLinkException(
                HubLinkFailure.Unreachable,
                $"Could not reach the shipment service at {_options.BaseAddress}.",
                null,
                ex);
        }

        using (response)
        {
            string body;
            try
            {
                body = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new HubLinkException(
                    HubLinkFailure.Timeout,
                    "The shipment service stopped responding while the response was being read.",
                    null,
                    ex);
            }

            if (!response.IsSuccessStatusCode)
            {
                var detail = TryReadErrorMessage(body);
                var status = (int)response.StatusCode;
                var message = string.IsNullOrWhiteSpace(detail)
                    ? $"The shipment service returned HTTP {status} ({response.ReasonPhrase})."
                    : $"The shipment service returned HTTP {status}: {detail}";
                throw new HubLinkException(HubLinkFailure.HttpError, message, status);
            }

            ShipmentResponse? parsed;
            try
            {
                parsed = JsonSerializer.Deserialize<ShipmentResponse>(body, JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new HubLinkException(
                    HubLinkFailure.InvalidResponse,
                    "The response from the shipment service could not be read as shipment data.",
                    (int)response.StatusCode,
                    ex);
            }

            if (parsed is null || parsed.Shipments is null)
                throw new HubLinkException(
                    HubLinkFailure.InvalidResponse,
                    "The response from the shipment service did not contain a shipment list.",
                    (int)response.StatusCode);

            return parsed;
        }
    }

    /// <summary>Reads the service's {"error": "..."} body when it sends one.</summary>
    private static string? TryReadErrorMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.String)
            {
                return error.GetString();
            }
        }
        catch (JsonException)
        {
            // Not the documented error shape; fall back to the status line.
        }

        // A short non-JSON body can still be more useful than nothing.
        var trimmed = body.Trim();
        return trimmed.Length <= 200 ? trimmed : null;
    }

    public void Dispose()
    {
        if (_ownsClient)
            _http.Dispose();
    }
}

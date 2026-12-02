using System.Globalization;
using System.Text.Json;

namespace HubLink.Core;

/// <summary>
/// Loads the service settings from appsettings.json, then lets environment variables and
/// command-line switches override them. Nothing here is shipment logic: it only decides where the
/// application points and which branch it asks about.
/// </summary>
public static class HubLinkOptionsLoader
{
    public const string SectionName = "HubLink";

    public static HubLinkOptions Load(string baseDirectory, IReadOnlyList<string>? args = null)
    {
        var options = new HubLinkOptions();

        var configPath = Path.Combine(baseDirectory, "appsettings.json");
        if (File.Exists(configPath))
            ApplyJsonConfig(configPath, options);

        ApplyEnvironment(options);
        if (args is { Count: > 0 })
            ApplyArguments(args, options);

        return options;
    }

    private static void ApplyJsonConfig(string path, HubLinkOptions options)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);

            if (!document.RootElement.TryGetProperty(SectionName, out var section) ||
                section.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (TryString(section, nameof(HubLinkOptions.BaseAddress), out var baseAddress))
                options.BaseAddress = baseAddress;
            if (TryString(section, nameof(HubLinkOptions.BranchCode), out var branch))
                options.BranchCode = branch;
            if (TryString(section, nameof(HubLinkOptions.EndpointPath), out var endpoint))
                options.EndpointPath = endpoint;
            if (TryString(section, nameof(HubLinkOptions.ExportFolder), out var exportFolder))
                options.ExportFolder = exportFolder;

            if (section.TryGetProperty(nameof(HubLinkOptions.TestMode), out var mode))
                options.TestMode = mode.ValueKind == JsonValueKind.String ? mode.GetString() : null;

            if (section.TryGetProperty(nameof(HubLinkOptions.TimeoutSeconds), out var timeout) &&
                timeout.TryGetInt32(out var seconds) && seconds > 0)
            {
                options.TimeoutSeconds = seconds;
            }
        }
        catch (JsonException ex)
        {
            throw new HubLinkException(
                HubLinkFailure.Configuration,
                $"appsettings.json could not be read: {ex.Message}",
                null,
                ex);
        }
        catch (IOException ex)
        {
            throw new HubLinkException(
                HubLinkFailure.Configuration,
                $"appsettings.json could not be opened: {ex.Message}",
                null,
                ex);
        }
    }

    private static bool TryString(JsonElement section, string name, out string value)
    {
        if (section.TryGetProperty(name, out var element) &&
            element.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(element.GetString()))
        {
            value = element.GetString()!;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static void ApplyEnvironment(HubLinkOptions options)
    {
        options.BaseAddress = Read("HUBLINK_BASE_URL") ?? options.BaseAddress;
        options.BranchCode = Read("HUBLINK_BRANCH_CODE") ?? options.BranchCode;
        options.EndpointPath = Read("HUBLINK_ENDPOINT_PATH") ?? options.EndpointPath;
        options.ExportFolder = Read("HUBLINK_EXPORT_FOLDER") ?? options.ExportFolder;

        var mode = Environment.GetEnvironmentVariable("HUBLINK_TEST_MODE");
        if (mode is not null)
            options.TestMode = string.IsNullOrWhiteSpace(mode) ? null : mode;

        var timeout = Read("HUBLINK_TIMEOUT_SECONDS");
        if (timeout is not null && int.TryParse(timeout, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0)
            options.TimeoutSeconds = seconds;

        static string? Read(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    private static void ApplyArguments(IReadOnlyList<string> args, HubLinkOptions options)
    {
        for (var i = 0; i < args.Count; i++)
        {
            var name = args[i];
            var value = i + 1 < args.Count ? args[i + 1] : null;

            switch (name)
            {
                case "--base-url" when value is not null:
                    options.BaseAddress = value;
                    i++;
                    break;
                case "--branch" when value is not null:
                    options.BranchCode = value;
                    i++;
                    break;
                case "--endpoint" when value is not null:
                    options.EndpointPath = value;
                    i++;
                    break;
                case "--mode" when value is not null:
                    options.TestMode = value;
                    i++;
                    break;
                case "--timeout" when value is not null && int.TryParse(value, out var seconds) && seconds > 0:
                    options.TimeoutSeconds = seconds;
                    i++;
                    break;
                case "--export-folder" when value is not null:
                    options.ExportFolder = value;
                    i++;
                    break;
            }
        }
    }
}

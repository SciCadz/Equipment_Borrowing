using System.Text;
using Avalonia;
using HubLink.Core;
using HubLink.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace HubLink.Desktop;

internal static class Program
{
    /// <summary>Composition root, also used by <see cref="App"/>.</summary>
    public static IServiceProvider Services { get; private set; } = null!;
[STAThread]
    public static int Main(string[] args)
    {
        HubLinkOptions options;
        try
        {
            options = HubLinkOptionsLoader.Load(AppContext.BaseDirectory, args);
        }
        catch (HubLinkException ex)
        {
            return Fail(ex.Message);
        }

        // Automation hook: fetch and export without opening a window. The sample CSV in docs/ is
        // produced with this exact path, and it keeps the export testable without a mouse.
        if (Array.IndexOf(args, "--export") >= 0)
            return RunExport(options, args);

        Services = new ServiceCollection()
            .AddSingleton(options)
            .AddSingleton<IHubLinkClient>(_ => new HubLinkClient(options))
            .AddTransient<MainWindowViewModel>()
            .BuildServiceProvider();

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()

            .LogToTrace();

    private static int RunExport(HubLinkOptions options, string[] args)
    {
        var output = ValueAfter(args, "--export") ?? Path.Combine(options.ExportFolder, "hublink-export.csv");
        var status = ValueAfter(args, "--status") ?? ShipmentStatuses.All;

        try
        {
            using var client = new HubLinkClient(options);
            var response = client.GetShipmentsAsync().GetAwaiter().GetResult();
            var rows = ShipmentFilter.Apply(response.Shipments, status);

            var full = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, ShipmentCsvExporter.ToCsv(rows), new UTF8Encoding(false));
            return 0;
        }
        catch (Exception ex)
        {
            // A WinExe has no console, so the reason is written next to the requested file.
            try
            {
                File.WriteAllText(Path.GetFullPath(output) + ".error.txt", ex.ToString());
            }
            catch
            {
                // Nothing more we can do.
            }

            return 1;
        }
    }

    private static string? ValueAfter(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int Fail(string message)
    {
        try
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "hublink-startup-error.txt"), message);
        }
        catch
        {
            // Ignored: the exit code still reports the failure.
        }

        return 2;
    }
}

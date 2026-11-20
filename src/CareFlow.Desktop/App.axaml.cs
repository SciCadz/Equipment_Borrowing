using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CareFlow.Application.Services;
using CareFlow.Desktop.ViewModels;
using CareFlow.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CareFlow.Desktop;

// "Avalonia.Application" is written out in full because this solution also has a
// CareFlow.Application namespace, and the short name would resolve to that instead.
public partial class App : Avalonia.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                var services = new ServiceCollection();
                ConfigureServices(services);
                Services = services.BuildServiceProvider();

                // Apply EF Core migrations: creates the SQLite database + seed data on the first
                // run and keeps existing bookings afterwards.
                Services.InitializeCareFlowDatabase();

                desktop.MainWindow = new MainWindow
                {
                    DataContext = Services.GetRequiredService<MainWindowViewModel>()
                };
            }
            catch (Exception ex)
            {
                // A start-up problem (e.g. migrations not generated yet) is shown plainly
                // instead of crashing with a stack trace.
                desktop.MainWindow = new Window
                {
                    Title = "CareFlow - start-up problem",
                    Width = 640,
                    Height = 240,
                    Content = new TextBlock
                    {
                        Text = "CareFlow could not start:\n\n" + ex.Message,
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        Margin = new Thickness(24)
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// The single composition root: the only place that knows which concrete classes are wired
    /// to which interfaces. Everything else receives its dependencies through constructors.
    /// </summary>
    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddCareFlowPersistence(GetDatabasePath());

        services.AddSingleton(TimeProvider.System);   // the clock; tests replace it

        services.AddTransient<BookingService>();
        services.AddTransient<AvailabilityService>();
        services.AddTransient<BookingQueryService>();

        services.AddTransient<NewBookingViewModel>();
        services.AddTransient<BookingsViewModel>();
        services.AddTransient<MainWindowViewModel>();
    }

    /// <summary>
    /// The database lives in the user's local application-data folder (not in bin/), so
    /// rebuilding never deletes bookings. Set CAREFLOW_DB_PATH to use a different file.
    /// </summary>
    private static string GetDatabasePath()
    {
        var overridePath = Environment.GetEnvironmentVariable("CAREFLOW_DB_PATH");
        if (!string.IsNullOrWhiteSpace(overridePath))
            return overridePath;

        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CareFlow");

        Directory.CreateDirectory(folder);
        return Path.Combine(folder, "careflow.db");
    }
}

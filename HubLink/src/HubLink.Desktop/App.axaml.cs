using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using HubLink.Desktop.ViewModels;
using HubLink.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace HubLink.Desktop;

public partial class App : Application
{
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
                var viewModel = Program.Services.GetRequiredService<MainWindowViewModel>();
                desktop.MainWindow = new MainWindow { DataContext = viewModel };
            }
            catch (Exception ex)
            {
                // A configuration problem should be readable, not a stack trace.
                desktop.MainWindow = new Window
                {
                    Title = "HubLink — start-up problem",
                    Width = 640,
                    Height = 220,
                    Content = new TextBlock
                    {
                        Text = "HubLink could not start:\n\n" + ex.Message,
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        Margin = new Thickness(24)
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.Views.Desktop;
using Microsoft.Extensions.DependencyInjection;

namespace Ingat.App;

// "global::Avalonia.Application" on purpose: the Ingat.Application namespace would otherwise hide Avalonia's type.
public partial class App : global::Avalonia.Application
{
    public IServiceProvider Services { get; private set; } = default!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        Services = ConfigureServices();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Composition root. Phase 2+ will add the Application and Infrastructure registrations here.
    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<NoteService>();
        services.AddSingleton<IDesktopLayoutStore, JsonDesktopLayoutStore>();
        services.AddSingleton<DesktopAppLauncher>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }
}
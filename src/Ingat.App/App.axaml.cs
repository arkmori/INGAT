<<<<<<< ours
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.ViewModels.Dialogue;
using Ingat.App.Views.Desktop;
using Ingat.Application.Interfaces;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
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
            var window = new MainWindow
            {
                DataContext = Services.GetRequiredService<MainWindowViewModel>()
            };
            window.ConfigureIntro(Services.GetRequiredService<DialogueViewModel>(), Services.GetRequiredService<MusicPlayer>());
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Composition root. The SQLite repository will replace the in-memory one here later.
    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
        services.AddSingleton<IPasswordHasher>(_ => new Pbkdf2PasswordHasher());
        services.AddSingleton<AccountService>();

        // Goodman Logistic inventory and orders: read-only seed data plus the player's run
        services.AddSingleton<ILogisticsSeed, InMemoryLogisticsSeed>();
        services.AddSingleton<LogisticsRunService>();

        // Mail: a random batch of mails arrives every shift (newsletters, ads, spam, phishing and harmless mail)
        services.AddSingleton<IMailTemplateSource, InMemoryMailTemplates>();
        services.AddSingleton(sp => new MailboxService(
            sp.GetRequiredService<IMailTemplateSource>(), sp.GetRequiredService<LogisticsRunService>()));

        services.AddSingleton<PlayerSession>();
        services.AddSingleton<DialogueViewModel>();
        services.AddSingleton<AudioSettings>();
        services.AddSingleton<MusicPlayer>();

        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<NoteService>();
        services.AddSingleton<IDesktopLayoutStore, JsonDesktopLayoutStore>();
        services.AddSingleton<DesktopAppLauncher>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }
}
||||||| base
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.Views.Desktop;
using Ingat.Application.Interfaces;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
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

    // Composition root. The SQLite repository will replace the in-memory one here later.
    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
        services.AddSingleton<IPasswordHasher>(_ => new Pbkdf2PasswordHasher());
        services.AddSingleton<AccountService>();

        // Goodman Logistic inventory and orders: read-only seed data plus the player's run
        services.AddSingleton<ILogisticsSeed, InMemoryLogisticsSeed>();
        services.AddSingleton<LogisticsRunService>();

        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<NoteService>();
        services.AddSingleton<IDesktopLayoutStore, JsonDesktopLayoutStore>();
        services.AddSingleton<DesktopAppLauncher>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }
}
=======
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.Views.Desktop;
using Ingat.Application.Interfaces;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Repositories;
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

    // Composition root. The SQLite repository will replace the in-memory one here later.
    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
        services.AddSingleton<IPasswordHasher>(_ => new Pbkdf2PasswordHasher());
        services.AddSingleton<AccountService>();

        // Goodman Logistic inventory and orders: read-only seed data plus the player's run
        services.AddSingleton<ILogisticsSeed, InMemoryLogisticsSeed>();
        services.AddSingleton<LogisticsRunService>();

        // Mail: a random batch of mails arrives every shift (newsletters, ads, spam, phishing and harmless mail)
        services.AddSingleton<IMailTemplateSource, InMemoryMailTemplates>();
        services.AddSingleton(sp => new MailboxService(
            sp.GetRequiredService<IMailTemplateSource>(), sp.GetRequiredService<LogisticsRunService>()));

        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<NoteService>();
        services.AddSingleton<IDesktopLayoutStore, JsonDesktopLayoutStore>();
        services.AddSingleton<DesktopAppLauncher>();
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }
}
>>>>>>> theirs

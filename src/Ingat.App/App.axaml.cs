using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Ingat.App.Services;
using Ingat.App.ViewModels.Desktop;
using Ingat.App.ViewModels.Dialogue;
using Ingat.App.ViewModels.Tutorial;
using Ingat.App.Views.Desktop;
using Ingat.Application.Interfaces;
using Ingat.Application.Services;
using Ingat.Infrastructure.Data.Seed;
using Ingat.Infrastructure.Persistence;
using Ingat.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ingat.App;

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

            window.ConfigureIntro(
                Services.GetRequiredService<DialogueViewModel>(),
                Services.GetRequiredService<MusicPlayer>(),
                Services.GetRequiredService<AudioSettings>(),
                Services.GetRequiredService<DisplaySettings>(),
                Services.GetRequiredService<TutorialViewModel>());
            window.ConfigureShiftComplete(Services.GetRequiredService<ShiftCompletePresenter>());

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddDbContextFactory<IngatDbContext>(options =>
            options.UseSqlite(SqliteDatabasePath.GetConnectionString()));

        services.AddSingleton<IAccountRepository, SqliteAccountRepository>();
        services.AddSingleton<IPasswordHasher>(_ => new Pbkdf2PasswordHasher());
        services.AddSingleton<AccountService>();

        services.AddSingleton<ILogisticsSeed, InMemoryLogisticsSeed>();
        services.AddSingleton<LogisticsRunService>();

        services.AddSingleton<ITicketSeed, InMemoryTicketSeed>();
        services.AddSingleton<TicketService>();
        services.AddSingleton<ThreatLog>();
        services.AddSingleton<ShiftObjectivesService>();
        services.AddSingleton<RunHistoryService>();
        services.AddSingleton<RunProgressStore>();

        services.AddSingleton<IMailTemplateSource, InMemoryMailTemplates>();
        services.AddSingleton(serviceProvider => new MailboxService(
            serviceProvider.GetRequiredService<IMailTemplateSource>(),
            serviceProvider.GetRequiredService<LogisticsRunService>()));

        services.AddSingleton<PlayerSession>();
        services.AddSingleton<DialogueViewModel>();
        services.AddSingleton<TutorialViewModel>();
        services.AddSingleton<ITutorialEvents>(sp => sp.GetRequiredService<TutorialViewModel>());
        services.AddSingleton<AudioSettings>();
        services.AddSingleton<DisplaySettings>();
        services.AddSingleton<MusicPlayer>();
        services.AddSingleton<IMusicControl>(sp => sp.GetRequiredService<MusicPlayer>());
        services.AddSingleton<ShiftCompletePresenter>();
        services.AddSingleton<IShiftCompletePresenter>(sp => sp.GetRequiredService<ShiftCompletePresenter>());
        services.AddSingleton<ISoundEffects, SoundEffectPlayer>();

        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<NoteService>();
        services.AddSingleton<IDesktopLayoutStore, JsonDesktopLayoutStore>();
        services.AddSingleton<DesktopAppLauncher>();
        services.AddSingleton<MainWindowViewModel>();

        var provider = services.BuildServiceProvider();

        using var context = provider
            .GetRequiredService<IDbContextFactory<IngatDbContext>>()
            .CreateDbContext();

        context.Database.Migrate();

        return provider;
    }
}

using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using DeskBuddy.App.Diagnostics;
using DeskBuddy.App.Rendering;
using DeskBuddy.App.ViewModels;
using DeskBuddy.App.Windows;
using DeskBuddy.Domain.Behavior;
using DeskBuddy.Domain.Movement;
using DeskBuddy.Domain.Pets;
using DeskBuddy.Domain.Scenarios;
using DeskBuddy.Infrastructure.Logging;
using DeskBuddy.Infrastructure.Sensors;
using GitHubReleaseUpdater.AutoUpdate;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DeskBuddy.App;

/// <content>
/// Start-up: the host, the pet's thread, the switchers, the tray icon and the boss key, in the order they come up.
/// </content>
public partial class App
{
    /// <summary>
    /// The pet window, set on the pet's thread once it is shown and read from other threads (the stall monitor and the
    /// automatic pet change); <see langword="null"/> until then.
    /// </summary>
    private volatile PetWindow? _petWindow;

    /// <summary>
    /// Sets up the host, the settings, the pet window and the tray icon. Called once the start has been found to be the first
    /// instance's, and wrapped by <see cref="OnStartup"/> so that a failure anywhere in it ends the application.
    /// </summary>
    /// <param name="e">The start-up arguments.</param>
    /// <returns>A task that completes when the application is up.</returns>
    private async Task StartApplicationAsync(StartupEventArgs e)
    {
        _quitSignal = new InstanceSignal(QuitSignalName, () => Dispatcher.BeginInvoke(ExitApplication));
        _activateSignal = new InstanceSignal(ActivateSignalName, () => Dispatcher.BeginInvoke(OnActivationRequested));

        var builder = Host.CreateApplicationBuilder(e.Args);
        var dataDirectory = ConfigureHost(builder);

        _host = builder.Build();
        InstallCrashGuard();
        await _host.StartAsync();

        var logger = _host.Services.GetRequiredService<ILogger<App>>();
        StartupDiagnostics.LowerPriority(logger);

        // A pet that stalls while the system is busy must not be ended by the next click on its ghost.
        ProcessGhosting.TryDisable(logger);
        await InitializeUserDataAsync(logger);

        // The language must be set before any window or the tray icon reads a string.
        ApplyLanguage(_host.Services.GetRequiredService<SettingsService>().Current.Language);
        _host.Services.GetRequiredService<SettingsService>().Changed += OnSettingsChangedForLanguage;
        StartupDiagnostics.LogEnvironment(logger);

        // The theme must be applied before any window is created, so none flashes in the wrong colors.
        var themeService = new ThemeService(
            Resources,
            Dispatcher,
            _host.Services.GetRequiredService<SettingsService>(),
            _host.Services.GetRequiredService<ILogger<ThemeService>>());
        _themeService = themeService;

        // Resolving the applier copies the loaded settings into the option objects the pet logic reads from.
        _host.Services.GetRequiredService<SettingsApplier>();
        var petName = _host.Services.GetRequiredService<SettingsService>().Current.PetName;

        try
        {
            var (pet, petFrames, loadedName) = await StartupPet.LoadAsync(
                _host.Services.GetRequiredService<IPetLoader>(),
                _host.Services.GetRequiredService<IPetCatalog>(),
                petName,
                logger);
            petName = loadedName;
            logger.LogInformation(
                "Showing the '{Pet}' pet ({Width}x{Height}, {States} states).",
                petName,
                pet.FrameWidth,
                pet.FrameHeight,
                pet.Animations.Count);

            var brain = _host.Services.GetRequiredService<PetBrain>();
            var settingsService = _host.Services.GetRequiredService<SettingsService>();
            var petHost = await StartPetThreadAsync(pet, petFrames, brain, themeService, logger);
            var petVisibility = HookPetVisibility(petHost, brain);

            StartStallMonitors(petHost, dataDirectory, logger);
            settingsService.Changed += (_, settings) => petHost.Post(window => window.SetSize(settings.Size));

            CreatePetSwitching(petHost, petName);
            CreateTrayAndUpdates(petVisibility, dataDirectory);
            RegisterBossKey(petVisibility, logger);

            // The panel's list of pets takes a moment to load; do it while nothing else needs the thread.
            _ = Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, () => PreparePanelViewModel());

            // Once start-up is over, and then every few minutes: also covers what a switch of pet lets go of.
            _ = _heap.RunPeriodicallyAsync(HeapFirstCollection, HeapCollectionInterval, _updatesStopping.Token, logger);
        }
        catch (Exception ex) when (PetLoadFailure.Is(ex))
        {
            logger.LogError(ex, "Failed to load the '{Pet}' pet.", petName);
            MessageBox.Show(Strings.PetStartupFailed, Strings.AppName, MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
        catch (Exception ex)
        {
            // Without a pet window and a tray icon the application cannot be used or even closed, yet it would keep
            // the single-instance lock and make every later start exit silently, so it must not keep running.
            logger.LogCritical(ex, "Start-up failed.");
            MessageBox.Show(Strings.CrashMessage, Strings.CrashTitle, MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    /// <summary>
    /// Works out where the user's data lives, starts the file log and registers the application's services.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The data directory.</returns>
    private string ConfigureHost(HostApplicationBuilder builder)
    {
        // User data lives under LocalAppData so it is not synced by roaming profiles; DataDirectory overrides it.
        var dataDirectory = builder.Configuration["DataDirectory"]
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskBuddy");

        _logDirectory = Path.Combine(dataDirectory, "logs");
        var logLevel = builder.Configuration.GetValue("FileLog:MinimumLevel", LogLevel.Information);
        _fileLog = LoggerSetup.Create(_logDirectory, logLevel);
        Serilog.SerilogLoggingBuilderExtensions.AddSerilog(builder.Logging, _fileLog, dispose: true);

        // Where the user's own pets live: with their data, where installing or upgrading the application never touches
        // them, and they win over a shipped pet of the same name.
        _userPetsDirectory = Path.Combine(dataDirectory, AppServices.PetsFolderName);
        builder.Services.AddDeskBuddyServices(builder.Configuration, dataDirectory, _userPetsDirectory);
        return dataDirectory;
    }

    /// <summary>
    /// Starts the thread the pet, its umbrella and its speech bubble live on, and shows the pet window on it.
    /// </summary>
    /// <param name="pet">The pet to show.</param>
    /// <param name="petFrames">The decoded pictures of the pet.</param>
    /// <param name="brain">The brain; it belongs to the pet's thread from here on.</param>
    /// <param name="themeService">The theme the pet's windows take their colors from.</param>
    /// <param name="logger">The application's logger.</param>
    /// <returns>The host of the pet's thread, once the window is shown.</returns>
    private async Task<UiThreadHost<PetWindow>> StartPetThreadAsync(
        Pet pet,
        PetFrameCache petFrames,
        PetBrain brain,
        ThemeService themeService,
        ILogger logger)
    {
        brain.SensorTimed = _host!.Services.GetRequiredService<SlowSensorLog>().Report;
        var settingsService = _host.Services.GetRequiredService<SettingsService>();
        Win32Timing.Timed = new SlowCallLog(logger).Report;

        // The pet, its umbrella and its speech bubble live on a thread of their own, so that what blocks that thread
        // (Windows can make a window call wait for a long time when the system is busy) stops the pet and nothing else.
        // The brain belongs to that thread too: the rest of the application reaches it through the host only.
        var petHost = new UiThreadHost<PetWindow>(
            "Pet UI",
            () =>
            {
                var window = new PetWindow(
                    pet,
                    petFrames,
                    brain,
                    _host.Services.GetRequiredService<PetBehaviorOptions>(),
                    tab => Dispatcher.BeginInvoke(() => OpenPanel(tab)),
                    _host.Services.GetRequiredService<DockedMovement>(),
                    _host.Services.GetRequiredService<ScenarioSwitches>(),
                    settingsService.Current.Size);
                window.TickTimed = new SlowTickLog(logger).Report;
                window.Show();
                _petWindow = window;
                return window;
            },
            exception => _crashGuard!.HandleUiException(exception),
            () => PetThreadTheme.Install(themeService.CurrentPalette));
        _petHost = petHost;
        await petHost.Started;

        // The pet's windows have colors of their own, made on their thread; they follow the palette from here on.
        petHost.Post(() => PetThreadTheme.Current?.Show(themeService.CurrentPalette));
        themeService.PaletteChanged += (_, palette) => petHost.Post(() => PetThreadTheme.Current?.Show(palette));
        return petHost;
    }

    /// <summary>
    /// Lets the tray icon, the boss key and the session lock hide and show the pet, and has a full-screen program that
    /// came or went acted on at once.
    /// </summary>
    /// <param name="petHost">The host of the pet's thread.</param>
    /// <param name="brain">The brain.</param>
    /// <returns>The control that hides and shows the pet.</returns>
    private PetVisibilityControl HookPetVisibility(UiThreadHost<PetWindow> petHost, PetBrain brain)
    {
        var petVisibility = new PetVisibilityControl(action => petHost.Post(action), brain, Dispatcher);
        _petVisibility = petVisibility;
        _sessionSwitched = (_, args) =>
        {
            if (SessionLock.IsLocked(args.Reason) is { } locked)
            {
                // Raised on a thread of its own; the request is handed over to the pet's thread.
                petVisibility.SetSessionLocked(locked);
            }
        };
        Microsoft.Win32.SystemEvents.SessionSwitch += _sessionSwitched;

        // A full-screen program that came or went is acted on at once, not at the next tick of the brain. The detector
        // raises this on a thread of the thread pool, and only when the level really changed.
        _host!.Services.GetRequiredService<BackgroundFullscreenDetector>().Changed +=
            (_, _) => petHost.Post(window => window.TickBrainNow());
        return petVisibility;
    }

    /// <summary>
    /// Starts the watchdogs of the application's thread and of the pet's thread.
    /// </summary>
    /// <param name="petHost">The host of the pet's thread.</param>
    /// <param name="dataDirectory">The data directory; the stall dumps go below it.</param>
    /// <param name="logger">The application's logger.</param>
    private void StartStallMonitors(UiThreadHost<PetWindow> petHost, string dataDirectory, ILogger logger)
    {
        var stallDumps = new StallDumpWriter(Path.Combine(dataDirectory, "dumps"), keep: 3, TimeProvider.System, logger);
        _stallMonitor = new UiStallMonitor(
            Dispatcher,
            logger,
            TimeProvider.System,
            () => $"panel visible: {_panel?.IsVisible == true}",
            stallDumps);
        _stallMonitor.Start();
        _petStallMonitor = new UiStallMonitor(
            petHost.Dispatcher,
            logger,
            TimeProvider.System,
            () => $"pet window: {_petWindow?.Describe()}",
            stallDumps,
            "pet thread");
        _petStallMonitor.Start();
    }

    /// <summary>
    /// Creates what changes the pet: the switcher that follows the setting, the list of installed pets and the automatic
    /// change.
    /// </summary>
    /// <param name="petHost">The host of the pet's thread.</param>
    /// <param name="petName">The name of the pet that is shown.</param>
    private void CreatePetSwitching(UiThreadHost<PetWindow> petHost, string petName)
    {
        var services = _host!.Services;
        var settingsService = services.GetRequiredService<SettingsService>();

        // Decoding all the pictures of a pet takes long enough to freeze the UI, so it is done on a thread of its own.
        var preparedFrames = new ConditionalWeakTable<Pet, PetFrameCache>();
        _petSwitcher = new PetSwitcher(
            settingsService,
            services.GetRequiredService<IPetLoader>(),
            services.GetRequiredService<IPetCatalog>(),
            petName,
            newPet =>
            {
                var frames = preparedFrames.TryGetValue(newPet, out var prepared) ? prepared : new PetFrameCache(newPet);
                petHost.Post(window => window.SetPet(newPet, frames));
            },
            services.GetRequiredService<ILogger<PetSwitcher>>(),
            async newPet => preparedFrames.AddOrUpdate(newPet, await PetFrameCache.CreateAsync(newPet)),
            () => petHost.InvokeAsync(window => window.PlayLeaveAsync(settingsService.Current.SwitchEffect)));
        _installedPets = new InstalledPets(
            services.GetRequiredService<IPetCatalog>(),
            services.GetRequiredService<IPetLoader>(),
            _previewFrames.Get,
            _previewFrames.PreloadAsync,
            services.GetRequiredService<ILogger<InstalledPets>>());
        _autoPetSwitcher = new AutoPetSwitcher(
            services.GetRequiredService<AutoSwitchPolicy>(),
            settingsService,
            services.GetRequiredService<IPetCatalog>(),
            services.GetRequiredService<IPetLoader>(),
            () => _petWindow?.AutoSwitchAllowed == true,
            Random.Shared,
            services.GetRequiredService<ILogger<AutoPetSwitcher>>());
    }

    /// <summary>
    /// Creates the update controller and the tray icon, and starts the update loop when updates are available.
    /// </summary>
    /// <param name="petVisibility">The control that hides and shows the pet.</param>
    /// <param name="dataDirectory">The data directory; the update state is kept in it.</param>
    private void CreateTrayAndUpdates(PetVisibilityControl petVisibility, string dataDirectory)
    {
        var services = _host!.Services;
        var settingsService = services.GetRequiredService<SettingsService>();
        var updateLogger = services.GetRequiredService<ILogger<TrayUpdatePresenter>>();
        var updates = AppUpdates.Create(
            AboutInfo.CurrentVersion(),
            dataDirectory,
            Path.Combine(Path.GetTempPath(), "DeskBuddy", "update"),
            () => settingsService.Current.AutoCheckUpdates,
            new TrayUpdatePresenter(() => _tray, ExitApplication, updateLogger),
            updateLogger);
        _updates = updates;
        _updateLogger = updateLogger;
        _tray = new TrayIconService(
            petVisibility,
            OpenPanel,
            ExitApplication,
            settingsService,
            _installedPets!,
            updates,
            services.GetRequiredService<ILogger<TrayIconService>>());
        if (updates is not null)
        {
            _ = RunUpdatesAsync(updates, updateLogger);
        }
    }

    /// <summary>
    /// Registers the boss key and logs it when the system refuses it.
    /// </summary>
    /// <param name="petVisibility">The control that hides and shows the pet.</param>
    /// <param name="logger">The application's logger.</param>
    private void RegisterBossKey(PetVisibilityControl petVisibility, ILogger logger)
    {
        var settingsService = _host!.Services.GetRequiredService<SettingsService>();
        _hotkeys = new Win32HotkeyService();
        _bossKey = new BossKeyController(settingsService, _hotkeys, petVisibility);
        if (_bossKey.RegistrationError is { } hotkeyError)
        {
            logger.LogWarning(
                "The boss key {Gesture} could not be registered: {Error}",
                settingsService.Current.BossKey,
                hotkeyError);
        }
    }
}

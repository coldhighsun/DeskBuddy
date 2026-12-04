using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="SettingsTabViewModel"/>.
/// </summary>
[Collection("InterfaceLanguage")]
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// A shortcut other than the default one.
    /// </summary>
    private static readonly HotkeyGesture OtherKey = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x7B);

    /// <summary>
    /// The storage behind the settings.
    /// </summary>
    private readonly FakeSettingsStore _store = new();

    /// <summary>
    /// The system hotkey registration.
    /// </summary>
    private readonly FakeHotkeyService _hotkeys = new();

    /// <summary>
    /// The start-at-sign-in switch.
    /// </summary>
    private readonly FakeAutoStartService _autoStart = new();

    /// <summary>
    /// The settings service.
    /// </summary>
    private SettingsService _settings = null!;

    /// <summary>
    /// The view model under test, created by <see cref="CreateAsync"/>.
    /// </summary>
    private SettingsTabViewModel _viewModel = null!;

    /// <summary>
    /// A picture for the pets to show; its content does not matter to these tests.
    /// </summary>
    private static readonly ImageSource TestPicture = new DrawingImage();

    /// <summary>
    /// Waits until a condition holds, for updates that finish on another thread after a held save is released; gives up
    /// after a few seconds, leaving the assertions to say what is wrong.
    /// </summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <returns>A task that completes when the condition holds or the time is up.</returns>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(5);
        while (!condition() && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), TestContext.Current.CancellationToken);
        }
    }

    /// <summary>
    /// Loads the settings and creates the view model over fakes.
    /// </summary>
    /// <param name="pets">The installed pets the sizes are drawn with, or <see langword="null"/> for none.</param>
    /// <returns>A task that completes when the view model is ready.</returns>
    private async Task CreateAsync(InstalledPets? pets = null)
    {
        _settings = new SettingsService(_store);
        await _settings.InitializeAsync();

        var bossKey = new BossKeyController(_settings, _hotkeys, TestBrain.Create());
        _viewModel = new SettingsTabViewModel(
            _settings,
            bossKey,
            _autoStart,
            () => LogDirectoryOpened++,
            pets);
    }

    /// <summary>
    /// Gets how many times the log directory was opened.
    /// </summary>
    private int LogDirectoryOpened { get; set; }

    /// <summary>
    /// Waits, briefly, for something that happens after a hand-off to another continuation.
    /// </summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <returns>A task that completes when the condition holds, or after a timeout.</returns>
    private static async Task EventuallyAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }
}

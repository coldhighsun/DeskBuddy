using DeskBuddy.Domain.Chatter;
using DeskBuddy.Domain.Pets;
using DeskBuddy.Domain.Sedentary;
using DeskBuddy.Domain.Visibility;

namespace DeskBuddy.Application.Tests.Settings;

/// <summary>
/// Tests for <see cref="SettingsApplier"/>.
/// </summary>
public class SettingsApplierTests
{
    /// <summary>
    /// The settings service the applier follows.
    /// </summary>
    private readonly SettingsService _settings = new(new NullStore());

    /// <summary>
    /// The behavior options being updated.
    /// </summary>
    private readonly PetBehaviorOptions _behavior = new();

    /// <summary>
    /// The sedentary options being updated.
    /// </summary>
    private readonly SedentaryOptions _sedentary = new();

    /// <summary>
    /// The visibility rules being updated.
    /// </summary>
    private readonly PetVisibility _visibility = new(new FakeTimeProvider(), TimeSpan.FromSeconds(2));

    /// <summary>
    /// The chatter policy being updated.
    /// </summary>
    private readonly ChatterPolicy _chatter = new(new FakeTimeProvider(), new Random(1));

    /// <summary>
    /// The development detection being updated.
    /// </summary>
    private readonly DevActivityPolicy _devActivity = new(new PetBehaviorOptions(), new FakeTimeProvider());

    /// <summary>
    /// The scenario switches being updated.
    /// </summary>
    private readonly ScenarioSwitches _scenarios = new();

    /// <summary>
    /// The meeting detection being updated.
    /// </summary>
    private readonly MeetingPolicy _meeting = new();

    /// <summary>
    /// The chat detection being updated.
    /// </summary>
    private readonly ChatPolicy _chat = new();

    /// <summary>
    /// The policy for changing the pet by itself being updated.
    /// </summary>
    private readonly AutoSwitchPolicy _autoSwitch = new(new FakeTimeProvider());

    /// <summary>
    /// Changing the pet by itself is off at start, and the choice and the interval reach the policy after a change.
    /// </summary>
    [Fact]
    public async Task Changed_AutoSwitchPet_UpdatesPolicy()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);
        var atStart = _autoSwitch.IsEnabled;

        // Act
        await _settings.UpdateAsync(s => s with { AutoSwitchPet = true, AutoSwitchPetInterval = TimeSpan.FromHours(2) }, TestContext.Current.CancellationToken);

        // Assert
        atStart.Should().BeFalse();
        _autoSwitch.IsEnabled.Should().BeTrue();
        _autoSwitch.Interval.Should().Be(TimeSpan.FromHours(2));
    }

    /// <summary>
    /// Creating the applier copies the current settings immediately.
    /// </summary>
    [Fact]
    public async Task Constructor_CurrentSettings_AreCopiedToOptions()
    {
        // Arrange
        await _settings.UpdateAsync(s => s with { SedentaryReminderAfter = TimeSpan.FromMinutes(50), SleepAfter = TimeSpan.FromMinutes(9) }, TestContext.Current.CancellationToken);

        // Act
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);

        // Assert
        _sedentary.ReminderAfter.Should().Be(TimeSpan.FromMinutes(50));
        _behavior.SleepAfter.Should().Be(TimeSpan.FromMinutes(9));
    }

    /// <summary>
    /// The choice to let the pet stroll while it is busy reaches the behavior options, at start and after a change.
    /// </summary>
    [Fact]
    public async Task Changed_StrollWhileBusy_UpdatesBehaviorOption()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);
        var atStart = _behavior.StrollEnabled;

        // Act
        await _settings.UpdateAsync(s => s with { StrollWhileBusy = false }, TestContext.Current.CancellationToken);

        // Assert
        atStart.Should().BeTrue();
        _behavior.StrollEnabled.Should().BeFalse();
    }

    /// <summary>
    /// The choice to react to clicks reaches the behavior options, at start and after a change.
    /// </summary>
    [Fact]
    public async Task Changed_InteractionReactions_UpdatesBehaviorOption()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);
        var atStart = _behavior.ReactionsEnabled;

        // Act
        await _settings.UpdateAsync(s => s with { InteractionReactions = false }, TestContext.Current.CancellationToken);

        // Assert
        atStart.Should().BeTrue();
        _behavior.ReactionsEnabled.Should().BeFalse();
    }

    /// <summary>
    /// A later change reaches the options without recreating anything.
    /// </summary>
    [Fact]
    public async Task Changed_NewSettings_UpdateAllOptions()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);

        // Act
        await _settings.UpdateAsync(s => s with
        {
            SleepAfter = TimeSpan.FromMinutes(10),
            SedentaryReminderAfter = TimeSpan.FromMinutes(60),
        }, TestContext.Current.CancellationToken);

        // Assert
        _behavior.SleepAfter.Should().Be(TimeSpan.FromMinutes(10));
        _sedentary.ReminderAfter.Should().Be(TimeSpan.FromMinutes(60));
    }

    /// <summary>
    /// The rules of the user reach the scenario switches the scenarios read them from.
    /// </summary>
    [Fact]
    public async Task Changed_Rules_ReachTheScenarioSwitches()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);

        // Act
        await _settings.UpdateAsync(s => s with { Rules = [new ScenarioRule("AcroRd32", PetState.Reading)] }, TestContext.Current.CancellationToken);

        // Assert
        _scenarios.MatchRule("acrord32").Should().Be(PetState.Reading);
    }

    /// <summary>
    /// Turning auto-hide off in the settings reaches the visibility rules.
    /// </summary>
    [Fact]
    public async Task Changed_AutoHideSetting_UpdatesVisibility()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);

        // Act
        await _settings.UpdateAsync(s => s with { AutoHideWhenFullscreen = false }, TestContext.Current.CancellationToken);

        // Assert
        _visibility.AutoHideEnabled.Should().BeFalse();
    }

    /// <summary>
    /// Casual remarks are enabled exactly while the setting is on.
    /// </summary>
    [Fact]
    public async Task Changed_ChatterEnabled_EnablesChatterOnlyWhileOn()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);
        var initially = _chatter.IsEnabled;

        // Act
        await _settings.UpdateAsync(s => s with { ChatterEnabled = false }, TestContext.Current.CancellationToken);
        var silent = _chatter.IsEnabled;
        await _settings.UpdateAsync(s => s with { ChatterEnabled = true }, TestContext.Current.CancellationToken);

        // Assert
        initially.Should().BeTrue();
        silent.Should().BeFalse();
        _chatter.IsEnabled.Should().BeTrue();
    }

    /// <summary>
    /// The chat applications in the settings reach the chat detection.
    /// </summary>
    [Fact]
    public async Task Changed_ChatRules_UpdateChatPolicy()
    {
        // Arrange
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch);

        // Act
        await _settings.UpdateAsync(s => s with { Rules = [new ScenarioRule("Signal", PetState.Chatting)] }, TestContext.Current.CancellationToken);

        // Assert
        _chat.IsChatting("Signal").Should().BeTrue();
        _chat.IsChatting("Weixin").Should().BeFalse();
    }

    /// <summary>
    /// Forced overrides are put back after every application of the settings, so they keep winning.
    /// </summary>
    [Fact]
    public async Task Changed_WithOverrides_OverridesWin()
    {
        // Arrange
        void Override() => _behavior.SleepAfter = TimeSpan.FromSeconds(30);
        _ = new SettingsApplier(_settings, _behavior, _sedentary, _visibility, _chatter, _devActivity, _scenarios, _meeting, _chat, _autoSwitch, Override);

        // Act
        await _settings.UpdateAsync(s => s with { SleepAfter = TimeSpan.FromMinutes(10), SedentaryReminderAfter = TimeSpan.FromMinutes(40) }, TestContext.Current.CancellationToken);

        // Assert
        _behavior.SleepAfter.Should().Be(TimeSpan.FromSeconds(30));
        _sedentary.ReminderAfter.Should().Be(TimeSpan.FromMinutes(40));
    }

    /// <summary>
    /// Settings storage that keeps nothing.
    /// </summary>
    private sealed class NullStore : ISettingsStore
    {
        /// <inheritdoc />
        public Task<PetSettings> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(PetSettings.Default);
        }

        /// <inheritdoc />
        public Task SaveAsync(PetSettings settings, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}

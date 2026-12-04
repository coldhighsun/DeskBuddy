using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Reminder times, chatter, full-screen handling, development programs and scenario switches.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// The tab starts out showing the saved settings.
    /// </summary>
    [Fact]
    public async Task Constructor_ShowsCurrentSettings()
    {
        // Arrange
        _store.Stored = PetSettings.Default with
        {
            ChatterEnabled = false,
            SedentaryReminderAfter = TimeSpan.FromMinutes(60),
            SleepAfter = TimeSpan.FromMinutes(8),
            AutoHideWhenFullscreen = false,
            DetectCoveredMonitor = false,
            BlacklistedProcesses = ["game", "teams"],
        };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.ChatterEnabled.Should().BeFalse();
        _viewModel.SedentaryText.Should().Be("60");
        _viewModel.SleepText.Should().Be("8");
        _viewModel.BossKeyText.Should().Be("Ctrl+Alt+H");
        _viewModel.AutoHideWhenFullscreen.Should().BeFalse();
        _viewModel.DetectCoveredMonitor.Should().BeFalse();
        _viewModel.BlacklistText.Should().Be($"game{Environment.NewLine}teams");
        _viewModel.IsEditable.Should().BeTrue();
    }

    /// <summary>
    /// A valid number of minutes is applied and saved, and each entry changes its own setting.
    /// </summary>
    [Fact]
    public async Task Minutes_ValidValues_AreAppliedAndSaved()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SedentaryText = "90";
        _viewModel.SleepText = "12";
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.SedentaryReminderAfter.Should().Be(TimeSpan.FromMinutes(90));
        _settings.Current.SleepAfter.Should().Be(TimeSpan.FromMinutes(12));
        _store.Stored.Should().Be(_settings.Current);
        _viewModel.TimingError.Should().BeEmpty();
    }

    /// <summary>
    /// Spaces around the number are ignored.
    /// </summary>
    [Fact]
    public async Task Minutes_WithSurroundingSpaces_AreAccepted()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SedentaryText = "  30 ";
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.SedentaryReminderAfter.Should().Be(TimeSpan.FromMinutes(30));
        _viewModel.SedentaryText.Should().Be("30");
    }

    /// <summary>
    /// A value that is not valid is not applied or saved, and the message says what is expected.
    /// </summary>
    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("2.5")]
    [InlineData("481")]
    [InlineData("99999999999")]
    public async Task Minutes_InvalidValue_IsNotAppliedAndExplained(string text)
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SedentaryText = text;

        // Assert
        _settings.Current.SedentaryReminderAfter.Should().Be(PetSettings.Default.SedentaryReminderAfter);
        _store.SaveCount.Should().Be(0);
        _viewModel.TimingError.Should().Contain("1").And.Contain("480");
        _viewModel.SedentaryText.Should().Be(text);
    }

    /// <summary>
    /// The largest number of minutes is accepted and one more is refused, which also blocks saving.
    /// </summary>
    /// <param name="property">The property to type into.</param>
    /// <param name="limit">The largest accepted number of minutes.</param>
    /// <returns>A task that completes when the test is done.</returns>
    [Theory]
    [InlineData("SedentaryText", 480)]
    [InlineData("SleepText", 720)]
    public async Task Minutes_AtUpperLimit_AcceptedAndAboveRejected(string property, int limit)
    {
        // Arrange
        await CreateAsync();
        var setter = typeof(SettingsTabViewModel).GetProperty(property)!;

        // Act
        setter.SetValue(_viewModel, limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var accepted = _viewModel.TimingError;
        await _viewModel.TrySaveAsync();
        setter.SetValue(_viewModel, (limit + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Assert
        accepted.Should().BeEmpty();
        _viewModel.TimingError.Should().NotBeEmpty();
        _viewModel.CanSave.Should().BeFalse();
        _store.SaveCount.Should().Be(1);
    }

    /// <summary>
    /// A later valid entry clears the message left by an invalid one.
    /// </summary>
    [Fact]
    public async Task Minutes_ValidAfterInvalid_ClearsError()
    {
        // Arrange
        await CreateAsync();
        _viewModel.SleepText = "abc";

        // Act
        _viewModel.SleepText = "10";

        // Assert
        _viewModel.TimingError.Should().BeEmpty();
    }

    /// <summary>
    /// Switching the casual remarks on applies and saves the choice.
    /// </summary>
    [Fact]
    public async Task ChatterEnabled_SwitchedOn_IsAppliedAndSaved()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChatterEnabled = false;
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.ChatterEnabled.Should().BeFalse();
        _store.SaveCount.Should().Be(1);
    }

    /// <summary>
    /// Switching the casual remarks off again applies the choice.
    /// </summary>
    [Fact]
    public async Task ChatterEnabled_SwitchedOffAgain_IsApplied()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { ChatterEnabled = false };
        await CreateAsync();

        // Act
        _viewModel.ChatterEnabled = true;
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.ChatterEnabled.Should().BeTrue();
    }

    /// <summary>
    /// The two full-screen choices are applied.
    /// </summary>
    [Fact]
    public async Task FullscreenChoices_AreApplied()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.AutoHideWhenFullscreen = false;
        _viewModel.DetectCoveredMonitor = false;
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.AutoHideWhenFullscreen.Should().BeFalse();
        _settings.Current.DetectCoveredMonitor.Should().BeFalse();
    }

    /// <summary>
    /// The process list is split into lines, cleaned up, and shown back in its cleaned-up form.
    /// </summary>
    [Fact]
    public async Task Blacklist_Edited_IsCleanedAndShownBack()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.BlacklistText = $"Game.exe\r\n  teams \n\n game\r\n";
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.BlacklistedProcesses.Should().Equal("Game", "teams");
        _viewModel.BlacklistText.Should().Be($"Game{Environment.NewLine}teams");
    }

    /// <summary>
    /// The tab shows the development tool list from the saved settings.
    /// </summary>
    [Fact]
    public async Task Constructor_ShowsDevelopmentSettings()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { DevProcesses = ["Code", "zed"] };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.DevProcessesText.Should().Be($"Code{Environment.NewLine}zed");
    }

    /// <summary>
    /// The tool list is split into lines, cleaned up, and shown back in its cleaned-up form.
    /// </summary>
    [Fact]
    public async Task DevProcesses_Edited_IsCleanedAndShownBack()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.DevProcessesText = $"Code.exe\r\n  zed \n\n code\r\n";
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.DevProcesses.Should().Equal("Code", "zed");
        _viewModel.DevProcessesText.Should().Be($"Code{Environment.NewLine}zed");
    }

    /// <summary>
    /// The tab lists every scenario and shows which ones are switched off.
    /// </summary>
    [Fact]
    public async Task Constructor_ShowsScenarioSwitches()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { ScenariosEnabled = false, DisabledScenarios = ["BuildDone"] };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.ScenariosEnabled.Should().BeFalse();
        _viewModel.Scenarios.Select(toggle => toggle.State).Should().Equal(ScenarioCatalog.All);
        _viewModel.Scenarios.Single(toggle => toggle.State == PetState.BuildDone).IsEnabled.Should().BeFalse();
        _viewModel.Scenarios.Single(toggle => toggle.State == PetState.Building).IsEnabled.Should().BeTrue();
        _viewModel.Scenarios.Should().OnlyContain(toggle => toggle.Label.Length > 0 && toggle.Label.Length < toggle.Description.Length);
        _viewModel.Scenarios.Should().OnlyContain(toggle => !toggle.Label.StartsWith('!') && !toggle.Description.StartsWith('!'));
    }

    /// <summary>
    /// A scenario switch changes the list of disabled scenarios once saved, and switching back takes it out again.
    /// </summary>
    [Fact]
    public async Task ScenarioToggle_Flipped_UpdatesDisabledList()
    {
        // Arrange
        await CreateAsync();
        var toggle = _viewModel.Scenarios.Single(item => item.State == PetState.GitPush);

        // Act
        toggle.IsEnabled = false;
        await _viewModel.TrySaveAsync();
        var afterOff = _settings.Current.DisabledScenarios.ToArray();
        toggle.IsEnabled = true;
        await _viewModel.TrySaveAsync();

        // Assert
        afterOff.Should().BeEquivalentTo("Chime", "GitPush");
        _settings.Current.DisabledScenarios.Should().Equal("Chime");
    }
}

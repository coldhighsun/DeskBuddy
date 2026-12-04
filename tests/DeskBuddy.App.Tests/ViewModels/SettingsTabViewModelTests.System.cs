using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Start at sign-in, load and save failures and the boss key.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// The log button asks the host to open the log directory.
    /// </summary>
    [Fact]
    public async Task OpenLogsCommand_Executed_OpensTheLogDirectory()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.OpenLogsCommand.Execute(null);

        // Assert
        LogDirectoryOpened.Should().Be(1);
    }

    /// <summary>
    /// The master switch for scenarios is applied to the settings.
    /// </summary>
    [Fact]
    public async Task ScenariosEnabled_Toggled_IsApplied()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ScenariosEnabled = false;
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.ScenariosEnabled.Should().BeFalse();
    }

    /// <summary>
    /// Switching start at sign-in on is passed to the system.
    /// </summary>
    [Fact]
    public async Task AutoStart_SwitchedOn_IsPassedToSystem()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.AutoStart = true;
        await _viewModel.TrySaveAsync();

        // Assert
        _autoStart.Enabled.Should().BeTrue();
        _viewModel.AutoStartError.Should().BeEmpty();
    }

    /// <summary>
    /// If the system refuses, the switch goes back to off and the reason is shown.
    /// </summary>
    [Fact]
    public async Task AutoStart_Refused_SwitchGoesBackWithMessage()
    {
        // Arrange
        await CreateAsync();
        _autoStart.Refusal = "policy forbids it";

        // Act
        _viewModel.AutoStart = true;
        await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.AutoStart.Should().BeFalse();
        _autoStart.Enabled.Should().BeFalse();
        _viewModel.AutoStartError.Should().Contain("policy forbids it");
    }

    /// <summary>
    /// A change made outside the application, such as disabling the entry in Task Manager, shows up when the tab is
    /// refreshed.
    /// </summary>
    [Fact]
    public async Task RefreshExternalState_AutoStartChangedElsewhere_IsShown()
    {
        // Arrange
        await CreateAsync();
        _autoStart.Enabled = true;

        // Act
        _viewModel.RefreshExternalState();

        // Assert
        _viewModel.AutoStart.Should().BeTrue();
    }

    /// <summary>
    /// Refreshing from outside does not count as the user's edit and saves nothing.
    /// </summary>
    [Fact]
    public async Task RefreshExternalState_DoesNotSave()
    {
        // Arrange
        await CreateAsync();
        _autoStart.Enabled = true;

        // Act
        _viewModel.RefreshExternalState();

        // Assert
        _store.SaveCount.Should().Be(0);
    }

    /// <summary>
    /// A failed save is shown, and the change stays in effect in memory.
    /// </summary>
    [Fact]
    public async Task Save_Fails_ShowsErrorAndKeepsChange()
    {
        // Arrange
        await CreateAsync();
        _store.SaveException = new IOException("disk full");

        // Act
        _viewModel.ChatterEnabled = false;
        await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.SaveError.Should().Contain(Strings.ErrorFileInUse);
        _settings.Current.ChatterEnabled.Should().BeFalse();
    }

    /// <summary>
    /// A later successful save clears the message.
    /// </summary>
    [Fact]
    public async Task Save_SucceedsAfterFailure_ClearsError()
    {
        // Arrange
        await CreateAsync();
        _store.SaveException = new IOException("disk full");
        _viewModel.ChatterEnabled = false;
        _store.SaveException = null;

        // Act
        _viewModel.SleepText = "10";

        // Assert
        _viewModel.SaveError.Should().BeEmpty();
    }

    /// <summary>
    /// When the saved settings could not be read the tab cannot be edited and says why.
    /// </summary>
    [Fact]
    public async Task Constructor_LoadFailed_IsNotEditableAndExplains()
    {
        // Arrange
        _store.LoadException = new IOException("locked");

        // Act
        await CreateAsync();

        // Assert
        _viewModel.IsEditable.Should().BeFalse();
        _viewModel.LoadFailureMessage.Should().Contain(Strings.ErrorFileInUse);
    }

    /// <summary>
    /// Nothing is saved when the settings could not be read, even if an edit sneaks through.
    /// </summary>
    [Fact]
    public async Task Edit_AfterLoadFailure_NeverSaves()
    {
        // Arrange
        _store.LoadException = new IOException("locked");
        await CreateAsync();

        // Act
        _viewModel.ChatterEnabled = false;

        // Assert
        _store.SaveCount.Should().Be(0);
    }

    /// <summary>
    /// A new boss key that can be registered is applied and saved.
    /// </summary>
    [Fact]
    public async Task ApplyBossKey_Registrable_IsAppliedAndSaved()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SetBossKey(OtherKey);
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.BossKey.Should().Be(OtherKey);
        _viewModel.BossKeyText.Should().Be("Ctrl+Shift+F12");
        _viewModel.BossKeyError.Should().BeEmpty();
        _hotkeys.Registrations.Should().Contain(OtherKey);
    }

    /// <summary>
    /// Clearing the boss key and saving releases the shortcut and keeps none.
    /// </summary>
    [Fact]
    public async Task ClearBossKey_ThenSave_ReleasesShortcutAndStoresNone()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ClearBossKeyCommand.Execute(null);
        var dirty = _viewModel.HasUnsavedChanges;
        await _viewModel.TrySaveAsync();

        // Assert
        dirty.Should().BeTrue();
        _viewModel.HasBossKey.Should().BeFalse();
        _viewModel.BossKeyText.Should().BeEmpty();
        _settings.Current.BossKey.Should().BeNull();
        _store.Stored.BossKey.Should().BeNull();
        _hotkeys.Unregistrations.Should().Be(1);
    }

    /// <summary>
    /// Reverting after clearing brings the saved boss key back.
    /// </summary>
    [Fact]
    public async Task ClearBossKey_ThenRevert_ShowsSavedKeyAgain()
    {
        // Arrange
        await CreateAsync();
        _viewModel.ClearBossKeyCommand.Execute(null);

        // Act
        _viewModel.Revert();

        // Assert
        _viewModel.BossKeyText.Should().Be("Ctrl+Alt+H");
        _viewModel.HasBossKey.Should().BeTrue();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
    }

    /// <summary>
    /// A boss key another program already uses is not kept: the setting goes back to the working shortcut and the
    /// reason is shown.
    /// </summary>
    [Fact]
    public async Task ApplyBossKey_Taken_RevertsToWorkingKeyAndExplains()
    {
        // Arrange
        await CreateAsync();
        _hotkeys.Taken.Add(OtherKey);

        // Act
        _viewModel.SetBossKey(OtherKey);
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.BossKey.Should().Be(PetSettings.Default.BossKey);
        _store.Stored.BossKey.Should().Be(PetSettings.Default.BossKey);
        _viewModel.BossKeyText.Should().Be("Ctrl+Alt+H");
        _viewModel.BossKeyError.Should().Contain("Ctrl+Shift+F12").And.Contain("already in use");
    }

    /// <summary>
    /// A later working boss key clears the earlier message.
    /// </summary>
    [Fact]
    public async Task ApplyBossKey_WorkingAfterTaken_ClearsMessage()
    {
        // Arrange
        await CreateAsync();
        _hotkeys.Taken.Add(OtherKey);
        _viewModel.SetBossKey(OtherKey);
        await _viewModel.TrySaveAsync();
        var another = new HotkeyGesture(HotkeyModifiers.Alt, 0x71);

        // Act
        _viewModel.SetBossKey(another);
        await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.BossKeyError.Should().BeEmpty();
        _settings.Current.BossKey.Should().Be(another);
    }

    /// <summary>
    /// Entering the shortcut that is already set changes nothing.
    /// </summary>
    [Fact]
    public async Task ApplyBossKey_SameKey_DoesNothing()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SetBossKey(PetSettings.Default.BossKey!.Value);
        await _viewModel.TrySaveAsync();

        // Assert
        _store.SaveCount.Should().Be(0);
        _hotkeys.Registrations.Should().HaveCount(1);
    }

    /// <summary>
    /// Keys that cannot be a boss key are explained.
    /// </summary>
    [Fact]
    public async Task ReportBossKeyRejected_ShowsMessage()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ReportBossKeyRejected();

        // Assert
        _viewModel.BossKeyError.Should().NotBeEmpty();
    }

    /// <summary>
    /// If the boss key from the settings could not be registered at startup the tab says so at once.
    /// </summary>
    [Fact]
    public async Task Constructor_BossKeyTakenAtStartup_ShowsMessage()
    {
        // Arrange
        _hotkeys.Taken.Add(PetSettings.Default.BossKey!.Value);

        // Act
        await CreateAsync();

        // Assert
        _viewModel.BossKeyError.Should().Contain("Ctrl+Alt+H").And.Contain("already in use");
    }
}

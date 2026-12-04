using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// The draft of unsaved changes: saving, reverting and what follows changes made elsewhere.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// Changing an entry only edits the draft: nothing is applied or stored before saving.
    /// </summary>
    [Fact]
    public async Task ChatterEnabled_SetBeforeSave_ChangesNothingYet()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChatterEnabled = false;

        // Assert
        _settings.Current.ChatterEnabled.Should().BeTrue();
        _store.SaveCount.Should().Be(0);
        _viewModel.HasUnsavedChanges.Should().BeTrue();
        _viewModel.CanSave.Should().BeTrue();
        _viewModel.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    /// <summary>
    /// A new tab has nothing to save.
    /// </summary>
    [Fact]
    public async Task Constructor_Fresh_HasNothingToSave()
    {
        // Act
        await CreateAsync();

        // Assert
        _viewModel.HasUnsavedChanges.Should().BeFalse();
        _viewModel.CanSave.Should().BeFalse();
        _viewModel.SaveCommand.CanExecute(null).Should().BeFalse();
    }

    /// <summary>
    /// Changing an entry back to what is saved leaves nothing to save.
    /// </summary>
    [Fact]
    public async Task ChatterEnabled_BackToSavedValue_HasNothingToSave()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChatterEnabled = false;
        _viewModel.ChatterEnabled = true;

        // Assert
        _viewModel.HasUnsavedChanges.Should().BeFalse();
    }

    /// <summary>
    /// The save command saves the draft.
    /// </summary>
    [Fact]
    public async Task SaveCommand_Executed_SavesTheDraft()
    {
        // Arrange
        await CreateAsync();
        _viewModel.AutoCheckUpdates = false;

        // Act
        await _viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _settings.Current.AutoCheckUpdates.Should().BeFalse();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
    }

    /// <summary>
    /// Reverting shows the saved values again in every entry that was edited, and clears the explanations.
    /// </summary>
    [Fact]
    public async Task Revert_AfterEdits_ShowsSavedValuesAgain()
    {
        // Arrange
        await CreateAsync();
        var toggle = _viewModel.Scenarios.Single(item => item.State == PetState.GitPush);
        _viewModel.SelectedSize = PetSize.Large;
        _viewModel.SedentaryText = "abc";
        _viewModel.MeetingProcessesText = "Zoom\r\nWeixin";
        toggle.IsEnabled = false;
        _viewModel.AutoStart = true;

        // Act
        _viewModel.RevertCommand.Execute(null);

        // Assert
        _viewModel.SelectedSize.Should().Be(PetSettings.Default.Size);
        _viewModel.SedentaryText.Should().Be("45");
        _viewModel.TimingError.Should().BeEmpty();
        _viewModel.MeetingProcessesError.Should().BeEmpty();
        _viewModel.MeetingProcessesText.Should().Be(string.Join(Environment.NewLine, PetSettings.DefaultMeetingProcesses));
        toggle.IsEnabled.Should().BeTrue();
        _viewModel.AutoStart.Should().BeFalse();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
        _store.SaveCount.Should().Be(0);
    }

    /// <summary>
    /// An entry that cannot be saved blocks the save command until it is fixed, and keeps what was typed.
    /// </summary>
    [Fact]
    public async Task SaveCommand_InvalidEntry_CannotExecuteUntilFixed()
    {
        // Arrange
        await CreateAsync();
        _viewModel.ChatterEnabled = false;

        // Act
        _viewModel.SleepText = "abc";
        var whileInvalid = _viewModel.SaveCommand.CanExecute(null);
        var shown = _viewModel.SleepText;
        _viewModel.SleepText = "10";

        // Assert
        whileInvalid.Should().BeFalse();
        shown.Should().Be("abc");
        _viewModel.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    /// <summary>
    /// A change made elsewhere reaches the entries the user has not edited, and leaves the edited ones.
    /// </summary>
    [Fact]
    public async Task SelectedSize_SettingsChangedElsewhere_FollowsUntouchedEntriesAndKeepsEditedOnes()
    {
        // Arrange
        await CreateAsync();
        _viewModel.SelectedSize = PetSize.Large;

        // Act
        await _settings.UpdateAsync(settings => settings with { Size = PetSize.Small, AutoCheckUpdates = false }, TestContext.Current.CancellationToken);

        // Assert
        _viewModel.AutoCheckUpdates.Should().BeFalse();
        _viewModel.SelectedSize.Should().Be(PetSize.Large);
        _viewModel.HasUnsavedChanges.Should().BeTrue();
    }

    /// <summary>
    /// An entry that cannot be saved still counts as an unsaved change, so it can be reverted and closing asks about it.
    /// </summary>
    [Fact]
    public async Task SleepText_InvalidEntryOnly_CountsAsUnsavedAndCanBeReverted()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SleepText = "0";
        var whileInvalid = _viewModel.HasUnsavedChanges;
        _viewModel.RevertCommand.Execute(null);

        // Assert
        whileInvalid.Should().BeTrue();
        _viewModel.CanSave.Should().BeFalse();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
        _viewModel.SleepText.Should().Be("5");
        _viewModel.TimingError.Should().BeEmpty();
    }

    /// <summary>
    /// The note about names removed from the process lists at startup comes back when the edited lists are reverted.
    /// </summary>
    [Fact]
    public async Task Revert_AfterEditingAListWithRemovedNames_ShowsTheNoticeAgain()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom", "My Chat"] };
        await CreateAsync();
        var noticeAtStart = _viewModel.ProcessListNotice;
        _viewModel.MeetingProcessesText = "Teams";
        var noticeAfterEdit = _viewModel.ProcessListNotice;

        // Act
        _viewModel.RevertCommand.Execute(null);

        // Assert
        noticeAtStart.Should().Contain("My Chat");
        noticeAfterEdit.Should().NotContain("My Chat");
        _viewModel.ProcessListNotice.Should().Be(noticeAtStart);
    }

    /// <summary>
    /// When no boss key was ever registered and the new one is refused, the settings go back to the previous key and not
    /// to the refused one.
    /// </summary>
    [Fact]
    public async Task Save_BossKeyTakenAndNoneRegisteredBefore_GoesBackToThePreviousKey()
    {
        // Arrange
        _hotkeys.Taken.Add(PetSettings.Default.BossKey!.Value);
        _hotkeys.Taken.Add(OtherKey);
        await CreateAsync();
        _viewModel.SetBossKey(OtherKey);

        // Act
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.BossKey.Should().Be(PetSettings.Default.BossKey);
        _store.Stored.BossKey.Should().Be(PetSettings.Default.BossKey);
        _viewModel.BossKeyText.Should().Be("Ctrl+Alt+H");
        _viewModel.BossKeyError.Should().Contain("Ctrl+Shift+F12");
    }

    /// <summary>
    /// A boss key that could not be registered at startup is cleared with its message, and nothing is kept.
    /// </summary>
    [Fact]
    public async Task ClearBossKey_AfterStartupFailure_ClearsMessageAndStoresNone()
    {
        // Arrange
        _hotkeys.Taken.Add(PetSettings.Default.BossKey!.Value);
        await CreateAsync();
        var messageAtStart = _viewModel.BossKeyError;

        // Act
        _viewModel.ClearBossKeyCommand.Execute(null);
        await _viewModel.TrySaveAsync();

        // Assert
        messageAtStart.Should().NotBeEmpty();
        _viewModel.BossKeyError.Should().BeEmpty();
        _settings.Current.BossKey.Should().BeNull();
        _store.Stored.BossKey.Should().BeNull();
    }

    /// <summary>
    /// When there was no boss key and the new one is refused, the setting stays empty and the reason is shown.
    /// </summary>
    [Fact]
    public async Task Save_NoBossKeyBeforeAndNewOneTaken_StaysEmptyAndExplains()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { BossKey = null };
        _hotkeys.Taken.Add(OtherKey);
        await CreateAsync();
        _viewModel.SetBossKey(OtherKey);

        // Act
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.BossKey.Should().BeNull();
        _store.Stored.BossKey.Should().BeNull();
        _viewModel.BossKeyText.Should().BeEmpty();
        _viewModel.BossKeyError.Should().Contain("Ctrl+Shift+F12").And.Contain("already in use");
    }

    /// <summary>
    /// A failure to write the corrected boss key is reported too, not only the failure of the first write.
    /// </summary>
    [Fact]
    public async Task Save_BossKeyTakenAndCorrectionNotWritten_ShowsSaveError()
    {
        // Arrange
        await CreateAsync();
        _hotkeys.Taken.Add(OtherKey);
        _viewModel.SetBossKey(OtherKey);
        _store.FailSavesAfter = 1;

        // Act
        await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.SaveError.Should().Contain(Strings.ErrorFileInUse);
        _viewModel.BossKeyError.Should().Contain("already in use");
    }

    /// <summary>
    /// A setting changed elsewhere does not rewrite a box whose text already means the value, so typing is not disturbed.
    /// </summary>
    [Fact]
    public async Task MeetingProcessesText_SettingsChangedElsewhere_KeepsWhatIsBeingTyped()
    {
        // Arrange
        await CreateAsync();
        _viewModel.MeetingProcessesText = "Zoom\r\n";
        _viewModel.SleepText = " 12 ";

        // Act
        await _settings.UpdateAsync(settings => settings with { AutoCheckUpdates = false }, TestContext.Current.CancellationToken);

        // Assert
        _viewModel.MeetingProcessesText.Should().Be("Zoom\r\n");
        _viewModel.SleepText.Should().Be(" 12 ");
        _viewModel.AutoCheckUpdates.Should().BeFalse();
    }

    /// <summary>
    /// A box is rewritten when a change made elsewhere gives its entry another value.
    /// </summary>
    [Fact]
    public async Task SleepText_SettingsChangedElsewhereToAnotherValue_ShowsTheNewValue()
    {
        // Arrange
        await CreateAsync();

        // Act
        await _settings.UpdateAsync(settings => settings with { SleepAfter = TimeSpan.FromMinutes(20) }, TestContext.Current.CancellationToken);

        // Assert
        _viewModel.SleepText.Should().Be("20");
    }

    /// <summary>
    /// The boss key is only taken into the draft until saving; the system is not asked before.
    /// </summary>
    [Fact]
    public async Task SetBossKey_BeforeSave_DoesNotRegisterIt()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.SetBossKey(OtherKey);

        // Assert
        _viewModel.BossKeyText.Should().Be("Ctrl+Shift+F12");
        _viewModel.HasUnsavedChanges.Should().BeTrue();
        _hotkeys.Registrations.Should().NotContain(OtherKey);
        _settings.Current.BossKey.Should().Be(PetSettings.Default.BossKey);
    }

    /// <summary>
    /// When the boss key is refused the other changes are still saved.
    /// </summary>
    [Fact]
    public async Task Save_BossKeyTaken_StillSavesTheOtherChanges()
    {
        // Arrange
        await CreateAsync();
        _hotkeys.Taken.Add(OtherKey);
        _viewModel.ChatterEnabled = false;
        _viewModel.SetBossKey(OtherKey);

        // Act
        var saved = await _viewModel.TrySaveAsync();

        // Assert
        saved.Should().BeFalse();
        _settings.Current.ChatterEnabled.Should().BeFalse();
        _settings.Current.BossKey.Should().Be(PetSettings.Default.BossKey);
        _viewModel.BossKeyError.Should().Contain("already in use");
        _viewModel.BossKeyText.Should().Be("Ctrl+Alt+H");
    }

    /// <summary>
    /// The start-at-sign-in switch is only passed to the system when saving, and counts as an unsaved change.
    /// </summary>
    [Fact]
    public async Task AutoStart_SwitchedBeforeSave_IsNotPassedToSystemYet()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.AutoStart = true;

        // Assert
        _autoStart.Enabled.Should().BeFalse();
        _viewModel.HasUnsavedChanges.Should().BeTrue();
        _viewModel.CanSave.Should().BeTrue();
    }

    /// <summary>
    /// A start-at-sign-in switch the system refuses does not stop the other changes from being saved.
    /// </summary>
    [Fact]
    public async Task Save_AutoStartRefused_StillSavesTheOtherChanges()
    {
        // Arrange
        await CreateAsync();
        _autoStart.Refusal = "policy forbids it";
        _viewModel.AutoStart = true;
        _viewModel.ChatterEnabled = false;

        // Act
        var saved = await _viewModel.TrySaveAsync();

        // Assert
        saved.Should().BeFalse();
        _settings.Current.ChatterEnabled.Should().BeFalse();
        _viewModel.AutoStart.Should().BeFalse();
        _viewModel.AutoStartError.Should().Contain("policy forbids it");
    }
}

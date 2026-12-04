using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Strolling, reactions, updates, automatic pet change and the time the working day ends.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// The choice to let the pet stroll while it is busy is shown from the stored settings (on by default) and stored
    /// when changed.
    /// </summary>
    [Fact]
    public async Task StrollWhileBusy_Changed_IsStored()
    {
        // Arrange
        await CreateAsync();
        var shownAtStart = _viewModel.StrollWhileBusy;

        // Act
        _viewModel.StrollWhileBusy = false;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().BeTrue();
        _settings.Current.StrollWhileBusy.Should().BeFalse();
    }

    /// <summary>
    /// The choice to react to clicks is shown from the stored settings (on by default) and stored when changed.
    /// </summary>
    [Fact]
    public async Task InteractionReactions_Changed_IsStored()
    {
        // Arrange
        await CreateAsync();
        var shownAtStart = _viewModel.InteractionReactions;

        // Act
        _viewModel.InteractionReactions = false;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().BeTrue();
        _settings.Current.InteractionReactions.Should().BeFalse();
    }

    /// <summary>
    /// The choice to look for updates by itself is shown from the stored settings (on by default) and stored when
    /// changed.
    /// </summary>
    [Fact]
    public async Task AutoCheckUpdates_Changed_IsStored()
    {
        // Arrange
        await CreateAsync();
        var shownAtStart = _viewModel.AutoCheckUpdates;

        // Act
        _viewModel.AutoCheckUpdates = false;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().BeTrue();
        _settings.Current.AutoCheckUpdates.Should().BeFalse();
    }

    /// <summary>
    /// Changing the pet by itself is shown off at start, and the choice and the interval are stored when saved.
    /// </summary>
    [Fact]
    public async Task AutoSwitchPet_Chosen_IsStored()
    {
        // Arrange
        await CreateAsync();
        var shownAtStart = _viewModel.AutoSwitchPet;

        // Act
        _viewModel.AutoSwitchPet = true;
        _viewModel.SelectedAutoSwitchInterval = TimeSpan.FromHours(2);
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().BeFalse();
        _settings.Current.AutoSwitchPet.Should().BeTrue();
        _settings.Current.AutoSwitchPetInterval.Should().Be(TimeSpan.FromHours(2));
    }

    /// <summary>
    /// The list of intervals holds the ones the settings allow, each with a name.
    /// </summary>
    [Fact]
    public async Task AutoSwitchIntervals_List_MatchesAllowedIntervals()
    {
        // Arrange
        await CreateAsync();

        // Assert
        _viewModel.AutoSwitchIntervals.Select(option => option.Value).Should().Equal(PetSettings.AutoSwitchIntervals);
        _viewModel.AutoSwitchIntervals.Should().OnlyContain(option => option.Label.Length > 0);
    }

    /// <summary>
    /// The end of the working day is shown as an hour and a minute, and a chosen hour or minute is applied.
    /// </summary>
    [Fact]
    public async Task ClockOutTime_Chosen_IsApplied()
    {
        // Arrange
        await CreateAsync();
        var hourAtStart = _viewModel.ClockOutHour;
        var minuteAtStart = _viewModel.ClockOutMinute;

        // Act
        _viewModel.ClockOutHour = 17;
        _viewModel.ClockOutMinute = 30;
        await _viewModel.TrySaveAsync();

        // Assert
        hourAtStart.Should().Be(18);
        minuteAtStart.Should().Be(0);
        _settings.Current.ClockOutTime.Should().Be(new TimeSpan(17, 30, 0));
    }

    /// <summary>
    /// The hours to choose from cover the whole day and the minutes are every ten minutes.
    /// </summary>
    [Fact]
    public async Task ClockOutChoices_Listed_HoursAllDayAndMinutesEveryTen()
    {
        // Arrange
        await CreateAsync();

        // Assert
        _viewModel.HourChoices.Should().Equal(Enumerable.Range(0, 24));
        _viewModel.MinuteChoices.Should().Equal(0, 10, 20, 30, 40, 50);
    }

    /// <summary>
    /// A minute left over from an older version of the settings stays shown and chosen.
    /// </summary>
    [Fact]
    public async Task ClockOutChoices_MinuteOffTheGrid_IsKept()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { ClockOutTime = new TimeSpan(17, 35, 0) };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.MinuteChoices.Should().Equal(0, 10, 20, 30, 35, 40, 50);
        _viewModel.ClockOutMinute.Should().Be(35);
    }

    /// <summary>
    /// Showing the settings again after another change keeps the same list of minutes, as replacing it would clear the
    /// choice shown in the box.
    /// </summary>
    [Fact]
    public async Task ClockOutChoices_OtherSettingChanges_KeepsTheSameList()
    {
        // Arrange
        await CreateAsync();
        var before = _viewModel.MinuteChoices;

        // Act
        _viewModel.ChatterEnabled = false;

        // Assert
        _viewModel.MinuteChoices.Should().BeSameAs(before);
    }

    /// <summary>
    /// The same process in two lists of the draft is refused for the list edited last, and saving waits for a fix.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_ClashWithMeetingDraft_IsRefusedAndBlocksSaving()
    {
        // Arrange
        await CreateAsync();
        _viewModel.MeetingProcessesText = "Zoom\r\nSignal";

        // Act
        _viewModel.ChatProcessesText = "Weixin\r\nSignal";
        var saved = await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.ChatProcessesError.Should().Contain("Signal");
        _viewModel.CanSave.Should().BeFalse();
        saved.Should().BeFalse();
        _store.SaveCount.Should().Be(0);
    }

    /// <summary>
    /// An update that finishes after a newer, invalid edit does not wipe the explanation of that edit.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_EarlierUpdateFinishesLate_KeepsErrorOfNewerEdit()
    {
        // Arrange
        await CreateAsync();
        var release = new TaskCompletionSource();
        _store.SaveBlocker = release.Task;
        _viewModel.ChatterEnabled = false;
        _viewModel.ChatProcessesText = "Weixin";

        // Act
        _viewModel.ChatProcessesText = "Weixin\r\nMy Chat";
        release.SetResult();
        await WaitUntilAsync(() => _settings.Current.ChatProcesses.SequenceEqual(["Weixin"]));

        // Assert
        _viewModel.ChatProcessesError.Should().Contain("My Chat");
    }

    /// <summary>
    /// When the settings failed to load nothing is applied, so nothing is said about the list either.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_SettingsFailedToLoad_NoErrorAndNothingApplied()
    {
        // Arrange
        _store.LoadException = new IOException("broken");
        await CreateAsync();

        // Act
        _viewModel.ChatProcessesText = "Weixin\r\nSignal";

        // Assert
        _viewModel.ChatProcessesError.Should().BeEmpty();
        _settings.Current.ChatProcesses.Should().Equal(PetSettings.DefaultChatProcesses);
    }

    /// <summary>
    /// What was taken out of the lists at load is explained in the tab.
    /// </summary>
    [Fact]
    public async Task Constructor_NamesTakenOutAtLoad_AreExplained()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom", "My Meeting"], BlacklistedProcesses = ["zoom", "Game"] };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.ProcessListNotice.Should().Contain("My Meeting").And.Contain("zoom");
    }

    /// <summary>
    /// Nothing is said when nothing was taken out.
    /// </summary>
    [Fact]
    public async Task Constructor_NothingTakenOut_NoNotice()
    {
        // Act
        await CreateAsync();

        // Assert
        _viewModel.ProcessListNotice.Should().BeEmpty();
    }

    /// <summary>
    /// The note about names taken out at load goes on listing the lists the user has not edited, and drops the one that
    /// was edited.
    /// </summary>
    [Fact]
    public async Task ProcessListNotice_ListEdited_DropsOnlyThatListsNames()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom", "My Meeting"], DevProcesses = ["Code", "My Editor"] };
        await CreateAsync();
        var before = _viewModel.ProcessListNotice;

        // Act
        _viewModel.MeetingProcessesText = "Teams";

        // Assert
        before.Should().Contain("My Meeting").And.Contain("My Editor");
        _viewModel.ProcessListNotice.Should().Contain("My Editor").And.NotContain("My Meeting");
    }

    /// <summary>
    /// Editing the list a name stayed in also drops that name from the note, as it may no longer be in it.
    /// </summary>
    [Fact]
    public async Task ProcessListNotice_KeptInListEdited_DropsTheName()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom"], BlacklistedProcesses = ["zoom", "Game"] };
        await CreateAsync();
        var before = _viewModel.ProcessListNotice;

        // Act
        _viewModel.MeetingProcessesText = "Teams";

        // Assert
        before.Should().Contain("zoom");
        _viewModel.ProcessListNotice.Should().BeEmpty();
    }

    /// <summary>
    /// Once every list that lost names has been edited the note is gone.
    /// </summary>
    [Fact]
    public async Task ProcessListNotice_AllAffectedListsEdited_IsEmpty()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom", "My Meeting"] };
        await CreateAsync();

        // Act
        _viewModel.MeetingProcessesText = "Teams";

        // Assert
        _viewModel.ProcessListNotice.Should().BeEmpty();
    }

    /// <summary>
    /// Editing a list that lost nothing leaves the note as it is.
    /// </summary>
    [Fact]
    public async Task ProcessListNotice_UnrelatedListEdited_IsKept()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom", "My Meeting"] };
        await CreateAsync();
        var before = _viewModel.ProcessListNotice;

        // Act
        _viewModel.ChatProcessesText = "Weixin";

        // Assert
        _viewModel.ProcessListNotice.Should().Be(before).And.NotBeEmpty();
    }
}

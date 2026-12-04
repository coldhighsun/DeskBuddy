using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// The lists of programs the pet recognizes, and what happens when they clash.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// The list of meeting applications is shown, and an edit is split into lines, cleaned up and shown back.
    /// </summary>
    [Fact]
    public async Task MeetingProcesses_Edited_IsCleanedAndShownBack()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { MeetingProcesses = ["Zoom"] };
        await CreateAsync();
        var shownAtStart = _viewModel.MeetingProcessesText;

        // Act
        _viewModel.MeetingProcessesText = "Zoom.exe\r\n  Slack \n\n slack\r\n";
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be("Zoom");
        _settings.Current.MeetingProcesses.Should().Equal("Zoom", "Slack");
        _viewModel.MeetingProcessesText.Should().Be($"Zoom{Environment.NewLine}Slack");
    }

    /// <summary>
    /// The list of chat applications is shown, and an edit is split into lines, cleaned up and shown back.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_Edited_IsCleanedAndShownBack()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { ChatProcesses = ["Weixin"] };
        await CreateAsync();
        var shownAtStart = _viewModel.ChatProcessesText;

        // Act
        _viewModel.ChatProcessesText = "Weixin.exe\r\n  Signal \n\n signal\r\n";
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be("Weixin");
        _settings.Current.ChatProcesses.Should().Equal("Weixin", "Signal");
        _viewModel.ChatProcessesText.Should().Be($"Weixin{Environment.NewLine}Signal");
    }

    /// <summary>
    /// A process name with a space in it is not applied and the reason is shown.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_NameWithSpace_IsNotAppliedAndExplained()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChatProcessesText = "Weixin\r\nMy Chat";

        // Assert
        _settings.Current.ChatProcesses.Should().Equal(PetSettings.DefaultChatProcesses);
        _viewModel.ChatProcessesError.Should().Contain("My Chat");
    }

    /// <summary>
    /// A process that is already in another list is not applied and the reason is shown.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_NameInAnotherList_IsNotAppliedAndExplained()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChatProcessesText = "Weixin\r\nzoom";

        // Assert
        _settings.Current.ChatProcesses.Should().Equal(PetSettings.DefaultChatProcesses);
        _viewModel.ChatProcessesError.Should().Contain("zoom");
    }

    /// <summary>
    /// Fixing the text applies the list and clears the explanation.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_FixedAfterError_IsAppliedAndErrorCleared()
    {
        // Arrange
        await CreateAsync();
        _viewModel.ChatProcessesText = "Weixin\r\nMy Chat";

        // Act
        _viewModel.ChatProcessesText = "Weixin";
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.ChatProcesses.Should().Equal("Weixin");
        _viewModel.ChatProcessesError.Should().BeEmpty();
    }

    /// <summary>
    /// A list held back by an error keeps what the user typed while other settings change.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_HeldBackByError_KeepsTextWhenOtherSettingChanges()
    {
        // Arrange
        await CreateAsync();
        _viewModel.ChatProcessesText = "Weixin\r\nMy Chat";

        // Act
        _viewModel.ChatterEnabled = false;

        // Assert
        _viewModel.ChatProcessesText.Should().Be("Weixin\r\nMy Chat");
    }

    /// <summary>
    /// Removing a process from the list it clashes with lets the held-back list through.
    /// </summary>
    [Fact]
    public async Task MeetingProcesses_ClashRemovedFromOtherList_IsAppliedAfterwards()
    {
        // Arrange
        await CreateAsync();
        _viewModel.MeetingProcessesText = "Zoom\r\nWeixin";
        var errorBefore = _viewModel.MeetingProcessesError;

        // Act
        _viewModel.ChatProcessesText = "WhatsApp";
        await _viewModel.TrySaveAsync();

        // Assert
        errorBefore.Should().NotBeEmpty();
        _viewModel.MeetingProcessesError.Should().BeEmpty();
        _settings.Current.MeetingProcesses.Should().Equal("Zoom", "Weixin");
    }

    /// <summary>
    /// A list held back by a clash is accepted once the other list drops the name, even if that list is then edited
    /// again into something invalid.
    /// </summary>
    [Fact]
    public async Task ChatProcesses_EditedAwayFromClash_ReleasesHeldBackMeetingList()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { ChatProcesses = ["Signal"] };
        await CreateAsync();
        _viewModel.MeetingProcessesText = "Zoom\r\nSignal";
        var heldBack = _viewModel.MeetingProcessesError;

        // Act
        _viewModel.ChatProcessesText = "Weixin";
        _viewModel.ChatProcessesText = "Weixin\r\nMy Chat";
        _viewModel.ChatProcessesText = "Weixin";
        await _viewModel.TrySaveAsync();

        // Assert
        heldBack.Should().NotBeEmpty();
        _viewModel.MeetingProcessesError.Should().BeEmpty();
        _settings.Current.MeetingProcesses.Should().Equal("Zoom", "Signal");
        _settings.Current.ChatProcesses.Should().Equal("Weixin");
    }
}

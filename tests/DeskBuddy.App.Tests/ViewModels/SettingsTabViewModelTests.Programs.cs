using System.Globalization;
using DeskBuddy.App.Resources;
using DeskBuddy.App.ViewModels;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// The programs table: one entry per program and the state the pet shows while it is in front.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// Settings with no program anywhere, so a test sees only the programs it adds.
    /// </summary>
    private static readonly PetSettings NoPrograms = PetSettings.Default with
    {
        Rules = [],
        BlacklistedProcesses = [],
    };

    /// <summary>
    /// Fills in the form below the table and presses its button.
    /// </summary>
    /// <param name="process">The program as typed.</param>
    /// <param name="state">The state.</param>
    private void AddProgramRow(string process, PetState state)
    {
        _viewModel.NewProgramState = state;
        _viewModel.NewProgramText = process;
        _viewModel.AddProgramCommand.Execute(null);
    }

    /// <summary>
    /// The programs of the saved settings are shown in the order of the rules.
    /// </summary>
    [Fact]
    public async Task Programs_SavedSettings_AreShownInOrder()
    {
        // Arrange
        _store.Stored = NoPrograms with
        {
            Rules = [new ScenarioRule("Code", PetState.Coding), new ScenarioRule("Zoom", PetState.Meeting), new ScenarioRule("QQ", PetState.Chatting), new ScenarioRule("Figma", PetState.Focus)],
        };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.Programs.Select(row => (row.Process, row.State)).Should().Equal(
            ("Code", PetState.Coding),
            ("Zoom", PetState.Meeting),
            ("QQ", PetState.Chatting),
            ("Figma", PetState.Focus));
    }

    /// <summary>
    /// The programs are grouped by state in the order of the states, and a state without programs has no group.
    /// </summary>
    [Fact]
    public async Task ProgramGroups_SavedSettings_AreGroupedByStateAndSkipEmptyStates()
    {
        // Arrange
        _store.Stored = NoPrograms with
        {
            Rules = [new ScenarioRule("Code", PetState.Coding), new ScenarioRule("zed", PetState.Coding), new ScenarioRule("QQ", PetState.Chatting), new ScenarioRule("Figma", PetState.Focus)],
        };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.ProgramGroups.Select(group => group.Option.Value).Should().Equal(PetState.Coding, PetState.Chatting, PetState.Focus);
        _viewModel.ProgramGroups[0].Items.Select(row => row.Process).Should().Equal("Code", "zed");
        _viewModel.ProgramGroups.Should().OnlyContain(group => group.Option.Glyph.Length == 1);
    }

    /// <summary>
    /// Each program is saved as a rule, in the order it was added, and reaches the list of its state.
    /// </summary>
    [Fact]
    public async Task Programs_Added_AreSavedAsRules()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();

        // Act
        AddProgramRow("Code.exe", PetState.Coding);
        AddProgramRow("  zed ", PetState.Coding);
        AddProgramRow("Teams", PetState.Meeting);
        AddProgramRow("Signal", PetState.Chatting);
        AddProgramRow("Figma", PetState.Reading);
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.Rules.Should().Equal(new ScenarioRule("Code", PetState.Coding), new ScenarioRule("zed", PetState.Coding), new ScenarioRule("Teams", PetState.Meeting), new ScenarioRule("Signal", PetState.Chatting), new ScenarioRule("Figma", PetState.Reading));
        _settings.Current.ProcessesFor(PetState.Coding).Should().Equal("Code", "zed");
    }

    /// <summary>
    /// A program that was added shows under its state and the form is emptied for the next one.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_ValidProgram_ShowsItInItsGroupAndEmptiesTheForm()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();

        // Act
        AddProgramRow("Figma", PetState.Focus);

        // Assert
        _viewModel.ProgramGroups.Should().ContainSingle().Which.Items.Should().ContainSingle().Which.Process.Should().Be("Figma");
        _viewModel.NewProgramText.Should().BeEmpty();
        _viewModel.NewProgramError.Should().BeEmpty();
        _viewModel.HasUnsavedChanges.Should().BeTrue();
    }

    /// <summary>
    /// Nothing can be added while the form is empty.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_NothingTyped_CannotExecute()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.NewProgramText = "   ";

        // Assert
        _viewModel.AddProgramCommand.CanExecute(null).Should().BeFalse();
    }

    /// <summary>
    /// A name with a space is explained under the form and not added.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_NameWithSpace_IsExplainedAndNotAdded()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();

        // Act
        AddProgramRow("My App", PetState.Reading);

        // Assert
        _viewModel.NewProgramError.Should().Contain("My App");
        _viewModel.NewProgramText.Should().Be("My App");
        _viewModel.Programs.Should().BeEmpty();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
    }

    /// <summary>
    /// A program that is already in the table is explained, whatever the case, the extension or the state.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_ProgramAlreadyThere_IsExplained()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Figma", PetState.Focus)] };
        await CreateAsync();

        // Act
        AddProgramRow("figma.exe", PetState.Chatting);

        // Assert
        _viewModel.NewProgramError.Should().Contain("figma");
        _viewModel.Programs.Should().ContainSingle();
    }

    /// <summary>
    /// A program that is in the full-screen list is explained.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_ProgramInFullscreenList_IsExplained()
    {
        // Arrange
        _store.Stored = NoPrograms with { BlacklistedProcesses = ["game"] };
        await CreateAsync();

        // Act
        AddProgramRow("Game", PetState.Focus);

        // Assert
        _viewModel.NewProgramError.Should().Contain("Game");
        _viewModel.Programs.Should().BeEmpty();
    }

    /// <summary>
    /// The explanation goes away when the name is changed, as it was about the old one.
    /// </summary>
    [Fact]
    public async Task NewProgramText_ChangedAfterError_ClearsTheExplanation()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();
        AddProgramRow("My App", PetState.Reading);

        // Act
        _viewModel.NewProgramText = "MyApp";

        // Assert
        _viewModel.NewProgramError.Should().BeEmpty();
    }

    /// <summary>
    /// More programs than there may be are refused.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_MoreRulesThanAllowed_IsExplained()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();
        for (var i = 0; i < ScenarioRule.MaxRules; i++)
        {
            AddProgramRow($"app{i}", PetState.Focus);
        }

        // Act
        AddProgramRow("one-too-many", PetState.Reading);

        // Assert
        _viewModel.NewProgramError.Should().Contain("one-too-many");
        _viewModel.Programs.Should().HaveCount(ScenarioRule.MaxRules);
    }

    /// <summary>
    /// A full-screen entry that is a program of the table is refused, and let through once the program is removed.
    /// </summary>
    [Fact]
    public async Task BlacklistText_ProgramOfTheTable_IsRefusedUntilTheProgramIsRemoved()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Figma", PetState.Focus)] };
        await CreateAsync();

        // Act
        _viewModel.BlacklistText = "Figma";
        var errorWhileThere = _viewModel.BlacklistError;
        _viewModel.Programs[0].RemoveCommand.Execute(null);
        await _viewModel.TrySaveAsync();

        // Assert
        errorWhileThere.Should().Contain("Figma");
        _viewModel.BlacklistError.Should().BeEmpty();
        _settings.Current.BlacklistedProcesses.Should().Equal("Figma");
    }

    /// <summary>
    /// A full-screen entry that is a program of another state is refused too.
    /// </summary>
    [Fact]
    public async Task BlacklistText_ProgramOfAnotherState_IsRefused()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Signal", PetState.Chatting)] };
        await CreateAsync();

        // Act
        _viewModel.BlacklistText = "Signal";

        // Assert
        _viewModel.BlacklistError.Should().Contain("Signal");
    }

    /// <summary>
    /// Removing a program takes it out of its group, and the group goes with its last program.
    /// </summary>
    [Fact]
    public async Task RemoveCommand_LastProgramOfAGroup_RemovesTheGroupAndSavesWithoutIt()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Figma", PetState.Focus), new ScenarioRule("QQ", PetState.Chatting)] };
        await CreateAsync();

        // Act
        _viewModel.Programs.Single(row => row.Process == "Figma").RemoveCommand.Execute(null);
        await _viewModel.TrySaveAsync();

        // Assert
        _viewModel.ProgramGroups.Should().ContainSingle().Which.Option.Value.Should().Be(PetState.Chatting);
        _settings.Current.Rules.Should().Equal(new ScenarioRule("QQ", PetState.Chatting));
    }

    /// <summary>
    /// Reverting puts the table back to the saved programs and empties the form.
    /// </summary>
    [Fact]
    public async Task Revert_ProgramsEdited_ShowsTheSavedProgramsAndEmptiesTheForm()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Figma", PetState.Focus)] };
        await CreateAsync();
        AddProgramRow("Extra", PetState.Reading);
        AddProgramRow("My App", PetState.Reading);

        // Act
        _viewModel.RevertCommand.Execute(null);

        // Assert
        _viewModel.Programs.Should().ContainSingle().Which.Process.Should().Be("Figma");
        _viewModel.ProgramGroups.Should().ContainSingle();
        _viewModel.NewProgramText.Should().BeEmpty();
        _viewModel.NewProgramError.Should().BeEmpty();
        _viewModel.HasUnsavedChanges.Should().BeFalse();
    }

    /// <summary>
    /// Every state a program can be given is offered, with a name and an icon.
    /// </summary>
    [Fact]
    public async Task ProgramStateChoices_EveryState_IsOfferedWithANameAndAnIcon()
    {
        // Act
        await CreateAsync();

        // Assert
        _viewModel.ProgramStateChoices.Select(choice => choice.Value).Should().Equal(ScenarioRule.AllowedStates);
        _viewModel.ProgramStateChoices.Should().OnlyContain(choice => !choice.Label.StartsWith('!') && choice.Glyph.Length == 1);
        _viewModel.ProgramStateChoices.Select(choice => choice.Glyph).Should().OnlyHaveUniqueItems();
    }

    /// <summary>
    /// A setting changed elsewhere leaves the table and what is typed in the form as they are.
    /// </summary>
    [Fact]
    public async Task Programs_SettingsChangedElsewhere_KeepsTableAndForm()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();
        AddProgramRow("Teams", PetState.Meeting);
        var row = _viewModel.Programs[0];
        _viewModel.NewProgramText = "Half typed";

        // Act
        await _settings.UpdateAsync(settings => settings with { AutoCheckUpdates = false }, TestContext.Current.CancellationToken);

        // Assert
        _viewModel.Programs.Should().ContainSingle().Which.Should().BeSameAs(row);
        _viewModel.NewProgramText.Should().Be("Half typed");
    }

    /// <summary>
    /// A name that is nothing once cleaned up, such as the extension alone, is explained and does not throw.
    /// </summary>
    [Fact]
    public async Task AddProgramCommand_ExtensionOnly_IsExplainedAndNotAdded()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();

        // Act
        AddProgramRow(" .EXE ", PetState.Focus);

        // Assert
        _viewModel.NewProgramError.Should().NotBeEmpty();
        _viewModel.Programs.Should().BeEmpty();
    }

    /// <summary>
    /// A full-screen box held back by an error keeps what was typed while another setting changes.
    /// </summary>
    [Fact]
    public async Task BlacklistText_HeldBackByError_KeepsTextWhenOtherSettingChanges()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Signal", PetState.Chatting)] };
        await CreateAsync();
        _viewModel.BlacklistText = "Game" + Environment.NewLine + "Signal";

        // Act
        _viewModel.ChatterEnabled = false;

        // Assert
        _viewModel.BlacklistText.Should().Be("Game" + Environment.NewLine + "Signal");
        _viewModel.BlacklistError.Should().NotBeEmpty();
    }

    /// <summary>
    /// A full-screen entry held back by a program of the table is released as soon as the program is removed, with no
    /// further typing.
    /// </summary>
    [Fact]
    public async Task BlacklistText_HeldBackByProgram_IsAppliedWhenTheProgramIsRemoved()
    {
        // Arrange
        _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Signal", PetState.Chatting)] };
        await CreateAsync();
        _viewModel.BlacklistText = "Signal";
        var held = _viewModel.BlacklistError;

        // Act
        _viewModel.Programs[0].RemoveCommand.Execute(null);

        // Assert
        held.Should().NotBeEmpty();
        _viewModel.BlacklistError.Should().BeEmpty();
        _viewModel.HasUnsavedChanges.Should().BeTrue();
        _viewModel.CanSave.Should().BeTrue();
    }

    /// <summary>
    /// When the interface language changes, the headings of the groups are written again in the new language.
    /// </summary>
    [Fact]
    public async Task LanguageChanged_Raised_WritesTheGroupHeadingsAgain()
    {
        // Arrange
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            _store.Stored = NoPrograms with { Rules = [new ScenarioRule("Figma", PetState.Focus)] };
            await CreateAsync();
            var before = _viewModel.ProgramGroups[0].Option.Label;

            // Act
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
            LocalizedStrings.Instance.NotifyLanguageChanged();

            // Assert
            _viewModel.ProgramGroups[0].Option.Label.Should().Be(Strings.RuleStateName(PetState.Focus)).And.NotBe(before);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>
    /// Adding a program does not drop the note about a name taken out of the full-screen list at load.
    /// </summary>
    [Fact]
    public async Task ProcessListNotice_ProgramAdded_KeepsTheNoteOfTheFullscreenList()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { BlacklistedProcesses = ["Game", "My Game"] };
        await CreateAsync();

        // Act
        AddProgramRow("Figma", PetState.Focus);

        // Assert
        _viewModel.ProcessListNotice.Should().Contain("My Game");
    }

    /// <summary>
    /// A program typed in the form and not added yet is added when the settings are saved.
    /// </summary>
    [Fact]
    public async Task TrySaveAsync_ProgramTypedButNotAdded_IsAddedAndSaved()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();
        _viewModel.NewProgramState = PetState.Focus;
        _viewModel.NewProgramText = "obs64";

        // Act
        var saved = await _viewModel.TrySaveAsync();

        // Assert
        saved.Should().BeTrue();
        _settings.Current.Rules.Should().Equal(new ScenarioRule("obs64", PetState.Focus));
        _viewModel.NewProgramText.Should().BeEmpty();
    }

    /// <summary>
    /// A program typed in the form that cannot be added stops the save and is explained under the form.
    /// </summary>
    [Fact]
    public async Task TrySaveAsync_ProgramTypedButInvalid_IsNotSavedAndIsExplained()
    {
        // Arrange
        _store.Stored = NoPrograms;
        await CreateAsync();
        _viewModel.NewProgramText = "My App";

        // Act
        var saved = await _viewModel.TrySaveAsync();

        // Assert
        saved.Should().BeFalse();
        _viewModel.NewProgramError.Should().Contain("My App");
        _store.SaveCount.Should().Be(0);
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DeskBuddy.App.ViewModels;

/// <content>
/// The programs table: the rules, one entry per program and the state the pet shows while it is in front. The table is shown in
/// groups, one for each state; programs are added with a form below it, so a program in the table is always one that
/// passed the checks.
/// </content>
public sealed partial class SettingsTabViewModel
{
    /// <summary>
    /// The key of the edit of the table in the draft.
    /// </summary>
    private const string ProgramsEditKey = "Programs";

    /// <summary>
    /// Gets the states a program can be given, with their icons and names.
    /// </summary>
    public IReadOnlyList<RuleStateOption> ProgramStateChoices { get; } =
        [.. ScenarioRule.AllowedStates.Select(state => new RuleStateOption(state, Strings.RuleStateName(state)))];

    /// <summary>
    /// Gets the programs of the table in the order of the rules.
    /// </summary>
    public ObservableCollection<ProgramRowViewModel> Programs { get; } = [];

    /// <summary>
    /// Gets the programs by state, in the order of the states; a state without programs is left out.
    /// </summary>
    public ObservableCollection<ProgramGroupViewModel> ProgramGroups { get; } = [];

    /// <summary>
    /// Gets the explanation of the table, with the most programs there may be.
    /// </summary>
    public string ProgramsHintText => string.Format(CultureInfo.CurrentCulture, Strings.ProgramsHint, ScenarioRule.MaxRules);

    /// <summary>
    /// Gets or sets the name of the program the user is adding.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddProgramCommand))]
    private string _newProgramText = string.Empty;

    /// <summary>
    /// Gets or sets the state the program being added is given.
    /// </summary>
    [ObservableProperty]
    private PetState _newProgramState = ScenarioRule.AllowedStates[0];

    /// <summary>
    /// Gets or sets why the program being added cannot be used; empty when it can.
    /// </summary>
    [ObservableProperty]
    private string _newProgramError = string.Empty;

    /// <summary>
    /// Clears the explanation when the name is changed, as it was about the old one.
    /// </summary>
    /// <param name="value">The new text.</param>
    partial void OnNewProgramTextChanged(string value)
    {
        NewProgramError = string.Empty;
    }

    /// <summary>
    /// Adds the program typed in the form, if it can be used; otherwise says why and leaves the table as it is.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddProgram))]
    private void AddProgram()
    {
        var added = new ScenarioRule(NewProgramText, NewProgramState);
        var checks = ScenarioRule.Check([.. ReadProgramRows(), added], _editor.Draft);
        var check = checks[^1];
        if (!check.IsValid)
        {
            NewProgramError = Describe(check);
            return;
        }

        Programs.Add(MakeProgramRow(ProcessListRules.Clean([added.Process])[0], added.State));
        NewProgramText = string.Empty;
        ApplyPrograms();
    }

    /// <summary>
    /// Tells whether something is typed in the form.
    /// </summary>
    /// <returns><see langword="true"/> if the name is not empty.</returns>
    private bool CanAddProgram()
    {
        return !string.IsNullOrWhiteSpace(NewProgramText);
    }

    /// <summary>
    /// Makes an entry of the table.
    /// </summary>
    /// <param name="process">The program.</param>
    /// <param name="state">The state.</param>
    /// <returns>The entry.</returns>
    private ProgramRowViewModel MakeProgramRow(string process, PetState state)
    {
        return new ProgramRowViewModel(process, state, RemoveProgramRow);
    }

    /// <summary>
    /// Takes a program away and puts the rest into the draft.
    /// </summary>
    /// <param name="row">The program to remove.</param>
    private void RemoveProgramRow(ProgramRowViewModel row)
    {
        Programs.Remove(row);
        ApplyPrograms();
    }

    /// <summary>
    /// Puts the table into the draft and shows it.
    /// </summary>
    private void ApplyPrograms()
    {
        var rows = ReadProgramRows();
        var before = _editor.Draft;
        _editor.Set(ProgramsEditKey, settings => settings with { Rules = ScenarioRule.Normalize(rows) });
        RebuildProgramGroups();

        // The notice about names taken out of the rules at load goes once they changed, and a full-screen entry held back
        // by a clash may fit now.
        if (!before.Rules.SequenceEqual(_editor.Draft.Rules))
        {
            _editedLists.Add(ProcessListKind.Rules);
        }

        UpdateProcessListNotice();
        if (_processLists[ProcessListKind.Fullscreen].GetError().Length > 0)
        {
            ApplyProcessList(ProcessListKind.Fullscreen, _processLists[ProcessListKind.Fullscreen].GetText());
        }
    }

    /// <summary>
    /// Reads the programs of the table.
    /// </summary>
    /// <returns>The programs, in the order of the table.</returns>
    private List<ScenarioRule> ReadProgramRows()
    {
        return [.. Programs.Select(row => new ScenarioRule(row.Process, row.State))];
    }

    /// <summary>
    /// Sorts the programs into groups by state, in the order of the states, leaving out states without programs.
    /// </summary>
    private void RebuildProgramGroups()
    {
        ProgramGroups.Clear();
        foreach (var option in ProgramStateChoices)
        {
            var items = Programs.Where(row => row.State == option.Value).ToList();
            if (items.Count > 0)
            {
                ProgramGroups.Add(new ProgramGroupViewModel(option, items));
            }
        }
    }

    /// <summary>
    /// Explains why a program cannot be added.
    /// </summary>
    /// <param name="check">The failed check.</param>
    /// <returns>The explanation.</returns>
    private static string Describe(ProgramCheck check)
    {
        return check.Problem switch
        {
            ProgramProblem.NoName => string.Format(CultureInfo.CurrentCulture, Strings.ProgramNoName, check.Name),
            ProgramProblem.ContainsSpace => string.Format(CultureInfo.CurrentCulture, Strings.ProcessNameHasSpace, check.Name),
            ProgramProblem.Duplicate => string.Format(CultureInfo.CurrentCulture, Strings.RuleDuplicate, check.Name),
            ProgramProblem.InFullscreenList => string.Format(
                CultureInfo.CurrentCulture, Strings.ProcessNameInOtherList, check.Name, Strings.ProcessListName(ProcessListKind.Fullscreen)),
            _ => string.Format(CultureInfo.CurrentCulture, Strings.ProgramsTooMany, check.Name, ScenarioRule.MaxRules),
        };
    }

    /// <summary>
    /// Shows the programs of the settings. The table is left as it is when it already stands for them, so nothing the user
    /// sees is rebuilt for a change made elsewhere.
    /// </summary>
    /// <param name="settings">The settings to show.</param>
    /// <param name="keepTypedText">Whether a table that already stands for the settings is kept as it is.</param>
    private void ShowPrograms(PetSettings settings, bool keepTypedText)
    {
        if (keepTypedText && ScenarioRule.Normalize(ReadProgramRows()).SequenceEqual(settings.Rules))
        {
            return;
        }

        Programs.Clear();
        foreach (var row in settings.Rules)
        {
            Programs.Add(MakeProgramRow(row.Process, row.State));
        }

        RebuildProgramGroups();
    }
}

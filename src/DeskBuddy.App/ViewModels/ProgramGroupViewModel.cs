using CommunityToolkit.Mvvm.ComponentModel;

namespace DeskBuddy.App.ViewModels;

/// <summary>
/// The programs of the table that share a state, shown under one heading.
/// </summary>
/// <param name="option">The state, with its icon and name.</param>
/// <param name="items">The programs.</param>
public sealed class ProgramGroupViewModel(RuleStateOption option, IReadOnlyList<ProgramRowViewModel> items) : ObservableObject
{
    /// <summary>
    /// Gets the state with its icon and name; the name follows the language of the interface.
    /// </summary>
    public RuleStateOption Option { get; } = option;

    /// <summary>
    /// Gets the programs of the group.
    /// </summary>
    public IReadOnlyList<ProgramRowViewModel> Items { get; } = items;
}

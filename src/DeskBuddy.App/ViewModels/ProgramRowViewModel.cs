using CommunityToolkit.Mvvm.Input;

namespace DeskBuddy.App.ViewModels;

/// <summary>
/// One program of the table as it is shown: its name and the state the pet shows while it is in front.
/// </summary>
/// <param name="process">The name of the program.</param>
/// <param name="state">The state.</param>
/// <param name="remove">Called when the user removes the program.</param>
public sealed partial class ProgramRowViewModel(string process, PetState state, Action<ProgramRowViewModel> remove)
{
    /// <summary>
    /// Gets the name of the program.
    /// </summary>
    public string Process { get; } = process;

    /// <summary>
    /// Gets the state the pet shows while the program is in front.
    /// </summary>
    public PetState State { get; } = state;

    /// <summary>
    /// Takes the program out of the table.
    /// </summary>
    [RelayCommand]
    private void Remove()
    {
        remove(this);
    }
}

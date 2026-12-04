using CommunityToolkit.Mvvm.ComponentModel;

namespace DeskBuddy.App.ViewModels;

/// <summary>
/// One choice in the list of states a program can be given.
/// </summary>
/// <param name="value">The state.</param>
/// <param name="label">The name shown to the user.</param>
public sealed partial class RuleStateOption(PetState value, string label) : ObservableObject
{
    /// <summary>
    /// Gets the state.
    /// </summary>
    public PetState Value { get; } = value;

    /// <summary>
    /// Gets the icon that stands for the state.
    /// </summary>
    public string Glyph { get; } = ProgramStateGlyphs.For(value);

    /// <summary>
    /// Gets or sets the name shown to the user, in the language of the interface.
    /// </summary>
    [ObservableProperty]
    private string _label = label;
}

namespace DeskBuddy.App.ViewModels;

/// <summary>
/// The icons that stand for the states of the programs table, as glyphs of Segoe Fluent Icons (Segoe MDL2 Assets before
/// Windows 11).
/// </summary>
public static class ProgramStateGlyphs
{
    /// <summary>
    /// Gets the glyph for a state.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>The glyph, as a one-character string; a generic one for a state without its own.</returns>
    public static string For(PetState state)
    {
        return state switch
        {
            PetState.Coding => "",
            PetState.Meeting => "",
            PetState.Chatting => "",
            PetState.Focus => "",
            PetState.Reading => "",
            PetState.Building => "",
            _ => "",
        };
    }
}

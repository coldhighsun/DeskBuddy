namespace DeskBuddy.Domain.Settings;

/// <summary>
/// What is wrong with one row of the table of rules.
/// </summary>
public enum ProgramProblem
{
    /// <summary>
    /// Nothing; the row can be used, or is empty and left out.
    /// </summary>
    None,

    /// <summary>
    /// Something was typed but no name is left once it is cleaned up, as with <c>.exe</c> alone.
    /// </summary>
    NoName,

    /// <summary>
    /// The process name contains a space.
    /// </summary>
    ContainsSpace,

    /// <summary>
    /// An earlier row has the same program.
    /// </summary>
    Duplicate,

    /// <summary>
    /// The program is in the list of full-screen programs, which means something else.
    /// </summary>
    InFullscreenList,

    /// <summary>
    /// There are more rows than <see cref="ScenarioRule.MaxRules"/>.
    /// </summary>
    TooManyRules,
}

/// <summary>
/// The outcome of checking one row.
/// </summary>
/// <param name="Problem">What is wrong, or <see cref="ProgramProblem.None"/>.</param>
/// <param name="Name">The cleaned process name the problem is about; empty if there is no problem.</param>
public readonly record struct ProgramCheck(ProgramProblem Problem, string Name = "")
{
    /// <summary>
    /// Gets a value indicating whether the row can be used.
    /// </summary>
    public bool IsValid => Problem == ProgramProblem.None;
}

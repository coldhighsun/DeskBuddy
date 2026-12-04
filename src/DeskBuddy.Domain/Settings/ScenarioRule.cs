namespace DeskBuddy.Domain.Settings;

/// <summary>
/// One rule the user made: while the named program is in front, the pet holds a state. The state is whichever the pet
/// shows for it, through the usual fallback, so a rule never needs to know which pets define it.
/// </summary>
/// <param name="Process">The name of the process, without <c>.exe</c>; compared ignoring case.</param>
/// <param name="State">The state to hold; one of <see cref="AllowedStates"/>.</param>
public sealed record ScenarioRule(string Process, PetState State)
{
    /// <summary>
    /// The most rules the user can make.
    /// </summary>
    public const int MaxRules = 20;

    /// <summary>
    /// Gets the states a rule can hold the pet in: those that last for as long as their cause does. A one-off state or one
    /// of movement (walking, falling, climbing) would clash with what the state machine does with them.
    /// </summary>
    public static IReadOnlyList<PetState> AllowedStates { get; } =
        [PetState.Focus, PetState.Coding, PetState.Reading, PetState.Building, PetState.Meeting, PetState.Chatting];

    /// <summary>
    /// Cleans up a list of rules: names are trimmed and stripped of <c>.exe</c>, rules with a blank name, a name with a
    /// space or a state that is not allowed are dropped, a program keeps its first rule, and the list is cut to
    /// <see cref="MaxRules"/>.
    /// </summary>
    /// <param name="rules">The rules as stored or entered, possibly <see langword="null"/>.</param>
    /// <returns>The valid rules, in their order.</returns>
    public static ScenarioRule[] Normalize(IReadOnlyList<ScenarioRule>? rules)
    {
        if (rules is null)
        {
            return [];
        }

        return
        [
            .. rules
                .Where(rule => rule is not null && AllowedStates.Contains(rule.State))
                .Select(rule => (Name: PetSettings.NormalizeProcessNames([rule.Process]).FirstOrDefault(), rule.State))
                .Where(item => item.Name is { } name && !name.Any(char.IsWhiteSpace))
                .Select(item => new ScenarioRule(item.Name!, item.State))
                .DistinctBy(rule => rule.Process, StringComparer.OrdinalIgnoreCase)
                .Take(MaxRules),
        ];
    }
}

namespace DeskBuddy.Domain.Settings;

/// <summary>
/// One rule: while the named program is in front, the pet holds a state. The state is whichever the pet shows for it,
/// through the usual fallback, so a rule never needs to know which pets define it.
/// </summary>
/// <param name="Process">The name of the process, without <c>.exe</c>; compared ignoring case.</param>
/// <param name="State">The state to hold; one of <see cref="AllowedStates"/>.</param>
public sealed record ScenarioRule(string Process, PetState State)
{
    /// <summary>
    /// The most rules there may be; a guard against a file gone wrong, far above what anyone needs.
    /// </summary>
    public const int MaxRules = 200;

    /// <summary>
    /// Gets the states a rule can hold the pet in, in the order they are shown: those that last for as long as their cause
    /// does. A one-off state or one of movement (walking, falling, climbing) would clash with what the state machine does
    /// with them.
    /// </summary>
    public static IReadOnlyList<PetState> AllowedStates { get; } =
        [PetState.Coding, PetState.Meeting, PetState.Chatting, PetState.Focus, PetState.Reading, PetState.Building];

    /// <summary>
    /// Cleans up a list of rules: names are trimmed and stripped of <c>.exe</c>, rules with a blank name or a state that is
    /// not allowed are dropped, a program keeps its first rule, and the list is cut to <see cref="MaxRules"/>. A name with a
    /// space in it is kept here, as <see cref="ProcessListRules.Enforce"/> reports what it takes out.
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
                .Where(item => item.Name is not null)
                .Select(item => new ScenarioRule(item.Name!, item.State))
                .DistinctBy(rule => rule.Process, StringComparer.OrdinalIgnoreCase)
                .Take(MaxRules),
        ];
    }

    /// <summary>
    /// Checks every row of a table of rules the user is making. A row that is empty is fine, as it is left out.
    /// </summary>
    /// <param name="rows">The rows as the user made them, the process names as typed.</param>
    /// <param name="settings">The settings holding the list of full-screen programs.</param>
    /// <returns>One result for each row, in the same order.</returns>
    public static IReadOnlyList<ProgramCheck> Check(IReadOnlyList<ScenarioRule> rows, PetSettings settings)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(settings);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var counted = 0;
        var results = new List<ProgramCheck>(rows.Count);
        foreach (var row in rows)
        {
            var cleaned = ProcessListRules.Clean([row.Process]);
            var name = cleaned.Count > 0 ? cleaned[0] : string.Empty;
            if (name.Length == 0)
            {
                results.Add(new ProgramCheck(string.IsNullOrWhiteSpace(row.Process) ? ProgramProblem.None : ProgramProblem.NoName, row.Process.Trim()));
            }
            else if (name.Any(char.IsWhiteSpace))
            {
                results.Add(new ProgramCheck(ProgramProblem.ContainsSpace, name));
            }
            else if (!seen.Add(name))
            {
                results.Add(new ProgramCheck(ProgramProblem.Duplicate, name));
            }
            else if (settings.BlacklistedProcesses.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                results.Add(new ProgramCheck(ProgramProblem.InFullscreenList, name));
            }
            else if (++counted > MaxRules)
            {
                results.Add(new ProgramCheck(ProgramProblem.TooManyRules, name));
            }
            else
            {
                results.Add(new ProgramCheck(ProgramProblem.None));
            }
        }

        return results;
    }
}

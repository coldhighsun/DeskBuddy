using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Domain.Scenarios;

/// <summary>
/// Which scenarios the user has switched on. Shared and updated from the settings, like the other option objects.
/// </summary>
public sealed class ScenarioSwitches
{
    /// <summary>
    /// Gets or sets a value indicating whether the pet acts out scenarios at all.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the names (see <see cref="PetState"/>) of the scenarios that are switched off.
    /// </summary>
    public IReadOnlyCollection<string> Disabled { get; set; } = [];

    /// <summary>
    /// Gets or sets the rules for the states that no detection of its own looks for: only these are held in the pet by a
    /// program in front. Replace the whole list rather than changing it, as the pet's thread reads it.
    /// </summary>
    public IReadOnlyList<ScenarioRule> Rules { get; set; } = [];

    /// <summary>
    /// Finds the state a rule holds the pet in while a program is in front.
    /// </summary>
    /// <param name="foregroundProcess">
    /// The name of the process owning the foreground window without <c>.exe</c>, or <see langword="null"/> if unknown.
    /// </param>
    /// <returns>
    /// The state of the rule for that program, ignoring case, or <see langword="null"/> if there is none or its scenario is
    /// switched off.
    /// </returns>
    public PetState? MatchRule(string? foregroundProcess)
    {
        if (foregroundProcess is null)
        {
            return null;
        }

        var rule = Rules.FirstOrDefault(rule => string.Equals(rule.Process, foregroundProcess, StringComparison.OrdinalIgnoreCase));
        return rule is not null && Allows(rule.State) ? rule.State : null;
    }

    /// <summary>
    /// Tells whether a scenario may be acted out.
    /// </summary>
    /// <param name="scenario">The scenario, identified by the state it shows.</param>
    /// <returns><see langword="true"/> if scenarios are on and this one has not been switched off.</returns>
    public bool Allows(PetState scenario)
    {
        return IsEnabled && !Disabled.Contains(scenario.ToString(), StringComparer.OrdinalIgnoreCase);
    }
}

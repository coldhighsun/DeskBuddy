using DeskBuddy.Domain.Scenarios;
using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Domain.Tests.Scenarios;

/// <summary>
/// Tests for <see cref="ScenarioSwitches"/>.
/// </summary>
public class ScenarioSwitchesTests
{
    /// <summary>
    /// Everything is allowed until the user switches something off.
    /// </summary>
    [Fact]
    public void Allows_Default_IsTrueForEveryScenario()
    {
        // Arrange
        var switches = new ScenarioSwitches();

        // Assert
        ScenarioCatalog.All.Should().OnlyContain(scenario => switches.Allows(scenario));
    }

    /// <summary>
    /// A scenario that is switched off is not allowed; the others still are.
    /// </summary>
    [Fact]
    public void Allows_ScenarioDisabled_IsFalseOnlyForThatOne()
    {
        // Arrange
        var switches = new ScenarioSwitches { Disabled = ["buildDone"] };

        // Assert
        switches.Allows(PetState.BuildDone).Should().BeFalse();
        switches.Allows(PetState.Building).Should().BeTrue();
    }

    /// <summary>
    /// With the master switch off nothing is allowed.
    /// </summary>
    [Fact]
    public void Allows_MasterSwitchOff_IsFalseForEveryScenario()
    {
        // Arrange
        var switches = new ScenarioSwitches { IsEnabled = false };

        // Assert
        ScenarioCatalog.All.Should().OnlyContain(scenario => !switches.Allows(scenario));
    }

    /// <summary>
    /// A program with a rule gives its state, whatever the case of its name.
    /// </summary>
    [Fact]
    public void MatchCustomRule_ProgramWithRule_ReturnsItsState()
    {
        // Arrange
        var switches = new ScenarioSwitches { CustomRules = [new ScenarioRule("AcroRd32", PetState.Reading)] };

        // Assert
        switches.MatchCustomRule("acrord32").Should().Be(PetState.Reading);
    }

    /// <summary>
    /// A program without a rule, or an unknown one, gives nothing.
    /// </summary>
    [Fact]
    public void MatchCustomRule_OtherOrUnknownProgram_ReturnsNull()
    {
        // Arrange
        var switches = new ScenarioSwitches { CustomRules = [new ScenarioRule("AcroRd32", PetState.Reading)] };

        // Assert
        switches.MatchCustomRule("notepad").Should().BeNull();
        switches.MatchCustomRule(null).Should().BeNull();
    }

    /// <summary>
    /// With scenarios off, or the rule's state switched off, the rule does nothing.
    /// </summary>
    [Fact]
    public void MatchCustomRule_ScenarioOffOrStateDisabled_ReturnsNull()
    {
        // Arrange
        var rules = new[] { new ScenarioRule("app", PetState.Reading) };

        // Assert
        new ScenarioSwitches { CustomRules = rules, IsEnabled = false }.MatchCustomRule("app").Should().BeNull();
        new ScenarioSwitches { CustomRules = rules, Disabled = ["Reading"] }.MatchCustomRule("app").Should().BeNull();
    }
}

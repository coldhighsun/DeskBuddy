using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Domain.Tests.Settings;

/// <summary>
/// Tests for <see cref="ScenarioRule"/> and for how settings treat the rules.
/// </summary>
public class ScenarioRuleTests
{
    /// <summary>
    /// A name is trimmed and loses <c>.exe</c>; its state is kept.
    /// </summary>
    [Fact]
    public void Normalize_NameWithSpacesAndExtension_IsCleaned()
    {
        // Act
        var rules = ScenarioRule.Normalize([new ScenarioRule("  AcroRd32.EXE ", PetState.Reading)]);

        // Assert
        rules.Should().Equal(new ScenarioRule("AcroRd32", PetState.Reading));
    }

    /// <summary>
    /// A program keeps only its first rule, whatever the case of its name.
    /// </summary>
    [Fact]
    public void Normalize_SameProgramTwice_KeepsTheFirstRule()
    {
        // Act
        var rules = ScenarioRule.Normalize([new ScenarioRule("Foo", PetState.Focus), new ScenarioRule("foo.exe", PetState.Reading)]);

        // Assert
        rules.Should().Equal(new ScenarioRule("Foo", PetState.Focus));
    }

    /// <summary>
    /// A blank name, a name with a space inside and a state that cannot be held are dropped, and the rest stay.
    /// </summary>
    [Fact]
    public void Normalize_InvalidRules_AreDroppedAndTheRestKept()
    {
        // Arrange
        var rules = new[]
        {
            new ScenarioRule("  ", PetState.Focus),
            new ScenarioRule("two words", PetState.Focus),
            new ScenarioRule("walker", PetState.Walk),
            new ScenarioRule("hop", (PetState)999),
            new ScenarioRule("good", PetState.Meeting),
        };

        // Act
        var result = ScenarioRule.Normalize(rules);

        // Assert
        result.Should().Equal(new ScenarioRule("good", PetState.Meeting));
    }

    /// <summary>
    /// A missing list is no rules, and a long one is cut to the most there may be.
    /// </summary>
    [Fact]
    public void Normalize_NullOrTooMany_IsEmptyOrCut()
    {
        // Arrange
        var many = Enumerable.Range(0, ScenarioRule.MaxRules + 5).Select(i => new ScenarioRule($"app{i}", PetState.Focus)).ToList();

        // Act & Assert
        ScenarioRule.Normalize(null).Should().BeEmpty();
        ScenarioRule.Normalize(many).Should().HaveCount(ScenarioRule.MaxRules).And.StartWith(many[0]);
    }

    /// <summary>
    /// Normalizing the settings cleans their rules too.
    /// </summary>
    [Fact]
    public void Normalize_SettingsWithBadRule_DropsIt()
    {
        // Arrange
        var settings = PetSettings.Default with { CustomRules = [new ScenarioRule("x y", PetState.Focus), new ScenarioRule("ok", PetState.Focus)] };

        // Act
        var normalized = settings.Normalize();

        // Assert
        normalized.CustomRules.Should().Equal(new ScenarioRule("ok", PetState.Focus));
    }

    /// <summary>
    /// Settings with equal rules count as equal even though the lists are different objects.
    /// </summary>
    [Fact]
    public void Equals_SameRulesInOtherLists_AreEqual()
    {
        // Arrange
        var left = PetSettings.Default with { CustomRules = [new ScenarioRule("a", PetState.Focus)] };
        var right = PetSettings.Default with { CustomRules = [new ScenarioRule("a", PetState.Focus)] };

        // Assert
        PetSettingsComparer.Instance.Equals(left, right).Should().BeTrue();
        PetSettingsComparer.Instance.GetHashCode(left).Should().Be(PetSettingsComparer.Instance.GetHashCode(right));
    }

    /// <summary>
    /// Every state a rule can hold is one the state machine may pin for as long as its cause lasts.
    /// </summary>
    [Fact]
    public void AllowedStates_Every_CanStroll()
    {
        ScenarioRule.AllowedStates.Should().OnlyContain(state => state.CanStroll());
    }
}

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
    /// A blank name, a name with a space inside and a state that cannot be held (or that has a list of its own) are dropped, and the rest stay.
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
            new ScenarioRule("good", PetState.Building),
        };

        // Act
        var result = ScenarioRule.Normalize(rules);

        // Assert
        result.Should().Equal(new ScenarioRule("two words", PetState.Focus), new ScenarioRule("good", PetState.Building));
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
        var settings = PetSettings.Default with { Rules = [new ScenarioRule("  ", PetState.Focus), new ScenarioRule("ok", PetState.Focus)] };

        // Act
        var normalized = settings.Normalize();

        // Assert
        normalized.Rules.Should().Equal(new ScenarioRule("ok", PetState.Focus));
    }

    /// <summary>
    /// Settings with equal rules count as equal even though the lists are different objects.
    /// </summary>
    [Fact]
    public void Equals_SameRulesInOtherLists_AreEqual()
    {
        // Arrange
        var left = PetSettings.Default with { Rules = [new ScenarioRule("a", PetState.Focus)] };
        var right = PetSettings.Default with { Rules = [new ScenarioRule("a", PetState.Focus)] };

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

    /// <summary>
    /// A name with a space, a program that is already a row, and a program of the full-screen list are each pointed out on
    /// their own row; an empty row is fine.
    /// </summary>
    [Fact]
    public void Check_BadRows_AreEachPointedOut()
    {
        // Arrange
        var settings = PetSettings.Default with { Rules = [], BlacklistedProcesses = ["game"] };
        ScenarioRule[] rows =
        [
            new("Code", PetState.Coding),
            new("My App", PetState.Reading),
            new("code.exe", PetState.Focus),
            new("Game", PetState.Chatting),
            new("", PetState.Meeting),
        ];

        // Act
        var checks = ScenarioRule.Check(rows, settings);

        // Assert
        checks.Select(check => check.Problem).Should().Equal(
            ProgramProblem.None,
            ProgramProblem.ContainsSpace,
            ProgramProblem.Duplicate,
            ProgramProblem.InFullscreenList,
            ProgramProblem.None);
        checks[2].Name.Should().Be("code");
    }

    /// <summary>
    /// A name that is nothing once cleaned up, such as the extension alone, is pointed out, while a blank row is fine.
    /// </summary>
    [Fact]
    public void Check_ExtensionOnly_IsPointedOutAndBlankIsNot()
    {
        // Act
        var checks = ScenarioRule.Check([new(".exe", PetState.Focus), new("  ", PetState.Focus)], PetSettings.Default);

        // Assert
        checks.Select(check => check.Problem).Should().Equal(ProgramProblem.NoName, ProgramProblem.None);
    }

    /// <summary>
    /// Rows beyond the most rules there may be are pointed out.
    /// </summary>
    [Fact]
    public void Check_MoreRowsThanAllowed_PointsOutTheExtraRow()
    {
        // Arrange
        var rows = Enumerable.Range(0, ScenarioRule.MaxRules + 1).Select(i => new ScenarioRule($"app{i}", PetState.Focus)).ToList();

        // Act
        var checks = ScenarioRule.Check(rows, PetSettings.Default);

        // Assert
        checks.Count(check => !check.IsValid).Should().Be(1);
        checks[^1].Problem.Should().Be(ProgramProblem.TooManyRules);
    }
}

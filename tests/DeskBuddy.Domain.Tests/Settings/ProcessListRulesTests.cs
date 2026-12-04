using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Domain.Tests.Settings;

/// <summary>
/// Tests for <see cref="ProcessListRules"/>.
/// </summary>
public class ProcessListRulesTests
{
    /// <summary>
    /// Typed lines are trimmed, stripped of <c>.exe</c> and de-duplicated.
    /// </summary>
    [Fact]
    public void Clean_TypedLines_AreCleanedUp()
    {
        // Act
        var names = ProcessListRules.Clean([" Weixin.exe ", "weixin", "", "Line"]);

        // Assert
        names.Should().Equal("Weixin", "Line");
    }

    /// <summary>
    /// A list of plain names that are in no rule is fine.
    /// </summary>
    [Fact]
    public void Check_PlainNamesInNoRule_IsValid()
    {
        // Act
        var check = ProcessListRules.Check(PetSettings.Default, ProcessListKind.Fullscreen, ["Game", "Player"]);

        // Assert
        check.IsValid.Should().BeTrue();
    }

    /// <summary>
    /// A name with a space in it is refused, and named.
    /// </summary>
    [Fact]
    public void Check_NameWithSpace_ContainsSpace()
    {
        // Act
        var check = ProcessListRules.Check(PetSettings.Default, ProcessListKind.Fullscreen, ["Game", "My Game"]);

        // Assert
        check.Problem.Should().Be(ProcessListProblem.ContainsSpace);
        check.Name.Should().Be("My Game");
    }

    /// <summary>
    /// A name that already has a rule is refused, ignoring case, and the rules are named.
    /// </summary>
    [Fact]
    public void Check_NameWithARule_InAnotherList()
    {
        // Act
        var check = ProcessListRules.Check(PetSettings.Default, ProcessListKind.Fullscreen, ["zoom"]);

        // Assert
        check.Problem.Should().Be(ProcessListProblem.InAnotherList);
        check.Name.Should().Be("zoom");
        check.OtherList.Should().Be(ProcessListKind.Rules);
    }

    /// <summary>
    /// The names of the rules can be read from the settings, and the list of full-screen programs replaced.
    /// </summary>
    [Fact]
    public void GetAndWith_Lists_ReadAndReplace()
    {
        // Act
        var changed = ProcessListRules.With(PetSettings.Default, ProcessListKind.Fullscreen, ["Only"]);

        // Assert
        ProcessListRules.Get(changed, ProcessListKind.Fullscreen).Should().Equal("Only");
        ProcessListRules.Get(changed, ProcessListKind.Rules).Should().Equal(PetSettings.Default.Rules.Select(rule => rule.Process));
    }

    /// <summary>
    /// The default settings put no process in both places.
    /// </summary>
    [Fact]
    public void Default_Lists_ShareNoProcess()
    {
        // Act
        var all = ProcessListRules.All.SelectMany(kind => ProcessListRules.Get(PetSettings.Default, kind)).ToList();

        // Assert
        all.Distinct(StringComparer.OrdinalIgnoreCase).Should().HaveCount(all.Count);
    }

    /// <summary>
    /// A program that has a rule and is in the list of full-screen programs stays in the rules.
    /// </summary>
    [Fact]
    public void Enforce_ProgramInRulesAndFullscreen_StaysInTheRules()
    {
        // Arrange
        var settings = PetSettings.Default with
        {
            Rules = [new ScenarioRule("Zoom", PetState.Meeting), new ScenarioRule("Code", PetState.Coding)],
            BlacklistedProcesses = ["ZOOM", "Code", "Game"],
        };

        // Act
        var result = ProcessListRules.Enforce(settings);

        // Assert
        result.Settings.Rules.Should().Equal(settings.Rules);
        result.Settings.BlacklistedProcesses.Should().Equal("Game");
        result.Removed.Should().Equal(
            new RemovedProcessName("ZOOM", ProcessListKind.Fullscreen, ProcessListProblem.InAnotherList, ProcessListKind.Rules),
            new RemovedProcessName("Code", ProcessListKind.Fullscreen, ProcessListProblem.InAnotherList, ProcessListKind.Rules));
    }

    /// <summary>
    /// Names with a space are taken out of the rules and of the list of full-screen programs, and reported.
    /// </summary>
    [Fact]
    public void Enforce_NamesWithSpace_AreTakenOut()
    {
        // Arrange
        var settings = PetSettings.Default with
        {
            Rules = [new ScenarioRule("Zoom", PetState.Meeting), new ScenarioRule("My Meeting", PetState.Meeting)],
            BlacklistedProcesses = ["Game", "My Game"],
        };

        // Act
        var result = ProcessListRules.Enforce(settings);

        // Assert
        result.Settings.Rules.Should().Equal(new ScenarioRule("Zoom", PetState.Meeting));
        result.Settings.BlacklistedProcesses.Should().Equal("Game");
        result.Removed.Should().Equal(
            new RemovedProcessName("My Meeting", ProcessListKind.Rules, ProcessListProblem.ContainsSpace, null),
            new RemovedProcessName("My Game", ProcessListKind.Fullscreen, ProcessListProblem.ContainsSpace, null));
    }

    /// <summary>
    /// Settings that follow the rules are left as they are and nothing is reported.
    /// </summary>
    [Fact]
    public void Enforce_SettingsFollowingTheRules_AreLeftAlone()
    {
        // Act
        var result = ProcessListRules.Enforce(PetSettings.Default);

        // Assert
        result.Settings.Should().BeSameAs(PetSettings.Default);
        result.Removed.Should().BeEmpty();
    }
}

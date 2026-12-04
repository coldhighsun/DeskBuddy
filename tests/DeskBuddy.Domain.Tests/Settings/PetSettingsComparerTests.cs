using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Domain.Tests.Settings;

/// <summary>
/// Tests for <see cref="PetSettingsComparer"/>.
/// </summary>
public class PetSettingsComparerTests
{
    /// <summary>
    /// Settings with lists holding the same names are equal even though the lists are different objects.
    /// </summary>
    [Fact]
    public void Equals_SameValuesInDifferentLists_AreEqual()
    {
        // Arrange
        var left = PetSettings.Default with { Rules = [new ScenarioRule("code", PetState.Coding), new ScenarioRule("rider", PetState.Coding)] };
        var right = PetSettings.Default with { Rules = [new ScenarioRule("code", PetState.Coding), new ScenarioRule("rider", PetState.Coding)] };

        // Act
        var equal = PetSettingsComparer.Instance.Equals(left, right);

        // Assert
        equal.Should().BeTrue();
        PetSettingsComparer.Instance.GetHashCode(left).Should().Be(PetSettingsComparer.Instance.GetHashCode(right));
    }

    /// <summary>
    /// A different item in a list makes the settings different.
    /// </summary>
    [Fact]
    public void Equals_ListsDiffer_AreNotEqual()
    {
        // Arrange
        var left = PetSettings.Default with { Rules = [new ScenarioRule("wechat", PetState.Chatting)] };
        var right = PetSettings.Default with { Rules = [new ScenarioRule("slack", PetState.Chatting)] };

        // Act
        var equal = PetSettingsComparer.Instance.Equals(left, right);

        // Assert
        equal.Should().BeFalse();
    }

    /// <summary>
    /// A list in a different order counts as a change, as the settings keep the order the user typed.
    /// </summary>
    [Fact]
    public void Equals_SameItemsInOtherOrder_AreNotEqual()
    {
        // Arrange
        var left = PetSettings.Default with { Rules = [new ScenarioRule("a", PetState.Meeting), new ScenarioRule("b", PetState.Meeting)] };
        var right = PetSettings.Default with { Rules = [new ScenarioRule("b", PetState.Meeting), new ScenarioRule("a", PetState.Meeting)] };

        // Act
        var equal = PetSettingsComparer.Instance.Equals(left, right);

        // Assert
        equal.Should().BeFalse();
    }

    /// <summary>
    /// A plain value such as the size makes the settings different.
    /// </summary>
    [Fact]
    public void Equals_ScalarDiffers_AreNotEqual()
    {
        // Arrange
        var left = PetSettings.Default with { Size = PetSize.Small };
        var right = PetSettings.Default with { Size = PetSize.Large };

        // Act
        var equal = PetSettingsComparer.Instance.Equals(left, right);

        // Assert
        equal.Should().BeFalse();
    }

    /// <summary>
    /// Every property is part of the comparison, so a setting added later cannot be forgotten.
    /// </summary>
    [Fact]
    public void Equals_EachPropertyChanged_IsNoticed()
    {
        // Arrange
        var baseline = PetSettings.Default;
        var changes = new Dictionary<string, PetSettings>
        {
            [nameof(PetSettings.PetName)] = baseline with { PetName = "other" },
            [nameof(PetSettings.HiddenPets)] = baseline with { HiddenPets = ["x"] },
            [nameof(PetSettings.SleepAfter)] = baseline with { SleepAfter = baseline.SleepAfter + TimeSpan.FromMinutes(1) },
            [nameof(PetSettings.SedentaryReminderAfter)] = baseline with { SedentaryReminderAfter = baseline.SedentaryReminderAfter + TimeSpan.FromMinutes(1) },
            [nameof(PetSettings.BossKey)] = baseline with { BossKey = new HotkeyGesture(HotkeyModifiers.Control, 'J') },
            [nameof(PetSettings.AutoHideWhenFullscreen)] = baseline with { AutoHideWhenFullscreen = !baseline.AutoHideWhenFullscreen },
            [nameof(PetSettings.DetectCoveredMonitor)] = baseline with { DetectCoveredMonitor = !baseline.DetectCoveredMonitor },
            [nameof(PetSettings.BlacklistedProcesses)] = baseline with { BlacklistedProcesses = ["x"] },
            [nameof(PetSettings.Rules)] = baseline with { Rules = [new ScenarioRule("x", PetState.Focus)] },
            [nameof(PetSettings.ScenariosEnabled)] = baseline with { ScenariosEnabled = !baseline.ScenariosEnabled },
            [nameof(PetSettings.DisabledScenarios)] = baseline with { DisabledScenarios = [] },
            [nameof(PetSettings.Language)] = baseline with { Language = AppLanguage.En },
            [nameof(PetSettings.Theme)] = baseline with { Theme = AppTheme.Dark },
            [nameof(PetSettings.SwitchEffect)] = baseline with { SwitchEffect = PetSwitchEffect.Ufo },
            [nameof(PetSettings.Size)] = baseline with { Size = PetSize.Large },
            [nameof(PetSettings.ChatterEnabled)] = baseline with { ChatterEnabled = !baseline.ChatterEnabled },
            [nameof(PetSettings.StrollWhileBusy)] = baseline with { StrollWhileBusy = !baseline.StrollWhileBusy },
            [nameof(PetSettings.InteractionReactions)] = baseline with { InteractionReactions = !baseline.InteractionReactions },
            [nameof(PetSettings.AutoCheckUpdates)] = baseline with { AutoCheckUpdates = !baseline.AutoCheckUpdates },
            [nameof(PetSettings.AutoSwitchPet)] = baseline with { AutoSwitchPet = !baseline.AutoSwitchPet },
            [nameof(PetSettings.AutoSwitchPetInterval)] = baseline with { AutoSwitchPetInterval = TimeSpan.FromHours(1) },
            [nameof(PetSettings.ClockOutTime)] = baseline with { ClockOutTime = baseline.ClockOutTime + TimeSpan.FromMinutes(10) },
        };
        var properties = typeof(PetSettings).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Select(property => property.Name);

        // Act
        var unnoticed = changes
            .Where(change => PetSettingsComparer.Instance.Equals(baseline, change.Value))
            .Select(change => change.Key);

        // Assert
        changes.Keys.Should().BeEquivalentTo(properties, "every setting needs a case here");
        unnoticed.Should().BeEmpty();
    }

    /// <summary>
    /// Removing the boss key, or setting one after none, is a change.
    /// </summary>
    [Fact]
    public void Equals_BossKeyRemovedOrSet_AreDifferent()
    {
        // Arrange
        var withKey = PetSettings.Default;
        var withoutKey = PetSettings.Default with { BossKey = null };

        // Act
        var removed = PetSettingsComparer.Instance.Equals(withKey, withoutKey);
        var set = PetSettingsComparer.Instance.Equals(withoutKey, withKey);

        // Assert
        removed.Should().BeFalse();
        set.Should().BeFalse();
    }
}

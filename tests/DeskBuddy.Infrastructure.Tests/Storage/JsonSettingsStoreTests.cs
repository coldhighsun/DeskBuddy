using DeskBuddy.Domain;
using DeskBuddy.Domain.Settings;
using DeskBuddy.Infrastructure.Storage;

namespace DeskBuddy.Infrastructure.Tests.Storage;

/// <summary>
/// Tests for <see cref="JsonSettingsStore"/>, using a real temporary directory per test.
/// </summary>
public sealed class JsonSettingsStoreTests : IDisposable
{
    /// <summary>
    /// Temporary data directory, unique per test instance. It does not exist until something is saved.
    /// </summary>
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"DeskBuddySettings_{Guid.NewGuid():N}");

    /// <summary>
    /// The store under test.
    /// </summary>
    private readonly JsonSettingsStore _store;

    /// <summary>
    /// Initializes a new instance of the <see cref="JsonSettingsStoreTests"/> class.
    /// </summary>
    public JsonSettingsStoreTests()
    {
        _store = new JsonSettingsStore(_directory, NullLogger<JsonSettingsStore>.Instance);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    /// <summary>
    /// Gets the path of the data file.
    /// </summary>
    private string DataPath => Path.Combine(_directory, JsonSettingsStore.FileName);

    /// <summary>
    /// Writes raw content as the data file.
    /// </summary>
    /// <param name="content">The file content.</param>
    /// <returns>A task that completes when the file is written.</returns>
    private async Task WriteRawAsync(string content)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(DataPath, content);
    }

    /// <summary>
    /// With nothing saved yet the defaults are returned and no file or directory is created by reading.
    /// </summary>
    [Fact]
    public async Task LoadAsync_NothingSaved_ReturnsDefaultsWithoutCreatingFiles()
    {
        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Should().Be(PetSettings.Default);
        Directory.Exists(_directory).Should().BeFalse();
    }

    /// <summary>
    /// Every setting survives a round trip.
    /// </summary>
    [Fact]
    public async Task SaveAsync_ThenLoadAsync_RoundTripsAllValues()
    {
        // Arrange
        var settings = new PetSettings
        {
            ChatterEnabled = false,
            PetName = "猫咪",
            SleepAfter = TimeSpan.FromMinutes(8),
            SedentaryReminderAfter = TimeSpan.FromMinutes(60),
            BossKey = new HotkeyGesture(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x7B),
            AutoHideWhenFullscreen = false,
            DetectCoveredMonitor = false,
            BlacklistedProcesses = ["Game", "Teams"],
            ScenariosEnabled = false,
            DisabledScenarios = ["BuildDone", "Reading"],
            ClockOutTime = new TimeSpan(17, 30, 0),
            Language = AppLanguage.En,
            Theme = AppTheme.Dark,
            SwitchEffect = PetSwitchEffect.Claw,
            Size = PetSize.Large,
            StrollWhileBusy = false,
            InteractionReactions = false,
            AutoCheckUpdates = false,
            AutoSwitchPet = true,
            AutoSwitchPetInterval = TimeSpan.FromHours(3),
            HiddenPets = ["dog", "fox"],
            Rules =
            [
                new ScenarioRule("Zoom", PetState.Meeting),
                new ScenarioRule("Weixin", PetState.Chatting),
                new ScenarioRule("Code", PetState.Coding),
                new ScenarioRule("AcroRd32", PetState.Reading),
                new ScenarioRule("obs64", PetState.Focus),
            ],
        };

        // Act
        await _store.SaveAsync(settings, TestContext.Current.CancellationToken);
        var loaded = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        loaded.Should().BeEquivalentTo(settings);
    }

    /// <summary>
    /// A file without any rules has none, and a rule that cannot be read (no name, unknown state) is left
    /// out without spoiling the others or the file.
    /// </summary>
    [Fact]
    public async Task LoadAsync_RulesMissingOrPartlyUnreadable_KeepsTheReadableOnes()
    {
        // Arrange
        await WriteRawAsync("""{"sleepAfter":"00:08:00"}""");
        var without = await _store.LoadAsync(TestContext.Current.CancellationToken);
        await WriteRawAsync("""
            {"rules":[{"process":"good","state":"reading"},{"state":"Focus"},{"process":"x","state":"Nope"},null,{"process":"y","state":"Focus"}]}
            """);

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        without.Rules.Should().BeEmpty();
        settings.Rules.Should().Equal(new ScenarioRule("good", PetState.Reading), new ScenarioRule("y", PetState.Focus));
    }

    /// <summary>
    /// A file from before pets could be switched off has no such list, which means none is switched off.
    /// </summary>
    [Fact]
    public async Task LoadAsync_FileWithoutHiddenPets_HasNoneSwitchedOff()
    {
        // Arrange
        await WriteRawAsync("{ \"petName\": \"cat\" }");

        // Act
        var loaded = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        loaded.PetName.Should().Be("cat");
        loaded.HiddenPets.Should().BeEmpty();
    }

    /// <summary>
    /// A list of pets that are switched off is normalized when it is loaded: names that cannot be folder names are dropped
    /// and repeats (ignoring case) are merged.
    /// </summary>
    [Fact]
    public async Task LoadAsync_HiddenPetsWithBadNames_AreCleanedUp()
    {
        // Arrange
        await WriteRawAsync("{ \"hiddenPets\": [\"dog\", \"DOG\", \"..\", \"a/b\", \" fox \", \"\"] }");

        // Act
        var loaded = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        loaded.HiddenPets.Should().Equal("dog", "fox");
    }

    /// <summary>
    /// The file is readable by hand: enums and the shortcut are text, durations are time spans, Chinese is literal.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WritesReadableFile()
    {
        // Act
        await _store.SaveAsync(PetSettings.Default with { ChatterEnabled = false, PetName = "猫咪" }, TestContext.Current.CancellationToken);

        // Assert
        var json = await File.ReadAllTextAsync(DataPath, TestContext.Current.CancellationToken);
        json.Should().Contain("\"chatterEnabled\": false");
        json.Should().Contain("\"bossKey\": \"Ctrl+Alt+H\"");
        json.Should().Contain("猫咪");
    }

    /// <summary>
    /// A completed save leaves no temporary file behind.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Completed_LeavesNoTemporaryFile()
    {
        // Act
        await _store.SaveAsync(PetSettings.Default, TestContext.Current.CancellationToken);

        // Assert
        Directory.GetFiles(_directory).Select(Path.GetFileName).Should().Equal(JsonSettingsStore.FileName);
    }

    /// <summary>
    /// A file from before clicks were reacted to keeps the reactions on.
    /// </summary>
    [Fact]
    public async Task LoadAsync_FileWithoutInteractionSettings_UsesTheirDefaults()
    {
        // Arrange
        await WriteRawAsync("""{"version":1,"chatterEnabled":false}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.InteractionReactions.Should().BeTrue();
    }

    /// <summary>
    /// Entries missing from the file take their default value, so older files keep working when settings are added.
    /// </summary>
    [Fact]
    public async Task LoadAsync_PartialFile_FillsMissingValuesWithDefaultsAndMissingListsWithNothing()
    {
        // Arrange
        await WriteRawAsync("""{"version":1,"chatterEnabled":false}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Should().BeEquivalentTo(DefaultsWithoutLists with { ChatterEnabled = false });
    }

    /// <summary>
    /// A file from before the roaming mode was removed still loads: the old mode entry is ignored and the rest is kept.
    /// </summary>
    [Fact]
    public async Task LoadAsync_FileWithRemovedModeEntry_IgnoresItAndKeepsTheRest()
    {
        // Arrange
        await WriteRawAsync("""{"version":1,"mode":"Roam","petName":"cat"}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Should().BeEquivalentTo(DefaultsWithoutLists with { PetName = "cat" });
    }

    /// <summary>
    /// A file from before the lists and the custom rules were merged is read into one list of rules, in the order of the
    /// old priority (meeting, chat, development, the rest), so a program in several lists keeps the state it had.
    /// </summary>
    [Fact]
    public async Task LoadAsync_LegacyLists_BecomeRulesInTheOldPriorityOrder()
    {
        // Arrange
        await WriteRawAsync("""
            {"devProcesses":["Code","Weixin"],"meetingProcesses":["Zoom"],"chatProcesses":["Weixin"],
             "customRules":[{"process":"AcroRd32","state":"Reading"}]}
            """);

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Rules.Should().Equal(
            new ScenarioRule("Zoom", PetState.Meeting),
            new ScenarioRule("Weixin", PetState.Chatting),
            new ScenarioRule("Code", PetState.Coding),
            new ScenarioRule("AcroRd32", PetState.Reading));
    }

    /// <summary>
    /// Once a settings file exists its rules are what the user has: a file with no rules and no old lists has none, not the
    /// default ones, so an older file never gets new default entries.
    /// </summary>
    [Fact]
    public async Task LoadAsync_FileWithoutRules_HasNoRules()
    {
        // Arrange
        await WriteRawAsync("""{"sleepAfter":"00:08:00"}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Rules.Should().BeEmpty();
    }

    /// <summary>
    /// A file that has the rules wins over any old lists left in it.
    /// </summary>
    [Fact]
    public async Task LoadAsync_RulesAndLegacyLists_UsesTheRules()
    {
        // Arrange
        await WriteRawAsync("""{"rules":[{"process":"Zoom","state":"Meeting"}],"devProcesses":["Code"]}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Rules.Should().Equal(new ScenarioRule("Zoom", PetState.Meeting));
    }

    /// <summary>
    /// Settings are saved in the new format only: the old lists are not written again.
    /// </summary>
    [Fact]
    public async Task SaveAsync_Default_WritesRulesAndNoLegacyLists()
    {
        // Act
        await _store.SaveAsync(PetSettings.Default, TestContext.Current.CancellationToken);
        var json = await File.ReadAllTextAsync(DataPath, TestContext.Current.CancellationToken);

        // Assert
        json.Should().Contain("\"rules\"");
        json.Should().NotContainAny("devProcesses", "meetingProcesses", "chatProcesses", "customRules");
    }

    /// <summary>
    /// Without a settings file the defaults apply, rules included.
    /// </summary>
    [Fact]
    public async Task LoadAsync_NoFile_RulesAreTheDefaultOnes()
    {
        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Rules.Should().Equal(PetSettings.DefaultRules);
    }

    /// <summary>
    /// Gets the defaults as a file that exists loads them: the lists the file does not have are empty.
    /// </summary>
    private static PetSettings DefaultsWithoutLists => PetSettings.Default with
    {
        BlacklistedProcesses = [],
        Rules = [],
        DisabledScenarios = [],
    };

    /// <summary>
    /// A hand-edited value outside the allowed range is corrected on load.
    /// </summary>
    [Fact]
    public async Task LoadAsync_OutOfRangeValue_IsNormalized()
    {
        // Arrange
        await WriteRawAsync("""{"sleepAfter":"00:00:01","blacklistedProcesses":["Game.exe","game"]}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.SleepAfter.Should().Be(PetSettings.MinSleepAfter);
        settings.BlacklistedProcesses.Should().Equal("Game");
    }

    /// <summary>
    /// An empty shortcut means the user removed the boss key, so it stays removed instead of falling back to the default.
    /// </summary>
    [Fact]
    public async Task LoadAsync_EmptyBossKey_MeansNoBossKey()
    {
        // Arrange
        await WriteRawAsync("""{"chatterEnabled":false,"bossKey":""}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.BossKey.Should().BeNull();
    }

    /// <summary>
    /// A boss key that is missing from an existing file takes the default.
    /// </summary>
    [Fact]
    public async Task LoadAsync_MissingBossKey_UsesDefaultKey()
    {
        // Arrange
        await WriteRawAsync("""{"chatterEnabled":false}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.BossKey.Should().Be(PetSettings.Default.BossKey);
    }

    /// <summary>
    /// A removed boss key survives saving and loading.
    /// </summary>
    [Fact]
    public async Task SaveAsync_NoBossKey_IsLoadedBackAsNone()
    {
        // Act
        await _store.SaveAsync(PetSettings.Default with { BossKey = null }, TestContext.Current.CancellationToken);
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.BossKey.Should().BeNull();
    }

    /// <summary>
    /// A shortcut that cannot be parsed falls back to the default instead of discarding the whole file.
    /// </summary>
    [Fact]
    public async Task LoadAsync_UnparsableBossKey_FallsBackToDefaultKey()
    {
        // Arrange
        await WriteRawAsync("""{"chatterEnabled":false,"bossKey":"nonsense"}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.BossKey.Should().Be(PetSettings.Default.BossKey);
        settings.ChatterEnabled.Should().BeFalse();
    }

    /// <summary>
    /// A file that is not valid JSON is set aside untouched and the defaults are used.
    /// </summary>
    [Fact]
    public async Task LoadAsync_CorruptFile_MovesItToBackupAndReturnsDefaults()
    {
        // Arrange
        await WriteRawAsync("{ this is not json");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Should().Be(PetSettings.Default);
        File.Exists(DataPath).Should().BeFalse();
        (await File.ReadAllTextAsync(DataPath + ".bak", TestContext.Current.CancellationToken)).Should().Be("{ this is not json");
    }

    /// <summary>
    /// A theme that is not known, as a name or as a number, falls back to following the system without spoiling the
    /// rest of the file.
    /// </summary>
    /// <param name="theme">The stored value.</param>
    [Theory]
    [InlineData("Purple")]
    [InlineData("42")]
    public async Task LoadAsync_UnknownThemeName_FallsBackToAuto(string theme)
    {
        // Arrange
        await WriteRawAsync($$"""{"version":1,"chatterEnabled":false,"theme":"{{theme}}"}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Theme.Should().Be(AppTheme.Auto);
        settings.ChatterEnabled.Should().BeFalse();
    }

    /// <summary>
    /// A switch animation that is not known, as a name or as a number, falls back to a random one without spoiling the rest
    /// of the file; so does a file that does not have the setting.
    /// </summary>
    /// <param name="stored">The stored part of the file, empty for a file without the setting.</param>
    [Theory]
    [InlineData(",\"switchEffect\":\"Tornado\"")]
    [InlineData(",\"switchEffect\":\"42\"")]
    [InlineData(",\"switchEffect\":\"None\"")]
    [InlineData("")]
    public async Task LoadAsync_UnknownSwitchEffect_FallsBackToRandom(string stored)
    {
        // Arrange
        await WriteRawAsync("{\"version\":1,\"chatterEnabled\":false" + stored + "}");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.SwitchEffect.Should().Be(PetSwitchEffect.Random);
        settings.ChatterEnabled.Should().BeFalse();
    }

    /// <summary>
    /// A value of the wrong type (a duration that is not one) makes the file count as corrupt.
    /// </summary>
    [Fact]
    public async Task LoadAsync_ValueOfTheWrongType_IsQuarantined()
    {
        // Arrange
        await WriteRawAsync("""{"sleepAfter":"Banana"}""");

        // Act
        var settings = await _store.LoadAsync(TestContext.Current.CancellationToken);

        // Assert
        settings.Should().Be(PetSettings.Default);
        File.Exists(DataPath + ".bak").Should().BeTrue();
    }

    /// <summary>
    /// A file locked for the whole retry period is reported to the caller instead of being waited on forever.
    /// </summary>
    [Fact]
    public async Task LoadAsync_FileLockedForGood_ThrowsIOException()
    {
        // Arrange
        await _store.SaveAsync(PetSettings.Default, TestContext.Current.CancellationToken);
        using var holder = new FileStream(DataPath, FileMode.Open, FileAccess.Read, FileShare.None);

        // Act
        var act = () => _store.LoadAsync();

        // Assert
        await act.Should().ThrowAsync<IOException>();
    }
}

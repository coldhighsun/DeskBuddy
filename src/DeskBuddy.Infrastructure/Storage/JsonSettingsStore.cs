using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DeskBuddy.Domain;
using DeskBuddy.Domain.Settings;

namespace DeskBuddy.Infrastructure.Storage;

/// <summary>
/// Stores the settings as <c>settings.json</c> in a directory. Entries missing from the file take their default value,
/// so adding a setting later does not break older files; a file that cannot be parsed is set aside as
/// <c>settings.json.bak</c> and the defaults are used, so a corrupt file is never silently overwritten.
/// </summary>
/// <param name="directory">The directory that holds the data files.</param>
/// <param name="logger">Logger used to report a quarantined file.</param>
public sealed class JsonSettingsStore(string directory, ILogger<JsonSettingsStore> logger) : ISettingsStore
{
    /// <summary>
    /// File name of the saved settings.
    /// </summary>
    public const string FileName = "settings.json";

    /// <summary>
    /// Version number written into the file, for future format changes.
    /// </summary>
    private const int FormatVersion = 1;

    /// <summary>
    /// Serializer options for the file.
    /// </summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Full path of the data file.
    /// </summary>
    private readonly string _path = Path.Combine(directory, FileName);

    /// <inheritdoc />
    public async Task<PetSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_path))
        {
            return PetSettings.Default;
        }

        var json = await AtomicFile.ReadAllTextAsync(_path, cancellationToken);
        SettingsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SettingsFile>(json, SerializerOptions);
        }
        catch (JsonException ex)
        {
            QuarantineCorruptFile(ex);
            return PetSettings.Default;
        }

        if (file is null)
        {
            QuarantineCorruptFile(null);
            return PetSettings.Default;
        }

        return file.ToSettings().Normalize();
    }

    /// <inheritdoc />
    public Task SaveAsync(PetSettings settings, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(SettingsFile.From(settings), SerializerOptions);
        return AtomicFile.WriteAllTextAsync(_path, json, cancellationToken);
    }

    /// <summary>
    /// Moves an unreadable data file aside so the next save does not destroy it.
    /// </summary>
    /// <param name="cause">The parse error, if any.</param>
    private void QuarantineCorruptFile(Exception? cause)
    {
        var backupPath = _path + ".bak";
        File.Move(_path, backupPath, overwrite: true);
        logger.LogWarning(cause, "The settings file was unreadable and has been moved to {BackupPath}.", backupPath);
    }

    /// <summary>
    /// The shape of one custom rule in the settings file; the state is text so that an unknown name drops only this rule.
    /// </summary>
    private sealed record RuleFile
    {
        /// <summary>
        /// Gets the name of the process the rule is for.
        /// </summary>
        public string? Process { get; init; }

        /// <summary>
        /// Gets the name of the state the rule holds the pet in.
        /// </summary>
        public string? State { get; init; }
    }

    /// <summary>
    /// Shape of the JSON file. Every value is optional so that a missing entry falls back to the default.
    /// </summary>
    private sealed record SettingsFile
    {
        /// <summary>
        /// Gets the format version.
        /// </summary>
        public int Version { get; init; } = FormatVersion;

        /// <summary>
        /// Gets the pet name.
        /// </summary>
        public string? PetName { get; init; }

        /// <summary>
        /// Gets the inactivity time before sleeping.
        /// </summary>
        public TimeSpan? SleepAfter { get; init; }

        /// <summary>
        /// Gets the sedentary reminder interval.
        /// </summary>
        public TimeSpan? SedentaryReminderAfter { get; init; }

        /// <summary>
        /// Gets the boss key as text such as <c>Ctrl+Alt+H</c>; empty means no boss key, missing means the default.
        /// </summary>
        public string? BossKey { get; init; }

        /// <summary>
        /// Gets whether the pet hides itself for full-screen applications.
        /// </summary>
        public bool? AutoHideWhenFullscreen { get; init; }

        /// <summary>
        /// Gets whether a window covering a whole monitor counts as full screen.
        /// </summary>
        public bool? DetectCoveredMonitor { get; init; }

        /// <summary>
        /// Gets the process names that count as full screen.
        /// </summary>
        public List<string>? BlacklistedProcesses { get; init; }

        /// <summary>
        /// Gets the process names that counted as development tools in files from before there were rules; only read, as
        /// they are turned into rules, and never written.
        /// </summary>
        public List<string>? DevProcesses { get; init; }

        /// <summary>
        /// Gets whether the pet acts out situations by itself.
        /// </summary>
        public bool? ScenariosEnabled { get; init; }

        /// <summary>
        /// Gets the names of the scenarios that are switched off.
        /// </summary>
        public List<string>? DisabledScenarios { get; init; }

        /// <summary>
        /// Gets the process names that counted as meeting applications in files from before there were rules; only read.
        /// </summary>
        public List<string>? MeetingProcesses { get; init; }

        /// <summary>
        /// Gets the process names that counted as chat applications in files from before there were rules; only read.
        /// </summary>
        public List<string>? ChatProcesses { get; init; }

        /// <summary>
        /// Gets the time of day at which the working day ends.
        /// </summary>
        public TimeSpan? ClockOutTime { get; init; }

        /// <summary>
        /// Gets the language of the user interface, as text so that an unknown name does not spoil the whole file.
        /// </summary>
        public string? Language { get; init; }

        /// <summary>
        /// Gets the color theme of the user interface, as text so that an unknown name does not spoil the whole file.
        /// </summary>
        public string? Theme { get; init; }

        /// <summary>
        /// Gets the animation played when another pet is switched to, as text so that an unknown name does not spoil the
        /// whole file.
        /// </summary>
        public string? SwitchEffect { get; init; }

        /// <summary>
        /// Gets how large the pet is shown, as text so that an unknown name does not spoil the whole file.
        /// </summary>
        public string? Size { get; init; }

        /// <summary>
        /// Gets whether the pet says something unprompted now and then; <see langword="null"/> in files from before the
        /// option existed.
        /// </summary>
        public bool? ChatterEnabled { get; init; }

        /// <summary>
        /// Gets whether the pet takes short walks out of states such as coding or a meeting; <see langword="null"/> in
        /// files from before the option existed.
        /// </summary>
        public bool? StrollWhileBusy { get; init; }

        /// <summary>
        /// Gets whether the pet reacts to clicks; <see langword="null"/> in files from before the option
        /// existed.
        /// </summary>
        public bool? InteractionReactions { get; init; }

        /// <summary>
        /// Gets whether the application looks for updates by itself; <see langword="null"/> in files from before the
        /// option existed.
        /// </summary>
        public bool? AutoCheckUpdates { get; init; }

        /// <summary>
        /// Gets whether the pet is changed for another one by itself; <see langword="null"/> in files from before the
        /// option existed.
        /// </summary>
        public bool? AutoSwitchPet { get; init; }

        /// <summary>
        /// Gets how long a pet stays before it is changed by itself.
        /// </summary>
        public TimeSpan? AutoSwitchPetInterval { get; init; }

        /// <summary>
        /// Gets the folder names of the pets that are switched off; <see langword="null"/> in files from before the
        /// option existed.
        /// </summary>
        public List<string>? HiddenPets { get; init; }

        /// <summary>
        /// Gets the rules that hold the pet in a state while a program is in front. <see langword="null"/> in files from
        /// before they were kept in one place; then the lists above and <see cref="CustomRules"/> are turned into rules.
        /// </summary>
        public List<RuleFile?>? Rules { get; init; }

        /// <summary>
        /// Gets the rules for the other states of files from before all rules were kept in one place; only read.
        /// </summary>
        public List<RuleFile?>? CustomRules { get; init; }

        /// <summary>
        /// Creates the file shape from settings.
        /// </summary>
        /// <param name="settings">The settings to store.</param>
        /// <returns>The file shape.</returns>
        public static SettingsFile From(PetSettings settings)
        {
            return new SettingsFile
            {
                PetName = settings.PetName,
                SleepAfter = settings.SleepAfter,
                SedentaryReminderAfter = settings.SedentaryReminderAfter,
                BossKey = settings.BossKey?.ToString() ?? string.Empty,
                AutoHideWhenFullscreen = settings.AutoHideWhenFullscreen,
                DetectCoveredMonitor = settings.DetectCoveredMonitor,
                BlacklistedProcesses = [.. settings.BlacklistedProcesses],
                ScenariosEnabled = settings.ScenariosEnabled,
                DisabledScenarios = [.. settings.DisabledScenarios],
                ClockOutTime = settings.ClockOutTime,
                Language = settings.Language.ToString(),
                Theme = settings.Theme.ToString(),
                SwitchEffect = settings.SwitchEffect.ToString(),
                Size = settings.Size.ToString(),
                ChatterEnabled = settings.ChatterEnabled,
                StrollWhileBusy = settings.StrollWhileBusy,
                InteractionReactions = settings.InteractionReactions,
                AutoCheckUpdates = settings.AutoCheckUpdates,
                AutoSwitchPet = settings.AutoSwitchPet,
                AutoSwitchPetInterval = settings.AutoSwitchPetInterval,
                HiddenPets = [.. settings.HiddenPets],
                Rules = [.. settings.Rules.Select(rule => new RuleFile { Process = rule.Process, State = rule.State.ToString() })],
            };
        }

        /// <summary>
        /// Converts to settings, using the default for every missing or unparsable single value. A missing list is empty,
        /// not the default one: the defaults are for a first start without a settings file, and a file that exists holds
        /// what the user has.
        /// </summary>
        /// <returns>The settings, not yet normalized.</returns>
        public PetSettings ToSettings()
        {
            var defaults = PetSettings.Default;
            return new PetSettings
            {
                PetName = PetName ?? defaults.PetName,
                SleepAfter = SleepAfter ?? defaults.SleepAfter,
                SedentaryReminderAfter = SedentaryReminderAfter ?? defaults.SedentaryReminderAfter,
                BossKey = ParseBossKey(defaults),
                AutoHideWhenFullscreen = AutoHideWhenFullscreen ?? defaults.AutoHideWhenFullscreen,
                DetectCoveredMonitor = DetectCoveredMonitor ?? defaults.DetectCoveredMonitor,
                BlacklistedProcesses = BlacklistedProcesses ?? [],
                ScenariosEnabled = ScenariosEnabled ?? defaults.ScenariosEnabled,
                DisabledScenarios = DisabledScenarios ?? [],
                ClockOutTime = ClockOutTime ?? defaults.ClockOutTime,
                Language = Enum.TryParse<AppLanguage>(Language, ignoreCase: true, out var language) && Enum.IsDefined(language)
                    ? language
                    : defaults.Language,
                Theme = Enum.TryParse<AppTheme>(Theme, ignoreCase: true, out var theme) && Enum.IsDefined(theme)
                    ? theme
                    : defaults.Theme,
                SwitchEffect = Enum.TryParse<PetSwitchEffect>(SwitchEffect, ignoreCase: true, out var switchEffect)
                    && Enum.IsDefined(switchEffect)
                    ? switchEffect
                    : defaults.SwitchEffect,
                Size = Enum.TryParse<PetSize>(Size, ignoreCase: true, out var size) && Enum.IsDefined(size)
                    ? size
                    : defaults.Size,
                ChatterEnabled = ChatterEnabled ?? defaults.ChatterEnabled,
                StrollWhileBusy = StrollWhileBusy ?? defaults.StrollWhileBusy,
                InteractionReactions = InteractionReactions ?? defaults.InteractionReactions,
                AutoCheckUpdates = AutoCheckUpdates ?? defaults.AutoCheckUpdates,
                AutoSwitchPet = AutoSwitchPet ?? defaults.AutoSwitchPet,
                AutoSwitchPetInterval = AutoSwitchPetInterval ?? defaults.AutoSwitchPetInterval,
                HiddenPets = HiddenPets ?? [],
                Rules = ParseRules(),
            };
        }

        /// <summary>
        /// Reads the rules. A file from before all rules were kept in one place has none, and its lists and rules for the
        /// other states are turned into rules instead, meeting applications first, then chat applications, development
        /// tools and the rest, as a program is kept once and the first one wins: that is the order of importance the lists
        /// had.
        /// </summary>
        /// <returns>The rules that could be read.</returns>
        private ScenarioRule[] ParseRules()
        {
            if (Rules is not null)
            {
                return ParseRuleFiles(Rules);
            }

            return
            [
                .. (MeetingProcesses ?? []).Select(name => new ScenarioRule(name, PetState.Meeting)),
                .. (ChatProcesses ?? []).Select(name => new ScenarioRule(name, PetState.Chatting)),
                .. (DevProcesses ?? []).Select(name => new ScenarioRule(name, PetState.Coding)),
                .. ParseRuleFiles(CustomRules ?? []),
            ];
        }

        /// <summary>
        /// Reads rules one by one: a rule with a missing name, or a state that is unknown, is left out without spoiling the
        /// others or the file.
        /// </summary>
        /// <param name="files">The rules as stored.</param>
        /// <returns>The rules that could be read.</returns>
        private static ScenarioRule[] ParseRuleFiles(List<RuleFile?> files)
        {
            return
            [
                .. files
                    .Where(rule => rule?.Process is not null
                        && Enum.TryParse<PetState>(rule.State, ignoreCase: true, out var state)
                        && Enum.IsDefined(state))
                    .Select(rule => new ScenarioRule(rule!.Process!, Enum.Parse<PetState>(rule.State!, ignoreCase: true))),
            ];
        }

        /// <summary>
        /// Reads the boss key. A missing value (including an explicit JSON <c>null</c>) and one that cannot be parsed
        /// take the default; an empty string is what the user chose when they removed the boss key.
        /// </summary>
        /// <param name="defaults">The default settings.</param>
        /// <returns>The shortcut, or <see langword="null"/> if there is none.</returns>
        private HotkeyGesture? ParseBossKey(PetSettings defaults)
        {
            if (BossKey is null)
            {
                return defaults.BossKey;
            }

            if (BossKey.Length == 0)
            {
                return null;
            }

            return HotkeyGesture.TryParse(BossKey, out var gesture) ? gesture : defaults.BossKey;
        }
    }
}

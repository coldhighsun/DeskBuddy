namespace DeskBuddy.Domain.Settings;

/// <summary>
/// The user's preferences. Instances are immutable; <see cref="Normalize"/> brings out-of-range values back into a
/// range the rest of the application can work with.
/// </summary>
public sealed record PetSettings
{
    /// <summary>
    /// Pet used when none is configured.
    /// </summary>
    public const string DefaultPetName = "robot";

    /// <summary>
    /// Suffix stripped from process names so <c>zoom</c> and <c>Zoom.exe</c> mean the same thing.
    /// </summary>
    private const string ExecutableSuffix = ".exe";

    /// <summary>
    /// Shortest allowed time of inactivity before the pet falls asleep.
    /// </summary>
    public static readonly TimeSpan MinSleepAfter = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Longest allowed time of inactivity before the pet falls asleep.
    /// </summary>
    public static readonly TimeSpan MaxSleepAfter = TimeSpan.FromHours(12);

    /// <summary>
    /// Shortest allowed interval between sedentary reminders.
    /// </summary>
    public static readonly TimeSpan MinSedentaryInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Longest allowed interval between sedentary reminders.
    /// </summary>
    public static readonly TimeSpan MaxSedentaryInterval = TimeSpan.FromHours(8);

    /// <summary>
    /// The intervals the user can choose between for changing the pet by itself; the first one is the default.
    /// </summary>
    public static readonly IReadOnlyList<TimeSpan> AutoSwitchIntervals =
        [TimeSpan.FromMinutes(30), TimeSpan.FromHours(1), TimeSpan.FromHours(2), TimeSpan.FromHours(3)];

    /// <summary>
    /// The development tools recognized before the user edits the list: common IDEs, editors and terminals.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultDevProcesses =
    [
        "devenv", "Code", "Cursor", "rider64", "idea64", "pycharm64", "webstorm64", "clion64", "goland64",
        "androidstudio64", "sublime_text", "notepad++", "WindowsTerminal", "pwsh", "powershell", "cmd",
    ];

    /// <summary>
    /// The meeting applications recognized before the user edits the list: tools that are in front mostly during calls.
    /// Chat applications such as Teams, Feishu or DingTalk are also in front while the user only reads messages, so they
    /// are left to the user to add.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultMeetingProcesses =
        ["Zoom", "wemeetapp"];

    /// <summary>
    /// The chat applications recognized before the user edits the list.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultChatProcesses =
        ["Weixin", "WeChat", "WhatsApp", "WhatsApp.Root", "Telegram", "QQ"];

    /// <summary>
    /// The rules before the user edits them: the three lists above as rules, meeting applications first, as a program is
    /// kept only once and a meeting matters more than a chat or an editor.
    /// </summary>
    public static readonly IReadOnlyList<ScenarioRule> DefaultRules =
    [
        .. DefaultMeetingProcesses.Select(name => new ScenarioRule(name, PetState.Meeting)),
        .. DefaultChatProcesses.Select(name => new ScenarioRule(name, PetState.Chatting)),
        .. DefaultDevProcesses.Select(name => new ScenarioRule(name, PetState.Coding)),
    ];

    /// <summary>
    /// The scenarios that start switched off because they would soon become annoying: the chime on the hour.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultDisabledScenarios = [nameof(PetState.Chime)];

    /// <summary>
    /// Gets the settings used before the user changes anything.
    /// </summary>
    public static PetSettings Default { get; } = new();

    /// <summary>
    /// Gets the name of the pet folder under <c>pets</c>.
    /// </summary>
    public string PetName { get; init; } = DefaultPetName;

    /// <summary>
    /// Gets a value indicating whether the pet is changed for another one by itself every
    /// <see cref="AutoSwitchPetInterval"/>. Off by default.
    /// </summary>
    public bool AutoSwitchPet { get; init; }

    /// <summary>
    /// Gets how long a pet stays before it is changed by itself; one of <see cref="AutoSwitchIntervals"/>.
    /// </summary>
    public TimeSpan AutoSwitchPetInterval { get; init; } = AutoSwitchIntervals[0];

    /// <summary>
    /// Gets the folder names of the pets the user has switched off: they are left out of the pets that can be changed to
    /// (the tray menu, the random choice and the automatic change) but stay in the list of the panel, where they can be
    /// switched on again. The pet in use is never left out, whatever this holds. Empty by default.
    /// </summary>
    public IReadOnlyList<string> HiddenPets { get; init; } = [];

    /// <summary>
    /// Gets how long the user must be inactive before the pet falls asleep.
    /// </summary>
    public TimeSpan SleepAfter { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets how long the user can work without a break before the sedentary reminder.
    /// </summary>
    public TimeSpan SedentaryReminderAfter { get; init; } = TimeSpan.FromMinutes(45);

    /// <summary>
    /// Gets the global shortcut that hides and shows the pet, or <see langword="null"/> if there is none.
    /// </summary>
    public HotkeyGesture? BossKey { get; init; } = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 'H');

    /// <summary>
    /// Gets a value indicating whether the pet hides itself while a full-screen or presenting application is in front.
    /// </summary>
    public bool AutoHideWhenFullscreen { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether a foreground window covering a whole monitor also counts as full screen. This
    /// catches borderless games and some meeting tools the system does not report, at the price of the occasional false
    /// alarm. On by default.
    /// </summary>
    public bool DetectCoveredMonitor { get; init; } = true;

    /// <summary>
    /// Gets the names of processes (without <c>.exe</c>) that count as full screen whenever they are in front.
    /// </summary>
    public IReadOnlyList<string> BlacklistedProcesses { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether the pet acts out situations by itself, such as a build running; see
    /// <see cref="DisabledScenarios"/> for switching single ones off.
    /// </summary>
    public bool ScenariosEnabled { get; init; } = true;

    /// <summary>
    /// Gets the names of the scenarios (see <see cref="Scenarios.ScenarioCatalog"/>) the user has switched off.
    /// </summary>
    public IReadOnlyList<string> DisabledScenarios { get; init; } = DefaultDisabledScenarios;

    /// <summary>
    /// Gets the language of the user interface; a change is applied as soon as it is saved.
    /// </summary>
    public AppLanguage Language { get; init; } = AppLanguage.Auto;

    /// <summary>
    /// Gets the color theme of the user interface; a change takes effect at once.
    /// </summary>
    public AppTheme Theme { get; init; } = AppTheme.Auto;

    /// <summary>
    /// Gets the animation played when another pet is switched to; random by default.
    /// </summary>
    public PetSwitchEffect SwitchEffect { get; init; } = PetSwitchEffect.Random;

    /// <summary>
    /// Gets how large the pet is shown on the screen.
    /// </summary>
    public PetSize Size { get; init; } = PetSize.Medium;

    /// <summary>
    /// Gets a value indicating whether the pet now and then says something unprompted, a casual remark that is shown
    /// briefly without raising the alert. On by default.
    /// </summary>
    public bool ChatterEnabled { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether a pet held at its computer, in a meeting or in a similar state leaves it now and
    /// then for a short walk instead of standing still for hours. On by default.
    /// </summary>
    public bool StrollWhileBusy { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the pet reacts to being clicked with a remark. On by default.
    /// </summary>
    public bool InteractionReactions { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether the application looks for a newer release by itself, shortly after it starts and
    /// then once a day. Checking by hand is always possible. On by default.
    /// </summary>
    public bool AutoCheckUpdates { get; init; } = true;

    /// <summary>
    /// Gets the time of day, by the local clock, at which the working day ends and the pet looks at its watch.
    /// </summary>
    public TimeSpan ClockOutTime { get; init; } = TimeSpan.FromHours(18);

    /// <summary>
    /// Gets the rules: while a named program is in front the pet is held in the state the rule gives. This is where
    /// development tools, meeting and chat applications are kept as well as the other states; see
    /// <see cref="ScenarioRule.AllowedStates"/>. A program has one rule.
    /// </summary>
    public IReadOnlyList<ScenarioRule> Rules { get; init; } = DefaultRules;

    /// <summary>
    /// Returns a copy with every value forced into its allowed range: durations are clamped, unknown choices, blank
    /// pet names and invalid shortcuts fall back to the defaults, and the process list is trimmed, stripped of
    /// <c>.exe</c> and de-duplicated ignoring case; see <see cref="ProcessListRules.Enforce"/> for what
    /// is done about names a list must not hold.
    /// </summary>
    /// <returns>The normalized settings.</returns>
    public PetSettings Normalize()
    {
        var defaults = Default;
        var normalized = this with
        {
            PetName = NormalizePetName(PetName),
            HiddenPets = NormalizePetNames(HiddenPets),
            AutoSwitchPetInterval = AutoSwitchIntervals.Contains(AutoSwitchPetInterval)
                ? AutoSwitchPetInterval
                : defaults.AutoSwitchPetInterval,
            SleepAfter = Clamp(SleepAfter, MinSleepAfter, MaxSleepAfter),
            SedentaryReminderAfter = Clamp(SedentaryReminderAfter, MinSedentaryInterval, MaxSedentaryInterval),
            Language = Enum.IsDefined(Language) ? Language : defaults.Language,
            Theme = Enum.IsDefined(Theme) ? Theme : defaults.Theme,
            SwitchEffect = Enum.IsDefined(SwitchEffect) ? SwitchEffect : defaults.SwitchEffect,
            Size = Enum.IsDefined(Size) ? Size : defaults.Size,
            BossKey = BossKey is { IsValid: false } ? defaults.BossKey : BossKey,
            BlacklistedProcesses = NormalizeProcessNames(BlacklistedProcesses),
            DisabledScenarios = NormalizeScenarioNames(DisabledScenarios),
            ClockOutTime = ClockOutTime < TimeSpan.Zero || ClockOutTime >= TimeSpan.FromHours(24)
                ? defaults.ClockOutTime
                : TimeSpan.FromMinutes(Math.Floor(ClockOutTime.TotalMinutes)),
            Rules = ScenarioRule.Normalize(Rules),
        };

        return normalized;
    }

    /// <summary>
    /// Lists the programs whose rule gives a state.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>The process names, in the order of the rules.</returns>
    public IReadOnlyList<string> ProcessesFor(PetState state)
    {
        return [.. Rules.Where(rule => rule.State == state).Select(rule => rule.Process)];
    }

    /// <summary>
    /// Cleans up a list of scenario names.
    /// </summary>
    /// <param name="names">The names as stored, possibly <see langword="null"/>.</param>
    /// <returns>The distinct names of known scenarios in their canonical spelling; unknown ones are dropped.</returns>
    private static string[] NormalizeScenarioNames(IReadOnlyList<string>? names)
    {
        if (names is null)
        {
            return [];
        }

        return
        [
            .. names
                .Select(name => Enum.TryParse<PetState>(name?.Trim(), ignoreCase: true, out var state) ? state : (PetState?)null)
                .Where(state => state is not null && Scenarios.ScenarioCatalog.All.Contains(state.Value))
                .Select(state => state!.Value.ToString())
                .Distinct(),
        ];
    }

    /// <summary>
    /// Cleans up a pet name. The name is used as a folder name under the pets folder, so one that is empty or could
    /// point anywhere else (a path, <c>..</c>, characters not allowed in a file name) is replaced by the default pet.
    /// </summary>
    /// <param name="name">The name as stored.</param>
    /// <returns>The trimmed name, or <see cref="DefaultPetName"/> if it is not a plain folder name.</returns>
    private static string NormalizePetName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        return IsPlainFolderName(trimmed) ? trimmed : DefaultPetName;
    }

    /// <summary>
    /// Cleans up a list of pet names.
    /// </summary>
    /// <param name="names">The names as stored, possibly <see langword="null"/>.</param>
    /// <returns>
    /// The distinct (ignoring case) names that are plain folder names, trimmed; the others are dropped, as there is no pet
    /// they could stand for.
    /// </returns>
    private static string[] NormalizePetNames(IReadOnlyList<string>? names)
    {
        if (names is null)
        {
            return [];
        }

        return
        [
            .. names
                .Select(name => name?.Trim() ?? string.Empty)
                .Where(IsPlainFolderName)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>
    /// Tells whether a name is a plain folder name: not empty, not a path and without characters a file name cannot have.
    /// </summary>
    /// <param name="name">The name, already trimmed.</param>
    /// <returns><see langword="true"/> if it can name a folder directly under the pets folder.</returns>
    public static bool IsPlainFolderName(string? name)
    {
        return !string.IsNullOrEmpty(name)
            && name is not ("." or "..")
            && name.IndexOfAny(['/', '\\', ':']) < 0
            && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }

    /// <summary>
    /// Limits a duration to a range.
    /// </summary>
    /// <param name="value">The duration.</param>
    /// <param name="min">The lower bound.</param>
    /// <param name="max">The upper bound.</param>
    /// <returns>The duration, moved to the nearest bound if it was outside.</returns>
    private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max)
    {
        return value < min ? min : value > max ? max : value;
    }

    /// <summary>
    /// Cleans up a list of process names.
    /// </summary>
    /// <param name="names">The names as entered, possibly <see langword="null"/>.</param>
    /// <returns>The distinct, non-blank names without surrounding spaces or <c>.exe</c>.</returns>
    internal static string[] NormalizeProcessNames(IReadOnlyList<string>? names)
    {
        if (names is null)
        {
            return [];
        }

        return
        [
            .. names
                .Select(name => name?.Trim() ?? string.Empty)
                .Select(name => name.EndsWith(ExecutableSuffix, StringComparison.OrdinalIgnoreCase)
                    ? name[..^ExecutableSuffix.Length].TrimEnd()
                    : name)
                .Where(name => name.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }
}

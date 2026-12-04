using System.Resources;
using System.Runtime.CompilerServices;
using DeskBuddy.Domain.Messages;

namespace DeskBuddy.App.Resources;

/// <summary>
/// Typed access to the user-visible text in <c>Strings.resx</c>. All UI wording lives there so it can be localized
/// without touching code. A missing key shows as <c>!Key!</c> instead of crashing.
/// </summary>
internal static class Strings
{
    /// <summary>
    /// Reads the embedded <c>Strings.resx</c> resources.
    /// </summary>
    private static readonly ResourceManager Manager = new("DeskBuddy.App.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>
    /// The interface language the application chose; <see langword="null"/> until it has chosen one.
    /// </summary>
    private static volatile CultureInfo? _culture;

    /// <summary>
    /// Gets or sets the interface language of the whole application. The culture of a thread cannot carry it: the one of
    /// the UI thread is its own and is not changed by <see cref="CultureInfo.DefaultThreadCurrentUICulture"/>, and a value
    /// set inside a task or a dispatcher callback is gone when that ends. While no language has been chosen (as in tests),
    /// <see cref="Current"/> follows the culture of the thread.
    /// </summary>
    public static CultureInfo? Culture
    {
        get => _culture;
        set => _culture = value;
    }

    /// <summary>
    /// Gets the language texts are looked up in: the one the application chose, or else the culture of the thread.
    /// </summary>
    public static CultureInfo Current => _culture ?? CultureInfo.CurrentUICulture;

    /// <summary>
    /// Gets the application name.
    /// </summary>
    public static string AppName => Get();

    /// <summary>
    /// Gets the text of the OK button of a dialog.
    /// </summary>
    public static string DialogOk => Get();

    /// <summary>
    /// Gets the text of the Yes button of a dialog.
    /// </summary>
    public static string DialogYes => Get();

    /// <summary>
    /// Gets the text of the No button of a dialog.
    /// </summary>
    public static string DialogNo => Get();

    /// <summary>
    /// Gets the text of the Cancel button of a dialog.
    /// </summary>
    public static string DialogCancel => Get();

    /// <summary>
    /// Gets the text of the button of a dialog that drops unsaved changes.
    /// </summary>
    public static string DialogDontSave => Get();

    /// <summary>
    /// Gets the title of the notice shown after an unhandled error.
    /// </summary>
    public static string CrashTitle => Get();

    /// <summary>
    /// Gets the body of the notice shown after an unhandled error.
    /// </summary>
    public static string CrashMessage => Get();

    /// <summary>
    /// Gets the heading of the diagnostics section.
    /// </summary>
    public static string SettingsDiagnostics => Get();

    /// <summary>
    /// Gets the text of the button that opens the log directory.
    /// </summary>
    public static string OpenLogs => Get();

    /// <summary>
    /// Gets the tray menu text that hides the pet.
    /// </summary>
    public static string TrayHidePet => Get();

    /// <summary>
    /// Gets the tray menu text that shows the pet.
    /// </summary>
    public static string TrayShowPet => Get();

    /// <summary>
    /// Gets the tray menu text that exits the application.
    /// </summary>
    public static string TrayExit => Get();

    /// <summary>
    /// Gets the tray menu text that opens the settings panel.
    /// </summary>
    public static string TraySettings => Get();

    /// <summary>
    /// Gets the version line of the about tab; <c>{0}</c> is the version.
    /// </summary>
    public static string AboutVersion => Get();

    /// <summary>
    /// Gets the short description in the about window.
    /// </summary>
    public static string AboutDescription => Get();

    /// <summary>
    /// Gets the license and copyright line of the about window.
    /// </summary>
    public static string AboutLicense => Get();

    /// <summary>
    /// Gets the tray menu text of the submenu that switches the pet.
    /// </summary>
    public static string TraySwitchPet => Get();

    /// <summary>
    /// Gets the text of the entry of the pet submenu that changes to another pet chosen at random.
    /// </summary>
    public static string TraySwitchRandom => Get();

    /// <summary>
    /// Gets the text of the entry of the pet submenu that opens the panel's list of pets.
    /// </summary>
    public static string TrayAllPets => Get();

    /// <summary>
    /// Gets the tray menu text of the submenu that changes the pet size.
    /// </summary>
    public static string TrayPetSize => Get();

    /// <summary>
    /// Gets the bubble text reminding the user to take a break; <c>{0}</c> is how many minutes they have worked.
    /// </summary>
    public static string MessageSedentary => Get();

    /// <summary>
    /// Gets the bubble button text that closes the bubble.
    /// </summary>
    public static string ActionDismiss => Get();

    /// <summary>
    /// Gets the bubble button text that postpones the reminder.
    /// </summary>
    public static string ActionSnoozeReminder => Get();

    /// <summary>
    /// Gets the title of the pets tab.
    /// </summary>
    public static string TabPets => Get();

    /// <summary>
    /// Gets the badge on the pet in use.
    /// </summary>
    public static string PetsCurrent => Get();

    /// <summary>
    /// Gets the text of the button that switches to a pet.
    /// </summary>
    public static string PetsUse => Get();

    /// <summary>
    /// Gets the tooltip of the switch that offers a pet in the tray menu, the random choice and the automatic change.
    /// </summary>
    public static string PetsShown => Get();

    /// <summary>
    /// Gets the tooltip of the switch of the pet in use, which cannot be switched off.
    /// </summary>
    public static string PetsShownInUse => Get();

    /// <summary>
    /// Gets the tooltip of the button that deletes a pet.
    /// </summary>
    public static string PetsDelete => Get();

    /// <summary>
    /// Gets the tooltip of the delete button of the pet in use, which is not available.
    /// </summary>
    public static string PetsDeleteInUse => Get();

    /// <summary>
    /// Gets the tooltip of the delete button of a pet that comes with the application, which is not available.
    /// </summary>
    public static string PetsDeleteShipped => Get();

    /// <summary>
    /// Gets the question asked before a pet's folder is moved to the Recycle Bin; <c>{0}</c> is the pet's name.
    /// </summary>
    public static string PetsDeleteConfirm => Get();

    /// <summary>
    /// Gets the question asked when the Recycle Bin cannot be used, before the folder is deleted for good; <c>{0}</c> is the pet's name.
    /// </summary>
    public static string PetsDeleteConfirmPermanent => Get();

    /// <summary>
    /// Gets the text that says a pet's folder could not be deleted.
    /// </summary>
    public static string PetsDeleteFailed => Get();

    /// <summary>
    /// Gets the label of a pet that comes with the application.
    /// </summary>
    public static string PetsOriginShipped => Get();

    /// <summary>
    /// Gets the label of a pet from the user's own pets folder.
    /// </summary>
    public static string PetsOriginUser => Get();

    /// <summary>
    /// Gets the tooltip of the label of a pet that comes with the application.
    /// </summary>
    public static string PetsOriginShippedTip => Get();

    /// <summary>
    /// Gets the tooltip of the label of a pet from the user's own pets folder.
    /// </summary>
    public static string PetsOriginUserTip => Get();

    /// <summary>
    /// Gets the line about a pet's picture size and states; <c>{0}</c> and <c>{1}</c> are its width and height, <c>{2}</c>
    /// the number of states it draws itself and <c>{3}</c> the number of states there are.
    /// </summary>
    public static string PetsInfo => Get();

    /// <summary>
    /// Gets the label of a pet whose eyes follow the mouse.
    /// </summary>
    public static string PetsCapLookAround => Get();

    /// <summary>
    /// Gets the label for climbing the screen edges; <c>{0}</c> of <c>{1}</c> states are drawn.
    /// </summary>
    public static string PetsCapEdges => Get();

    /// <summary>
    /// Gets the label for keeping company while developing; <c>{0}</c> of <c>{1}</c> states are drawn.
    /// </summary>
    public static string PetsCapDevelopment => Get();

    /// <summary>
    /// Gets the label for everyday situations; <c>{0}</c> of <c>{1}</c> states are drawn.
    /// </summary>
    public static string PetsCapScenarios => Get();

    /// <summary>
    /// Gets the message for a pet that could not be loaded; <c>{0}</c> is the reason.
    /// </summary>
    public static string PetsLoadFailed => Get();

    /// <summary>
    /// Gets the text of the button that opens the folder for the user's own pets.
    /// </summary>
    public static string PetsOpenFolder => Get();

    /// <summary>
    /// Gets the note next to that button, saying what to put in the folder.
    /// </summary>
    public static string PetsOpenFolderHint => Get();

    /// <summary>
    /// Gets the message shown when no pet is installed.
    /// </summary>
    public static string PetsEmpty => Get();

    /// <summary>
    /// Gets the text shown while the pets are being looked at for the first time.
    /// </summary>
    public static string PetsLoading => Get();

    /// <summary>
    /// Gets the name of a state, shown under the pet preview.
    /// </summary>
    /// <param name="state">The state being previewed.</param>
    /// <returns>The localized name.</returns>
    public static string PetStateName(PetState state)
    {
        return Manager.GetString($"PetStateName{state}", Current) ?? $"!PetStateName{state}!";
    }

    /// <summary>
    /// Gets the title of the appearance tab.
    /// </summary>
    public static string TabAppearance => Get();

    /// <summary>
    /// Gets the title of the behavior tab.
    /// </summary>
    public static string TabBehavior => Get();

    /// <summary>
    /// Gets the title of the system tab.
    /// </summary>
    public static string TabSystem => Get();

    /// <summary>
    /// Gets the title of the about tab.
    /// </summary>
    public static string TabAbout => Get();

    /// <summary>
    /// Gets the heading of the appearance section.
    /// </summary>
    public static string SettingsAppearance => Get();

    /// <summary>
    /// Gets the heading of the timing section.
    /// </summary>
    public static string SettingsTiming => Get();

    /// <summary>
    /// Gets the label of the sedentary reminder interval.
    /// </summary>
    public static string SettingsSedentary => Get();

    /// <summary>
    /// Gets the label of the time before the pet falls asleep.
    /// </summary>
    public static string SettingsSleep => Get();

    /// <summary>
    /// Gets the heading of the boss key section.
    /// </summary>
    public static string SettingsBossKey => Get();

    /// <summary>
    /// Gets the hint for entering the boss key.
    /// </summary>
    public static string BossKeyHint => Get();

    /// <summary>
    /// Gets the label of the button that removes the boss key.
    /// </summary>
    public static string BossKeyClear => Get();

    /// <summary>
    /// Gets the text shown in place of a boss key that is not set.
    /// </summary>
    public static string BossKeyNone => Get();

    /// <summary>
    /// Gets the message for a boss key that could not be registered; <c>{0}</c> is the shortcut, <c>{1}</c> the reason.
    /// </summary>
    public static string BossKeyFailed => Get();

    /// <summary>
    /// Gets the message for keys that cannot be a boss key.
    /// </summary>
    public static string BossKeyInvalid => Get();

    /// <summary>
    /// Gets the heading of the full-screen section.
    /// </summary>
    public static string SettingsFullscreen => Get();

    /// <summary>
    /// Gets the text of the auto-hide switch.
    /// </summary>
    public static string AutoHide => Get();

    /// <summary>
    /// Gets the text of the monitor-cover switch.
    /// </summary>
    public static string CoveredMonitor => Get();

    /// <summary>
    /// Gets the label of the process list.
    /// </summary>
    public static string BlacklistLabel => Get();

    /// <summary>
    /// Gets the heading of the section with the lists of programs the pet recognizes.
    /// </summary>
    public static string SettingsPrograms => Get();

    /// <summary>
    /// Gets the hint under the heading of the program lists.
    /// </summary>
    public static string ProgramsHint => Get();

    /// <summary>
    /// Gets the label of the button that adds a rule.
    /// </summary>
    public static string RuleAdd => Get();

    /// <summary>
    /// Gets the tooltip of the button that removes a rule.
    /// </summary>
    public static string RuleRemove => Get();

    /// <summary>
    /// Gets the tooltip of the box for a rule's program.
    /// </summary>
    public static string RuleProcessTip => Get();

    /// <summary>
    /// Gets the error for a second rule of the same program, with a placeholder for the name.
    /// </summary>
    public static string RuleDuplicate => Get();

    /// <summary>
    /// Gets the error for a row beyond the most rules there may be, with placeholders for the name and the limit.
    /// </summary>
    public static string ProgramsTooMany => Get();

    /// <summary>
    /// Gets the error for a program whose name is nothing once cleaned up, with a placeholder for what was typed.
    /// </summary>
    public static string ProgramNoName => Get();

    /// <summary>
    /// Gets the name of a state a rule can hold the pet in.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <returns>The localized name.</returns>
    public static string RuleStateName(PetState state)
    {
        return Manager.GetString($"RuleState{state}", Current) ?? $"!RuleState{state}!";
    }

    /// <summary>
    /// Gets the heading of the section with what the pet does on its own.
    /// </summary>
    public static string SettingsActions => Get();

    /// <summary>
    /// Gets the note that some actions need a pet with its own animations.
    /// </summary>
    public static string PetSupportNote => Get();

    /// <summary>
    /// Gets the heading of the note about process names taken out of the lists when the settings were loaded.
    /// </summary>
    public static string ProcessesRemovedNotice => Get();

    /// <summary>
    /// Gets the line for a process name taken out for having a space, with the name as <c>{0}</c> and the list as
    /// <c>{1}</c>.
    /// </summary>
    public static string ProcessRemovedHasSpace => Get();

    /// <summary>
    /// Gets the line for a process name taken out of a list because it is in another one, with the name as <c>{0}</c>,
    /// the list it was taken out of as <c>{1}</c> and the list it stays in as <c>{2}</c>.
    /// </summary>
    public static string ProcessRemovedInOtherList => Get();

    /// <summary>
    /// Gets the explanation for a process name with a space in it, with the name as <c>{0}</c>.
    /// </summary>
    public static string ProcessNameHasSpace => Get();

    /// <summary>
    /// Gets the explanation for a process name that is in another list, with the name as <c>{0}</c> and the list as
    /// <c>{1}</c>.
    /// </summary>
    public static string ProcessNameInOtherList => Get();

    /// <summary>
    /// Gets the heading of the system section.
    /// </summary>
    public static string SettingsSystem => Get();

    /// <summary>
    /// Gets the text of the start-at-sign-in switch.
    /// </summary>
    public static string AutoStart => Get();

    /// <summary>
    /// Gets the format of the tray menu entry that installs a found version; <c>{0}</c> is the version.
    /// </summary>
    public static string TrayUpdateTo => Get();

    /// <summary>
    /// Gets the label of the setting that lets the application look for updates by itself.
    /// </summary>
    public static string SettingsAutoCheckUpdates => Get();

    /// <summary>
    /// Gets the label of the button in the about window that looks for a newer version.
    /// </summary>
    public static string AboutCheckUpdates => Get();

    /// <summary>
    /// Gets the status shown while the application looks for a newer version.
    /// </summary>
    public static string UpdateChecking => Get();

    /// <summary>
    /// Gets the status shown when there is no newer version.
    /// </summary>
    public static string UpdateUpToDate => Get();

    /// <summary>
    /// Gets the status shown when the check for a newer version failed.
    /// </summary>
    public static string UpdateCheckFailed => Get();

    /// <summary>
    /// Gets the format of the title announcing a newer version; <c>{0}</c> is the version.
    /// </summary>
    public static string UpdateAvailable => Get();

    /// <summary>
    /// Gets the format of the text shown when a newer version has no installer to download; <c>{0}</c> is the version.
    /// </summary>
    public static string UpdateNoInstaller => Get();

    /// <summary>
    /// Gets the text shown when a newer version has no installer to download.
    /// </summary>
    public static string UpdateNoInstallerNotice => Get();

    /// <summary>
    /// Gets the reason shown when the downloaded installer does not match its checksum.
    /// </summary>
    public static string UpdateErrorChecksum => Get();

    /// <summary>
    /// Gets the reason shown when the downloaded installer could not be confirmed as complete and genuine.
    /// </summary>
    public static string UpdateErrorUnverified => Get();

    /// <summary>
    /// Gets the reason shown when the installer could not be started.
    /// </summary>
    public static string UpdateErrorLaunch => Get();

    /// <summary>
    /// Gets the reason shown for a failure that has no text of its own.
    /// </summary>
    public static string UpdateErrorGeneric => Get();

    /// <summary>
    /// Gets the text of the notification announcing a newer version.
    /// </summary>
    public static string UpdateAvailableBody => Get();

    /// <summary>
    /// Gets the title of the dialog that asks whether to install a found version.
    /// </summary>
    public static string UpdateConfirmTitle => Get();

    /// <summary>
    /// Gets the format of the line that tells the running version in the update dialog; <c>{0}</c> is the version.
    /// </summary>
    public static string UpdateCurrentVersion => Get();

    /// <summary>
    /// Gets the heading above the release notes in the update dialog.
    /// </summary>
    public static string UpdateReleaseNotes => Get();

    /// <summary>
    /// Gets the sentence in the update dialog that explains what updating does.
    /// </summary>
    public static string UpdateInstallNote => Get();

    /// <summary>
    /// Gets the label of the button that starts the update.
    /// </summary>
    public static string UpdateNow => Get();

    /// <summary>
    /// Gets the label of the button that tries a failed update again.
    /// </summary>
    public static string UpdateRetry => Get();

    /// <summary>
    /// Gets the label of the button that skips the version that was found.
    /// </summary>
    public static string UpdateSkip => Get();

    /// <summary>
    /// Gets the label of the button that leaves the update for later.
    /// </summary>
    public static string UpdateRemindLater => Get();

    /// <summary>
    /// Gets the label of the button that closes the update dialog after a failure.
    /// </summary>
    public static string UpdateClose => Get();

    /// <summary>
    /// Gets the label of the button that opens the release page.
    /// </summary>
    public static string UpdateViewRelease => Get();

    /// <summary>
    /// Gets the label of the button that stops the download.
    /// </summary>
    public static string UpdateCancelDownload => Get();

    /// <summary>
    /// Gets the format of the download progress; <c>{0}</c> is the size received, <c>{1}</c> the total size and <c>{2}</c> the speed.
    /// </summary>
    public static string UpdateProgress => Get();

    /// <summary>
    /// Gets the format of the download progress when the total size is not known; <c>{0}</c> is the size received and <c>{1}</c> the speed.
    /// </summary>
    public static string UpdateProgressUnknownTotal => Get();

    /// <summary>
    /// Gets the message shown when the installer was downloaded but did not start.
    /// </summary>
    public static string UpdateNotStarted => Get();

    /// <summary>
    /// Gets the message shown when the update cannot start because a check or an installation is running.
    /// </summary>
    public static string UpdateBusy => Get();

    /// <summary>
    /// Gets the message shown when skipping the version could not be recorded.
    /// </summary>
    public static string UpdateSkipFailed => Get();

    /// <summary>
    /// Gets the format of the status shown while the installer is downloaded; <c>{0}</c> is the version.
    /// </summary>
    public static string UpdateDownloading => Get();

    /// <summary>
    /// Gets the format of the message shown when the update could not be installed; <c>{0}</c> is the reason.
    /// </summary>
    public static string UpdateInstallFailed => Get();

    /// <summary>
    /// Gets the message for a failed start-at-sign-in change; <c>{0}</c> is the reason.
    /// </summary>
    public static string AutoStartFailed => Get();

    /// <summary>
    /// Gets the message for a minutes value out of range; <c>{0}</c> is the entry, <c>{1}</c> and <c>{2}</c> the range.
    /// </summary>
    public static string MinutesRange => Get();

    /// <summary>
    /// Gets the text of the button that saves the settings.
    /// </summary>
    public static string SettingsSave => Get();

    /// <summary>
    /// Gets the text of the button that throws away unsaved changes.
    /// </summary>
    public static string SettingsRevert => Get();

    /// <summary>
    /// Gets the note shown while there are unsaved changes.
    /// </summary>
    public static string SettingsUnsaved => Get();

    /// <summary>
    /// Gets the question asked when the panel is closed with unsaved changes.
    /// </summary>
    public static string UnsavedCloseMessage => Get();

    /// <summary>
    /// Gets the question asked when the panel is closed while an entry cannot be saved.
    /// </summary>
    public static string UnsavedInvalidCloseMessage => Get();

    /// <summary>
    /// Gets the message for a failed save; <c>{0}</c> is the reason.
    /// </summary>
    public static string SettingsSaveFailed => Get();

    /// <summary>
    /// Gets the message for settings that could not be read; <c>{0}</c> is the reason.
    /// </summary>
    public static string SettingsLoadFailed => Get();

    /// <summary>
    /// Gets the message shown when no pet at all could be loaded at start-up, before the application closes.
    /// </summary>
    public static string PetStartupFailed => Get();

    /// <summary>
    /// Gets the reason shown for a file whose content is not valid.
    /// </summary>
    public static string ErrorInvalidData => Get();

    /// <summary>
    /// Gets the reason shown for a file or folder that is missing.
    /// </summary>
    public static string ErrorNotFound => Get();

    /// <summary>
    /// Gets the reason shown for access that was denied.
    /// </summary>
    public static string ErrorAccessDenied => Get();

    /// <summary>
    /// Gets the reason shown for a file that could not be read or written.
    /// </summary>
    public static string ErrorFileInUse => Get();

    /// <summary>
    /// Gets the reason shown for a picture that could not be decoded.
    /// </summary>
    public static string ErrorImage => Get();

    /// <summary>
    /// Gets the reason shown for an error with no more specific reason.
    /// </summary>
    public static string ErrorGeneric => Get();

    /// <summary>
    /// Gets the message for a pet that could not be switched to; <c>{0}</c> is the reason.
    /// </summary>
    public static string PetSwitchFailed => Get();

    /// <summary>
    /// Gets one of the pet's casual remarks.
    /// </summary>
    /// <param name="index">
    /// Which remark, from 0 to <see cref="DeskBuddy.Domain.Chatter.ChatterPolicy.VariantCount"/> - 1; larger values
    /// wrap around.
    /// </param>
    /// <returns>The localized remark.</returns>
    public static string Chatter(int index)
    {
        var count = Domain.Chatter.ChatterPolicy.VariantCount;
        return Get($"Chatter{((index % count) + count) % count}");
    }

    /// <summary>
    /// Gets the label of the language setting.
    /// </summary>
    public static string SettingsLanguage => Get();

    /// <summary>
    /// Gets the label of the theme setting.
    /// </summary>
    public static string SettingsTheme => Get();

    /// <summary>
    /// Gets the label of the pet size setting.
    /// </summary>
    public static string SettingsPetSize => Get();

    /// <summary>
    /// Gets the label of the setting that lets the pet climb the edges of the screen.
    /// </summary>

    /// <summary>
    /// Gets the label of the setting that lets the pet say something unprompted now and then.
    /// </summary>
    public static string SettingsChatter => Get();

    /// <summary>
    /// Gets the label of the setting that lets the pet take short walks while it is coding or in a meeting.
    /// </summary>
    public static string SettingsStrollWhileBusy => Get();

    /// <summary>
    /// Gets the label of the setting that lets the pet react to clicks.
    /// </summary>
    public static string SettingsInteractionReactions => Get();

    /// <summary>
    /// Gets the label of the setting that changes the pet for another one by itself.
    /// </summary>
    public static string SettingsAutoSwitchPet => Get();

    /// <summary>
    /// Gets the label of the list of intervals between two automatic changes of the pet.
    /// </summary>
    public static string SettingsAutoSwitchPetInterval => Get();

    /// <summary>
    /// Gets the name of an interval in minutes, with <c>{0}</c> for the number.
    /// </summary>
    public static string AutoSwitchMinutes => Get();

    /// <summary>
    /// Gets the name of an interval in hours, with <c>{0}</c> for the number.
    /// </summary>
    public static string AutoSwitchHours => Get();

    /// <summary>
    /// Gets the name of the small pet size.
    /// </summary>
    public static string PetSizeSmall => Get();

    /// <summary>
    /// Gets the name of the medium pet size.
    /// </summary>
    public static string PetSizeMedium => Get();

    /// <summary>
    /// Gets the name of the large pet size.
    /// </summary>
    public static string PetSizeLarge => Get();

    /// <summary>
    /// Gets the name of the choice that follows the system language.
    /// </summary>
    public static string LanguageAuto => Get();

    /// <summary>
    /// Gets the name of the Simplified Chinese choice.
    /// </summary>
    public static string LanguageZhCN => Get();

    /// <summary>
    /// Gets the name of the Traditional Chinese choice.
    /// </summary>
    public static string LanguageZhHant => Get();

    /// <summary>
    /// Gets the name of the English choice.
    /// </summary>
    public static string LanguageEn => Get();

    /// <summary>
    /// Gets the name of the choice that follows the system theme.
    /// </summary>
    public static string ThemeAuto => Get();

    /// <summary>
    /// Gets the name of the light theme choice.
    /// </summary>
    public static string ThemeLight => Get();

    /// <summary>
    /// Gets the name of the dark theme choice.
    /// </summary>
    public static string ThemeDark => Get();

    /// <summary>
    /// Gets the label of the setting that picks the animation played when another pet is switched to.
    /// </summary>
    public static string SettingsSwitchEffect => Get();

    /// <summary>
    /// Gets the name of the choice that picks a different switch animation at random every time.
    /// </summary>
    public static string SwitchEffectRandom => Get();

    /// <summary>
    /// Gets the name of the flying saucer switch animation.
    /// </summary>
    public static string SwitchEffectUfo => Get();

    /// <summary>
    /// Gets the name of the claw machine switch animation.
    /// </summary>
    public static string SwitchEffectClaw => Get();

    /// <summary>
    /// Gets the name of the magic smoke switch animation.
    /// </summary>
    public static string SwitchEffectSmoke => Get();

    /// <summary>
    /// Gets the name of the teleport beam switch animation.
    /// </summary>
    public static string SwitchEffectBeam => Get();

    /// <summary>
    /// Gets the short explanation of what the pet is doing in a state, shown when the mouse rests on it.
    /// </summary>
    /// <param name="state">The state the pet is in.</param>
    /// <returns>The localized explanation, or <see langword="null"/> if the state needs none.</returns>
    public static string? StateHint(PetState state)
    {
        return Manager.GetString($"StateHint{state}", Current);
    }

    /// <summary>
    /// Gets the heading of the scenarios section.
    /// </summary>
    public static string SettingsScenarios => Get();

    /// <summary>
    /// Gets the label of the box for the time the working day ends.
    /// </summary>
    public static string ClockOutTimeLabel => Get();

    /// <summary>
    /// Gets the text of the switch for all scenarios.
    /// </summary>
    public static string ScenariosEnabled => Get();

    /// <summary>
    /// Gets the hint that a scenario's explanation is in its tooltip.
    /// </summary>
    public static string ScenariosHoverHint => Get();

    /// <summary>
    /// Gets the short name of one scenario, shown next to its switch.
    /// </summary>
    /// <param name="state">The scenario, identified by the state the pet shows for it.</param>
    /// <returns>The localized name.</returns>
    public static string ScenarioName(PetState state)
    {
        return Manager.GetString($"ScenarioName{state}", Current) ?? $"!ScenarioName{state}!";
    }

    /// <summary>
    /// Gets the explanation of one scenario, shown as a tooltip of its switch.
    /// </summary>
    /// <param name="state">The scenario, identified by the state the pet shows for it.</param>
    /// <returns>The localized text.</returns>
    public static string ScenarioLabel(PetState state)
    {
        return Manager.GetString($"Scenario{state}", Current) ?? $"!Scenario{state}!";
    }

    /// <summary>
    /// Gets the name of a process list, for saying where a process already is.
    /// </summary>
    /// <param name="kind">The list.</param>
    /// <returns>The localized name.</returns>
    public static string ProcessListName(ProcessListKind kind)
    {
        return Manager.GetString($"ProcessList{kind}", Current) ?? $"!ProcessList{kind}!";
    }

    /// <summary>
    /// Gets the short remark that goes with a state the pet acts out.
    /// </summary>
    /// <param name="code">The state the remark belongs to and its wording, packed by <see cref="RemarkCode"/>.</param>
    /// <returns>The localized remark, or an empty string if that state has none.</returns>
    public static string Remark(int code)
    {
        var (state, variant) = RemarkCode.Decode(code);
        var text = (variant > 0 ? Manager.GetString($"Remark{state}{variant}", Current) : null)
            ?? Manager.GetString($"Remark{state}", Current)
            ?? string.Empty;
        return state == PetState.Chime ? string.Format(CultureInfo.CurrentCulture, text, variant) : text;
    }

    /// <summary>
    /// Looks up a string by its key, for the places that only know the key as text (the bindings of XAML).
    /// </summary>
    /// <param name="key">The resource key, which is the name of a property of this class.</param>
    /// <returns>The localized text for the current UI culture, or <c>!key!</c> if it is missing.</returns>
    public static string Lookup(string key)
    {
        return Get(key);
    }

    /// <summary>
    /// Looks up a string by the name of the calling property.
    /// </summary>
    /// <param name="key">The resource key; filled in automatically with the caller's name.</param>
    /// <returns>The localized text for the current UI culture, or <c>!key!</c> if it is missing.</returns>
    private static string Get([CallerMemberName] string key = "")
    {
        return Manager.GetString(key, Current) ?? $"!{key}!";
    }
}

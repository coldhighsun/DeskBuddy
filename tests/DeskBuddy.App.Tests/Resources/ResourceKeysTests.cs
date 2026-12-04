using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using DeskBuddy.App.Resources;
using DeskBuddy.Domain.Messages;
using DeskBuddy.Domain.Settings;

namespace DeskBuddy.App.Tests.Resources;

/// <summary>
/// Checks that the resource files and <see cref="Strings"/> agree on their keys, so a typo or a text added to one language
/// only shows up here and not as a <c>!Key!</c> in the interface.
/// </summary>
public sealed class ResourceKeysTests
{
    /// <summary>
    /// Reads the embedded resources the same way <see cref="Strings"/> does.
    /// </summary>
    private static readonly ResourceManager Manager = new("DeskBuddy.App.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>
    /// The languages other than the default one, which is Chinese (<c>Strings.resx</c>).
    /// </summary>
    public static TheoryData<string> OtherLanguages => ["en", "zh-Hant"];

    /// <summary>
    /// Every text of the default language has a counterpart in each other language, and the other way round.
    /// </summary>
    /// <param name="language">The other language.</param>
    [Theory]
    [MemberData(nameof(OtherLanguages))]
    public void Keys_OtherLanguage_MatchesTheDefaultLanguage(string language)
    {
        // Arrange
        var defaultKeys = KeysOf(CultureInfo.InvariantCulture);

        // Act
        var keys = KeysOf(CultureInfo.GetCultureInfo(language));

        // Assert
        keys.Except(defaultKeys).Should().BeEmpty("these keys are missing from Strings.resx");
        defaultKeys.Except(keys).Should().BeEmpty($"these keys are missing from the {language} resource file");
    }

    /// <summary>
    /// Every property of <see cref="Strings"/> that reads a text by its own name finds that text; otherwise the interface
    /// would show <c>!Name!</c>.
    /// </summary>
    [Fact]
    public void Properties_EveryTextProperty_HasAKeyInTheDefaultLanguage()
    {
        // Arrange
        var defaultKeys = KeysOf(CultureInfo.InvariantCulture);

        // Act
        var missing = TextProperties().Where(name => !defaultKeys.Contains(name)).ToList();

        // Assert
        missing.Should().BeEmpty();
    }

    /// <summary>
    /// Every key is read by a property of <see cref="Strings"/> or is one of the families whose key is put together from a
    /// value (a state, a process list, a number); anything else is a text nobody shows.
    /// </summary>
    [Fact]
    public void Keys_EveryKey_IsReadSomewhere()
    {
        // Arrange
        var properties = TextProperties().ToHashSet(StringComparer.Ordinal);

        // Act
        var unused = KeysOf(CultureInfo.InvariantCulture)
            .Where(key => !properties.Contains(key) && !IsComposedKey(key))
            .ToList();

        // Assert
        unused.Should().BeEmpty();
    }

    /// <summary>
    /// Reads the keys of one language's resource file only, without those it would take from its parent.
    /// </summary>
    /// <param name="culture">The language.</param>
    /// <returns>The keys.</returns>
    private static HashSet<string> KeysOf(CultureInfo culture)
    {
        var set = Manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        set.Should().NotBeNull($"the resources of '{culture.Name}' are part of the application");
        return set!.Cast<DictionaryEntry>().Select(entry => (string)entry.Key).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// Lists the properties of <see cref="Strings"/> that return a text and take no argument.
    /// </summary>
    /// <returns>The property names, which are the keys they read.</returns>
    private static IEnumerable<string> TextProperties()
    {
        return typeof(Strings)
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0)
            .Select(property => property.Name);
    }

    /// <summary>
    /// Tells whether a key is one that <see cref="Strings"/> puts together from a value rather than reading by a property.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> if it belongs to one of those families.</returns>
    private static bool IsComposedKey(string key)
    {
        return IsNumbered(key, "Chatter")
            || IsNamed<PetState>(key, "PetStateName")
            || IsNamed<PetState>(key, "StateHint")
            || IsNamed<PetState>(key, "ScenarioName")
            || IsNamed<PetState>(key, "Scenario")
            || IsNamed<PetState>(key, "RuleState")
            || IsNamed<ProcessListKind>(key, "ProcessList")
            || IsRemark(key);
    }

    /// <summary>
    /// Tells whether a key is a prefix followed by a number.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="prefix">The prefix.</param>
    /// <returns><see langword="true"/> if the rest of the key is a number.</returns>
    private static bool IsNumbered(string key, string prefix)
    {
        return key.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(key.AsSpan(prefix.Length), out _);
    }

    /// <summary>
    /// Tells whether a key is a prefix followed by the name of a member of an enumeration.
    /// </summary>
    /// <typeparam name="TEnum">The enumeration.</typeparam>
    /// <param name="key">The key.</param>
    /// <param name="prefix">The prefix.</param>
    /// <returns><see langword="true"/> if the rest of the key names a member.</returns>
    private static bool IsNamed<TEnum>(string key, string prefix)
        where TEnum : struct, Enum
    {
        return key.StartsWith(prefix, StringComparison.Ordinal)
            && Enum.TryParse<TEnum>(key[prefix.Length..], out var value)
            && Enum.IsDefined(value);
    }

    /// <summary>
    /// Tells whether a key is a remark: <c>Remark</c>, a state, and optionally the number of the wording.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    private static bool IsRemark(string key)
    {
        if (!key.StartsWith("Remark", StringComparison.Ordinal))
        {
            return false;
        }

        var rest = key["Remark".Length..].TrimEnd("0123456789".ToCharArray());
        return Enum.TryParse<PetState>(rest, out var state) && Enum.IsDefined(state);
    }
}

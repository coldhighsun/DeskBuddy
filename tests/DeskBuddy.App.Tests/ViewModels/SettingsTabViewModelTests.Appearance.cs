using System.Globalization;
using DeskBuddy.App.Resources;
using System.IO;
using System.Windows.Media;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Domain.Scenarios;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Language, theme, switch effect and pet size.
/// </content>
public partial class SettingsTabViewModelTests
{
    /// <summary>
    /// The chosen language is stored, and the settings are shown with the language they hold.
    /// </summary>
    [Fact]
    public async Task SelectedLanguage_Changed_IsStored()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { Language = AppLanguage.ZhCN };
        await CreateAsync();
        var shownAtStart = _viewModel.SelectedLanguage;

        // Act
        _viewModel.SelectedLanguage = AppLanguage.En;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be(AppLanguage.ZhCN);
        _settings.Current.Language.Should().Be(AppLanguage.En);
        _viewModel.Languages.Select(option => option.Value).Should().Equal(AppLanguage.Auto, AppLanguage.ZhCN, AppLanguage.En, AppLanguage.ZhHant);
    }

    /// <summary>
    /// When the interface language changes, the names in the lists of languages and themes and the scenario switches are
    /// written again in the new language, without making the view model anew.
    /// </summary>
    [Fact]
    public async Task LanguageChanged_Raised_WritesTheNamesAgain()
    {
        // Arrange
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            await CreateAsync();
            var themeBefore = _viewModel.Themes[1].Label;
            var scenarioBefore = _viewModel.Scenarios[0].Label;

            // Act
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
            LocalizedStrings.Instance.NotifyLanguageChanged();

            // Assert
            _viewModel.Themes[1].Label.Should().Be(Strings.ThemeLight).And.NotBe(themeBefore);
            _viewModel.Scenarios[0].Label.Should().Be(Strings.ScenarioName(_viewModel.Scenarios[0].State)).And.NotBe(scenarioBefore);
            _viewModel.Languages[0].Label.Should().Be(Strings.LanguageAuto);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>
    /// The chosen theme is stored, and the settings are shown with the theme they hold.
    /// </summary>
    [Fact]
    public async Task SelectedTheme_Changed_IsStored()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { Theme = AppTheme.Light };
        await CreateAsync();
        var shownAtStart = _viewModel.SelectedTheme;

        // Act
        _viewModel.SelectedTheme = AppTheme.Dark;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be(AppTheme.Light);
        _settings.Current.Theme.Should().Be(AppTheme.Dark);
        _viewModel.Themes.Select(option => option.Value).Should().Equal(AppTheme.Auto, AppTheme.Light, AppTheme.Dark);
    }

    /// <summary>
    /// The chosen switch animation is stored, and the settings are shown with the animation they hold.
    /// </summary>
    [Fact]
    public async Task SelectedSwitchEffect_Changed_IsStored()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { SwitchEffect = PetSwitchEffect.Smoke };
        await CreateAsync();
        var shownAtStart = _viewModel.SelectedSwitchEffect;

        // Act
        _viewModel.SelectedSwitchEffect = PetSwitchEffect.Beam;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be(PetSwitchEffect.Smoke);
        _settings.Current.SwitchEffect.Should().Be(PetSwitchEffect.Beam);
        _viewModel.SwitchEffects.Select(option => option.Value).Should().Equal(Enum.GetValues<PetSwitchEffect>());
        _viewModel.SwitchEffects.Should().OnlyContain(option => option.Label.Length > 0);
    }

    /// <summary>
    /// The chosen pet size is stored, and the settings are shown with the size they hold.
    /// </summary>
    [Fact]
    public async Task SelectedSize_Changed_IsStored()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { Size = PetSize.Large };
        await CreateAsync();
        var shownAtStart = _viewModel.SelectedSize;

        // Act
        _viewModel.SelectedSize = PetSize.Small;
        await _viewModel.TrySaveAsync();

        // Assert
        shownAtStart.Should().Be(PetSize.Large);
        _settings.Current.Size.Should().Be(PetSize.Small);
        _viewModel.SizeChoices.Select(choice => choice.Size).Should().Equal(PetSize.Small, PetSize.Medium, PetSize.Large);
    }

    /// <summary>
    /// Without installed pets the sizes are still offered, by name only.
    /// </summary>
    [Fact]
    public async Task SizeChoices_NoPets_AreOfferedWithoutPictures()
    {
        // Arrange
        await CreateAsync();

        // Assert
        _viewModel.SizeChoices.Should().HaveCount(3);
        _viewModel.SizeChoices.Should().OnlyContain(choice => choice.Picture == null && choice.Width == 0);
    }

    /// <summary>
    /// The sizes show the pet in use at the size each gives it, and follow the pet when another one is chosen.
    /// </summary>
    [Fact]
    public async Task SizeChoices_PetChosen_ShowThatPetAtEachSize()
    {
        // Arrange
        var catalog = new FakePetCatalog("cat", "mouse");
        var loader = new FakePetLoader();
        loader.Available.Add("cat");
        loader.Available.Add("mouse");
        var pets = new InstalledPets(catalog, loader, _ => TestPicture);
        await pets.RefreshAsync();
        await CreateAsync(pets);

        // Act
        var forDefaultPet = _viewModel.SizeChoices.Select(choice => choice.Width).ToList();
        await _settings.UpdateAsync(settings => settings with { PetName = "mouse" }, TestContext.Current.CancellationToken);
        var forMouse = _viewModel.SizeChoices.Select(choice => choice.Width).ToList();

        // Assert
        forDefaultPet.Should().OnlyContain(width => width == 0);
        forMouse.Should().Equal(48, 64, 96);
    }

    /// <summary>
    /// When the pets become known after the tab was made, the sizes are drawn again with the pet in use.
    /// </summary>
    [Fact]
    public async Task SizeChoices_PetsFoundLater_AreDrawnAgain()
    {
        // Arrange
        var catalog = new FakePetCatalog(PetSettings.DefaultPetName);
        var loader = new FakePetLoader();
        loader.Available.Add(PetSettings.DefaultPetName);
        var pets = new InstalledPets(catalog, loader, _ => TestPicture);
        await CreateAsync(pets);
        var before = _viewModel.SizeChoices.Select(choice => choice.Width).ToList();

        // Act
        await pets.RefreshAsync();

        // Assert
        before.Should().OnlyContain(width => width == 0);
        _viewModel.SizeChoices.Select(choice => choice.Width).Should().OnlyContain(width => width > 0);
    }

    /// <summary>
    /// A change of the installed pets draws the sizes again, but leaves what the user is typing in the rest of the tab
    /// as it is.
    /// </summary>
    [Fact]
    public async Task SizeChoices_PetsChangedWhileEditing_KeepsUnappliedEntries()
    {
        // Arrange
        var catalog = new FakePetCatalog();
        var loader = new FakePetLoader();
        loader.Available.Add(PetSettings.DefaultPetName);
        var pets = new InstalledPets(catalog, loader, _ => TestPicture);
        await CreateAsync(pets);
        _viewModel.ChatProcessesText = "My Chat";

        // Act
        catalog.Names = [PetSettings.DefaultPetName];
        await pets.RefreshAsync();

        // Assert
        _viewModel.ChatProcessesText.Should().Be("My Chat");
        _viewModel.ChatProcessesError.Should().NotBeEmpty();
        _viewModel.SizeChoices.Should().OnlyContain(choice => choice.Width > 0);
    }

    /// <summary>
    /// The sizes are made again only when something they show changed, not for every change of the settings.
    /// </summary>
    [Fact]
    public async Task SizeChoices_UnrelatedSettingChanged_AreNotMadeAgain()
    {
        // Arrange
        await CreateAsync();
        var before = _viewModel.SizeChoices;

        // Act
        await _settings.UpdateAsync(settings => settings with { ChatterEnabled = !settings.ChatterEnabled }, TestContext.Current.CancellationToken);

        // Assert
        _viewModel.SizeChoices.Should().BeSameAs(before);
    }

    /// <summary>
    /// Choosing another size makes the sizes again, once, so that the new one is marked.
    /// </summary>
    [Fact]
    public async Task SizeChoices_SizeChosen_AreMadeAgain()
    {
        // Arrange
        await CreateAsync();
        var before = _viewModel.SizeChoices;

        // Act
        _viewModel.ChooseSizeCommand.Execute(PetSize.Large);

        // Assert
        _viewModel.SizeChoices.Should().NotBeSameAs(before);
    }

    /// <summary>
    /// Pressing the button of a size stores that size, like choosing it any other way, and marks that size as the one in
    /// use at once.
    /// </summary>
    [Fact]
    public async Task ChooseSizeCommand_Executed_StoresSizeAndMarksIt()
    {
        // Arrange
        await CreateAsync();

        // Act
        _viewModel.ChooseSizeCommand.Execute(PetSize.Large);
        await _viewModel.TrySaveAsync();

        // Assert
        _settings.Current.Size.Should().Be(PetSize.Large);
        _viewModel.SizeChoices.Where(choice => choice.IsCurrent).Select(choice => choice.Size).Should().Equal(PetSize.Large);
    }

    /// <summary>
    /// The size in use is marked among the choices when the tab is made.
    /// </summary>
    [Fact]
    public async Task SizeChoices_StoredSize_IsMarkedAsCurrent()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { Size = PetSize.Small };

        // Act
        await CreateAsync();

        // Assert
        _viewModel.SizeChoices.Where(choice => choice.IsCurrent).Select(choice => choice.Size).Should().Equal(PetSize.Small);
    }
}

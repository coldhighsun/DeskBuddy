using DeskBuddy.App.Resources;
using System.IO;
using Microsoft.Extensions.Logging;
using DeskBuddy.App.Rendering;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Application.Abstractions;

namespace DeskBuddy.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="PetsTabViewModel"/>. They share the "InterfaceLanguage" collection with the tests that announce a
/// change of language through the shared <c>LocalizedStrings</c>, which makes every live tab refresh its cards; run at the
/// same time, that replaced cards in the middle of a test.
/// </summary>
[Collection("InterfaceLanguage")]
public partial class PetsTabViewModelTests
{
    /// <summary>
    /// The storage behind the settings.
    /// </summary>
    private readonly FakeSettingsStore _store = new();

    /// <summary>
    /// The pet loader behind the tab and the pet switcher.
    /// </summary>
    private readonly FakePetLoader _loader = new();

    /// <summary>
    /// The pets the catalog lists.
    /// </summary>
    private readonly FakePetCatalog _catalog = new();

    /// <summary>
    /// The names of the pictures the tab asked to have cut out ahead of time.
    /// </summary>
    private readonly List<string> _preloaded = [];

    /// <summary>
    /// The sets of picture names the tab asked to keep, one for each time it did.
    /// </summary>
    private readonly List<string[]> _retained = [];

    /// <summary>
    /// The questions the tab asked before deleting a pet: the pet, and whether the question was about deleting for good.
    /// </summary>
    private readonly List<(string Name, bool Permanently)> _confirmations = [];

    /// <summary>
    /// The answers to give to the questions one after the other; once they are used up, <see cref="_confirmAnswer"/>.
    /// </summary>
    private readonly Queue<bool> _confirmAnswers = new();

    /// <summary>
    /// The answer the user gives to the question about deleting a pet, unless <see cref="_confirmAnswers"/> says otherwise.
    /// </summary>
    private bool _confirmAnswer = true;

    /// <summary>
    /// What the preload fails with, or <see langword="null"/> if it works.
    /// </summary>
    private Exception? _preloadFailure;

    /// <summary>
    /// A picture to give for any file, as the pictures that were read.
    /// </summary>
    private static readonly System.Windows.Media.Imaging.BitmapSource Picture = MakePicture();

    /// <summary>
    /// Whether the pictures can be read: when not, the pets load but have no picture, as with a corrupt atlas.
    /// </summary>
    private bool _picturesAvailable = true;

    /// <summary>
    /// The settings service.
    /// </summary>
    private SettingsService _settings = null!;

    /// <summary>
    /// The view model under test, created by <see cref="CreateAsync"/>.
    /// </summary>
    private PetsTabViewModel _viewModel = null!;

    /// <summary>
    /// A refresh lists the installed pets in the order of the catalog, and marks the one in use.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_InstalledPets_ListsThemAndMarksTheCurrentOne()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal(PetSettings.DefaultPetName, "cat");
        _viewModel.Cards.Select(card => card.IsCurrent).Should().Equal(true, false);
        _viewModel.IsEmpty.Should().BeFalse();
    }

    /// <summary>
    /// After the interface language changed, a refresh makes the cards again, as they hold text in the language they were
    /// made in; the pet being previewed stays picked.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_LanguageChanged_MakesTheCardsAgain()
    {
        // Arrange
        var original = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en");
            await CreateAsync(PetSettings.DefaultPetName, "cat");
            await _viewModel.RefreshAsync();
            var before = _viewModel.Cards.ToList();
            _viewModel.SelectCard(before[1]);

            // Act
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("zh-CN");
            await _viewModel.RefreshAsync();

            // Assert
            _viewModel.Cards.Should().NotIntersectWith(before);
            _viewModel.SelectedCard!.FolderName.Should().Be("cat");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>
    /// While the interface language stays the same, a refresh keeps the cards that were made.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_LanguageUnchanged_KeepsTheCards()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        var before = _viewModel.Cards.ToList();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Should().Equal(before);
    }

    /// <summary>
    /// With no pet installed the tab says so.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_NoPets_IsEmpty()
    {
        // Arrange
        await CreateAsync();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Should().BeEmpty();
        _viewModel.IsEmpty.Should().BeTrue();
    }

    /// <summary>
    /// Before the first look at the pets the tab is loading, and does not claim that no pet is installed; afterwards it is
    /// not loading any more.
    /// </summary>
    [Fact]
    public async Task IsLoading_BeforeAndAfterFirstRefresh_IsTrueThenFalseWithoutBeingEmpty()
    {
        // Arrange
        await CreateAsync();

        // Assert
        _viewModel.IsLoading.Should().BeTrue();
        _viewModel.IsEmpty.Should().BeFalse();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.IsLoading.Should().BeFalse();
        _viewModel.IsEmpty.Should().BeTrue();
    }

    /// <summary>
    /// A pet that cannot be loaded is listed with the reason, and cannot be chosen.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetCannotBeLoaded_ListsItWithTheReason()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        var broken = _viewModel.Cards.Single(card => card.FolderName == "broken");
        broken.IsAvailable.Should().BeFalse();
        broken.LoadError.Should().Contain(Strings.ErrorInvalidData);
    }

    /// <summary>
    /// The card shows the name from the pet's manifest but selects by the name of its folder.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_ManifestNameDiffersFromFolder_ShowsManifestNameAndKeepsFolder()
    {
        // Arrange
        await CreateAsync("cat-folder");
        _loader.DisplayNames["cat-folder"] = "Tom";

        // Act
        await _viewModel.RefreshAsync();
        await _viewModel.UseCommand.ExecuteAsync(_viewModel.Cards.Single());

        // Assert
        _viewModel.Cards.Single().DisplayName.Should().Be("Tom");
        _settings.Current.PetName.Should().Be("cat-folder");
    }

    /// <summary>
    /// Refreshing again does not load the pets that are already loaded.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_Twice_LoadsEachPetOnce()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _loader.Requested.Should().Equal(PetSettings.DefaultPetName, "cat");
    }

    /// <summary>
    /// A pet that appears after the first refresh is picked up by the next, and one that was removed goes.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetsInstalledAndRemoved_FollowsTheCatalog()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        _loader.Available.Add("fox");
        _catalog.Names = [PetSettings.DefaultPetName, "fox"];

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal(PetSettings.DefaultPetName, "fox");
    }

    /// <summary>
    /// A pet that could not be loaded gets another try once it has been repaired.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_BrokenPetRepaired_IsLoadedAgain()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "broken");
        await _viewModel.RefreshAsync();
        _loader.Available.Add("broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single(card => card.FolderName == "broken").IsAvailable.Should().BeTrue();
    }

    /// <summary>
    /// Picking a pet applies it and moves the mark to it.
    /// </summary>
    [Fact]
    public async Task UseCommand_AvailablePet_IsAppliedAndMarked()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");

        // Act
        await _viewModel.UseCommand.ExecuteAsync(cat);
        await EventuallyAsync(() => _loader.Requested.Count(name => name == "cat") > 1);

        // Assert
        _settings.Current.PetName.Should().Be("cat");
        _viewModel.Cards.Select(card => card.IsCurrent).Should().Equal(false, true);
        _viewModel.PetError.Should().BeEmpty();
    }

    /// <summary>
    /// Picking the pet already in use changes nothing.
    /// </summary>
    [Fact]
    public async Task UseCommand_CurrentPet_SavesNothing()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        var savesBefore = _store.SaveCount;

        // Act
        await _viewModel.UseCommand.ExecuteAsync(_viewModel.Cards[0]);

        // Assert
        _store.SaveCount.Should().Be(savesBefore);
    }

    /// <summary>
    /// A pet that could not be loaded cannot be picked.
    /// </summary>
    [Fact]
    public async Task UseCommand_BrokenPet_ChangesNothing()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "broken");
        await _viewModel.RefreshAsync();

        // Act
        await _viewModel.UseCommand.ExecuteAsync(_viewModel.Cards.Single(card => card.FolderName == "broken"));

        // Assert
        _settings.Current.PetName.Should().Be(PetSettings.DefaultPetName);
    }

    /// <summary>
    /// A pet that loaded for the preview but cannot be switched to goes back to the one in use, with a message.
    /// </summary>
    [Fact]
    public async Task UseCommand_SwitchFails_RevertsMarkAndExplains()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        _loader.Available.Remove("cat");
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");

        // Act
        await _viewModel.UseCommand.ExecuteAsync(cat);
        await EventuallyAsync(() => _viewModel.PetError.Length > 0 && _viewModel.Cards[0].IsCurrent);

        // Assert
        _settings.Current.PetName.Should().Be(PetSettings.DefaultPetName);
        _viewModel.Cards.Select(card => card.IsCurrent).Should().Equal(true, false);
        _viewModel.PetError.Should().NotBeEmpty();
    }

    /// <summary>
    /// With a folder for the user's own pets, the tab offers to open it and does so when asked.
    /// </summary>
    [Fact]
    public async Task OpenPetsFolderCommand_FolderGiven_OpensIt()
    {
        // Arrange
        await CreateAsync();
        var opened = 0;
        var tab = new PetsTabViewModel(
            _settings,
            _catalog,
            _loader,
            new PetSwitcher(_settings, _loader, _catalog, _settings.Current.PetName, _ => { }, NullLogger<PetSwitcher>.Instance),
            _ => null,
            openPetsFolder: () => opened++);

        // Act
        tab.OpenPetsFolderCommand.Execute(null);

        // Assert
        tab.CanOpenPetsFolder.Should().BeTrue();
        opened.Should().Be(1);
    }

    /// <summary>
    /// Without a folder for the user's own pets there is nothing to open.
    /// </summary>
    [Fact]
    public async Task CanOpenPetsFolder_NoFolder_IsFalse()
    {
        // Arrange
        await CreateAsync();

        // Act
        var canOpen = _viewModel.CanOpenPetsFolder;

        // Assert
        canOpen.Should().BeFalse();
    }

    /// <summary>
    /// A failure to list the pets in a quiet refresh is only logged; the task completes and the tab stops loading, so nothing is
    /// left unobserved to show up as a crash.
    /// </summary>
    [Fact]
    public async Task RefreshQuietlyAsync_CatalogFails_LogsAndCompletes()
    {
        // Arrange
        await CreateAsync();
        var failing = new PetsTabViewModel(
            _settings,
            new FailingCatalog(),
            _loader,
            new PetSwitcher(_settings, _loader, _catalog, _settings.Current.PetName, _ => { }, NullLogger<PetSwitcher>.Instance),
            _ => null);
        var logger = new RecordingLogger<PetsTabViewModel>();

        // Act
        await failing.RefreshQuietlyAsync(logger);

        // Assert
        logger.Levels.Should().Equal(LogLevel.Warning);
        failing.IsLoading.Should().BeFalse();
    }

    /// <summary>
    /// A pet that loaded but whose pictures could not be read is loaded again by the next refresh, and has its picture once it
    /// can be read (the atlas has been repaired).
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetWithoutPicture_IsLoadedAgainAndPickedUpOnceRepaired()
    {
        // Arrange
        _picturesAvailable = false;
        await CreateAsync("cat");
        await _viewModel.RefreshAsync();
        _viewModel.Cards.Single().HasPicture.Should().BeFalse();
        _loader.Requested.Clear();
        _picturesAvailable = true;

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _loader.Requested.Should().Equal("cat");
        _viewModel.Cards.Single().HasPicture.Should().BeTrue();
        _viewModel.Cards.Single().CurrentFrame.Should().BeSameAs(Picture);
    }

    /// <summary>
    /// Makes a small frozen picture.
    /// </summary>
    /// <returns>The picture.</returns>
    private static System.Windows.Media.Imaging.BitmapSource MakePicture()
    {
        var picture = System.Windows.Media.Imaging.BitmapSource.Create(1, 1, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, new byte[4], 4);
        picture.Freeze();
        return picture;
    }

    /// <summary>
    /// A quiet refresh that works lists the pets like a refresh does.
    /// </summary>
    [Fact]
    public async Task RefreshQuietlyAsync_PetsInstalled_ListsThem()
    {
        // Arrange
        await CreateAsync("cat");

        // Act
        await _viewModel.RefreshQuietlyAsync(NullLogger.Instance);

        // Assert
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat");
    }

    /// <summary>
    /// A refresh that finds the same pets does not hand the list over again, as that makes the tab build every card anew,
    /// which shows as a flash each time the panel is opened.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_SamePets_DoesNotReplaceTheList()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        var list = _viewModel.Cards;
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Should().BeSameAs(list);
        changes.Should().NotContain(nameof(PetsTabViewModel.Cards));
    }

    /// <summary>
    /// A pet that still fails in the same way when it is loaded again keeps its card, so a broken pet does not make the
    /// panel build every card anew each time it is opened.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_BrokenPetStillBroken_KeepsTheListAndItsCard()
    {
        // Arrange
        await CreateAsync("cat", "broken");
        await _viewModel.RefreshAsync();
        var list = _viewModel.Cards;
        var brokenCard = _viewModel.Cards.Single(card => card.FolderName == "broken");
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Should().BeSameAs(list);
        _viewModel.Cards.Single(card => card.FolderName == "broken").Should().BeSameAs(brokenCard);
        changes.Should().NotContain(nameof(PetsTabViewModel.Cards));
    }

    /// <summary>
    /// A broken pet that has been repaired gets a new card, and the list is handed over so that it shows.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_BrokenPetRepaired_GetsANewWorkingCard()
    {
        // Arrange
        await CreateAsync("cat", "broken");
        await _viewModel.RefreshAsync();
        var brokenCard = _viewModel.Cards.Single(card => card.FolderName == "broken");
        brokenCard.IsAvailable.Should().BeFalse();
        _loader.Available.Add("broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        var repaired = _viewModel.Cards.Single(card => card.FolderName == "broken");
        repaired.Should().NotBeSameAs(brokenCard);
        repaired.IsAvailable.Should().BeTrue();
    }

    /// <summary>
    /// A pet that fails for another reason than before gets a card that says so.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_BrokenPetFailsDifferently_GetsANewCard()
    {
        // Arrange
        await CreateAsync("cat", "broken");
        await _viewModel.RefreshAsync();
        var brokenCard = _viewModel.Cards.Single(card => card.FolderName == "broken");
        _picturesAvailable = false;
        _loader.Available.Add("broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single(card => card.FolderName == "broken").Should().NotBeSameAs(brokenCard);
    }

    /// <summary>
    /// A refresh that finds a pet more does hand the new list over.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetAdded_ReplacesTheList()
    {
        // Arrange
        await CreateAsync("cat");
        await _viewModel.RefreshAsync();
        _loader.Available.Add("dog");
        _catalog.Names = ["cat", "dog"];

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat", "dog");
    }

    /// <summary>
    /// Each row says where its pet comes from: the user's own folder, or the application.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_UsersPetAndShippedPet_ShowTheirOrigin()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");
        cat.OriginText.Should().Be(Strings.PetsOriginShipped);
        cat.OriginToolTip.Should().Be(Strings.PetsOriginShippedTip);
        dog.OriginText.Should().Be(Strings.PetsOriginUser);
        dog.OriginToolTip.Should().Be(Strings.PetsOriginUserTip);
    }

    /// <summary>
    /// A pet that turns out to be in the user's folder when the list is looked at again (the user put a copy of it there)
    /// gets the label of a pet of the user's, and the card is told, so the row changes without being made anew.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetNowInUsersFolder_OriginChangesOnTheSameCard()
    {
        // Arrange
        await CreateAsync("cat");
        await _viewModel.RefreshAsync();
        var cat = _viewModel.Cards.Single();
        var changed = new List<string?>();
        cat.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _catalog.Removable.Add("cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single().Should().BeSameAs(cat);
        cat.OriginText.Should().Be(Strings.PetsOriginUser);
        changed.Should().Contain([nameof(PetCardViewModel.OriginText), nameof(PetCardViewModel.OriginToolTip)]);
    }

    /// <summary>
    /// A pet that was loaded has the line about the size of its pictures and its states, which every row shows; a pet that
    /// could not be loaded has none.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_LoadedAndBrokenPet_OnlyTheLoadedOneHasInfoText()
    {
        // Arrange
        await CreateAsync("cat", "broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single(card => card.FolderName == "cat").InfoText.Should().NotBeNullOrWhiteSpace();
        _viewModel.Cards.Single(card => card.FolderName == "broken").InfoText.Should().BeEmpty();
    }

    /// <summary>
    /// A catalog that cannot be read.
    /// </summary>
    private sealed class FailingCatalog : IPetCatalog
    {
        /// <inheritdoc />
        public IReadOnlyList<string> GetPetNames()
        {
            throw new IOException("the pets folder cannot be read");
        }

        /// <inheritdoc />
        public string GetPetDirectory(string name)
        {
            return Path.Combine("pets", name);
        }

        /// <inheritdoc />
        public bool CanRemove(string name)
        {
            return false;
        }

        /// <inheritdoc />
        public Task<PetRemoval> RemoveAsync(string name, bool permanently = false)
        {
            return Task.FromResult(PetRemoval.NotRemovable);
        }
    }

    /// <summary>
    /// Creates the view model over fakes.
    /// </summary>
    /// <param name="pets">The pet names the catalog lists; all of them load except one named <c>broken</c>.</param>
    /// <returns>A task that completes when the view model is ready.</returns>
    private async Task CreateAsync(params string[] pets)
    {
        _settings = new SettingsService(_store);
        await _settings.InitializeAsync();

        _catalog.Names = pets;
        foreach (var pet in pets.Where(pet => pet != "broken"))
        {
            _loader.Available.Add(pet);
        }

        var switcher = new PetSwitcher(
            _settings,
            _loader,
            _catalog,
            _settings.Current.PetName,
            _ => { },
            NullLogger<PetSwitcher>.Instance);
        _viewModel = new PetsTabViewModel(
            _settings,
            _catalog,
            _loader,
            switcher,
            _ => _picturesAvailable ? Picture : null,
            names =>
            {
                _preloaded.AddRange(names);
                return _preloadFailure is null ? Task.CompletedTask : Task.FromException(_preloadFailure);
            },
            retain: names => _retained.Add([.. names]),
            confirmDelete: (card, permanently) =>
            {
                _confirmations.Add((card.FolderName, permanently));
                return _confirmAnswers.Count > 0 ? _confirmAnswers.Dequeue() : _confirmAnswer;
            });
    }

    /// <summary>
    /// Waits, briefly, for something that happens after a hand-off to another continuation.
    /// </summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <returns>A task that completes when the condition holds, or after a timeout.</returns>
    private static async Task EventuallyAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }
}

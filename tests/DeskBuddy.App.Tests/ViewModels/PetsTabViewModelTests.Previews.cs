using DeskBuddy.App.Resources;
using System.IO;
using Microsoft.Extensions.Logging;
using DeskBuddy.App.Rendering;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Application.Abstractions;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// The moving previews of the pets and the pictures they keep ready.
/// </content>
public partial class PetsTabViewModelTests
{
    /// <summary>
    /// After a refresh the pet in use is the one being previewed.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_Always_PreviewsThePetInUse()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { PetName = "cat" };
        await CreateAsync(PetSettings.DefaultPetName, "cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.SelectedCard!.FolderName.Should().Be("cat");
        _viewModel.Cards.Select(card => card.IsSelected).Should().Equal(false, true);
    }

    /// <summary>
    /// If the pet in use cannot be loaded, the first pet that can is previewed instead.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetInUseIsBroken_PreviewsFirstAvailablePet()
    {
        // Arrange
        _store.Stored = PetSettings.Default with { PetName = "broken" };
        await CreateAsync("broken", "cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.SelectedCard!.FolderName.Should().Be("cat");
    }

    /// <summary>
    /// Clicking a pet previews it without switching to it.
    /// </summary>
    [Fact]
    public async Task SelectCard_OtherPet_PreviewsItWithoutSwitching()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        var savesBefore = _store.SaveCount;
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");

        // Act
        _viewModel.SelectCard(cat);

        // Assert
        _viewModel.SelectedCard.Should().BeSameAs(cat);
        _viewModel.Cards.Select(card => card.IsSelected).Should().Equal(false, true);
        _viewModel.Cards.Select(card => card.IsCurrent).Should().Equal(true, false);
        _settings.Current.PetName.Should().Be(PetSettings.DefaultPetName);
        _store.SaveCount.Should().Be(savesBefore);
        _loader.Requested.Should().Equal(PetSettings.DefaultPetName, "cat");
    }

    /// <summary>
    /// A pet that could not be loaded cannot be previewed.
    /// </summary>
    [Fact]
    public async Task SelectCard_BrokenPet_KeepsThePreviousSelection()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "broken");
        await _viewModel.RefreshAsync();

        // Act
        _viewModel.SelectCard(_viewModel.Cards.Single(card => card.FolderName == "broken"));

        // Assert
        _viewModel.SelectedCard!.FolderName.Should().Be(PetSettings.DefaultPetName);
    }

    /// <summary>
    /// Only the picked pet's preview moves; the others stand still.
    /// </summary>
    [Fact]
    public async Task Tick_StateDurationElapsed_MovesOnlyThePickedPet()
    {
        // Arrange
        _loader.ExtraStates[PetSettings.DefaultPetName] = [PetState.Walk];
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();

        // Act
        _viewModel.Tick(PetCardViewModel.StateDuration);

        // Assert
        _viewModel.Cards.Select(card => card.CurrentState).Should().Equal(PetState.Walk, PetState.Idle);
    }

    /// <summary>
    /// Picking another pet stops the one that was moving and puts it back on its first picture.
    /// </summary>
    [Fact]
    public async Task SelectCard_AfterTick_PutsPreviousPetBackOnFirstState()
    {
        // Arrange
        _loader.ExtraStates[PetSettings.DefaultPetName] = [PetState.Walk];
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        _viewModel.Tick(PetCardViewModel.StateDuration);

        // Act
        _viewModel.SelectCard(_viewModel.Cards.Single(card => card.FolderName == "cat"));
        _viewModel.Tick(PetCardViewModel.StateDuration);

        // Assert
        _viewModel.Cards[0].CurrentState.Should().Be(PetState.Idle);
    }

    /// <summary>
    /// The pet being previewed stays picked when the list is refreshed.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_AfterPickingAPet_KeepsThePick()
    {
        // Arrange
        await CreateAsync(PetSettings.DefaultPetName, "cat");
        await _viewModel.RefreshAsync();
        _viewModel.SelectCard(_viewModel.Cards.Single(card => card.FolderName == "cat"));

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.SelectedCard!.FolderName.Should().Be("cat");
    }

    /// <summary>
    /// The pictures of the previews are asked to be cut out ahead of time, before the card is made, so the UI thread does
    /// not decode the atlas.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_Pet_PreloadsItsPreviewPictures()
    {
        // Arrange
        await CreateAsync("cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _preloaded.Should().Contain("idle.png");
    }

    /// <summary>
    /// On the first look at the pets, with the previews already running, what the previews keep is worked out at once:
    /// the cache is not left holding pictures of pets that are not picked.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PreviewsRunningOnTheFirstLook_RetainsThePickedPetsPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync("cat");
        _viewModel.RestartPreviews();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _retained.Should().NotBeEmpty();
        _retained.Last().Distinct().Should().BeEquivalentTo("idle.png", "Walk_0.png", "Walk_1.png");
    }

    /// <summary>
    /// When the previews run while the pets are being looked at (the panel is opened for the first time), the picked pet's
    /// pictures are got ready once the list is made, though the pet that is picked has not changed.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PreviewsRunning_PreparesThePickedPetsPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync("cat");
        _viewModel.RestartPreviews();

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        await EventuallyAsync(() => _preloaded.Contains("Walk_0.png"));
        _preloaded.Should().Contain("Walk_0.png");
    }

    /// <summary>
    /// Listing the pets cuts out only the pictures each card rests on, not those of every state of every pet: the panel may
    /// list many pets, and only the picked one moves.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PetWithMoreStates_PreloadsOnlyTheRestingPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync("cat");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _preloaded.Should().Equal("idle.png");
    }

    /// <summary>
    /// Once the previews run, the picked pet's pictures of every state are cut out ahead of time and kept, besides the
    /// pictures every card rests on.
    /// </summary>
    [Fact]
    public async Task RestartPreviews_PickedPet_PreloadsAndKeepsItsPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        _preloaded.Clear();

        // Act
        _viewModel.RestartPreviews();

        // Assert
        await EventuallyAsync(() => _preloaded.Count > 0);

        // A preload still running from the refresh above may add the same pictures again, so only which ones count.
        _preloaded.Distinct().Should().BeEquivalentTo("idle.png", "Walk_0.png", "Walk_1.png");
        _retained.Last().Distinct().Should().BeEquivalentTo("idle.png", "Walk_0.png", "Walk_1.png");
    }

    /// <summary>
    /// Picking another pet gives back the pictures of the pet that was picked before.
    /// </summary>
    [Fact]
    public async Task SelectCard_PreviewsRunning_KeepsOnlyThePickedPetsPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        _loader.ExtraStates["dog"] = [PetState.Sleep];
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        _viewModel.RestartPreviews();

        // Act
        _viewModel.SelectCard(_viewModel.Cards.Single(card => card.FolderName == "dog"));

        // Assert
        _retained.Last().Distinct().Should().BeEquivalentTo("idle.png", "Sleep_0.png", "Sleep_1.png");
    }

    /// <summary>
    /// When the previews stop, only the pictures the cards rest on are kept.
    /// </summary>
    [Fact]
    public async Task TrimPreviews_AfterPreviewsRan_KeepsOnlyTheRestingPictures()
    {
        // Arrange
        _loader.ExtraStates["cat"] = [PetState.Walk];
        await CreateAsync("cat");
        await _viewModel.RefreshAsync();
        _viewModel.RestartPreviews();

        // Act
        _viewModel.TrimPreviews();

        // Assert
        _retained.Last().Distinct().Should().BeEquivalentTo("idle.png");
    }

    /// <summary>
    /// While the previews are not running (the panel is hidden), picking a pet does not cut anything out or keep anything.
    /// </summary>
    [Fact]
    public async Task SelectCard_PreviewsNotRunning_DoesNotPreloadOrRetain()
    {
        // Arrange
        _loader.ExtraStates["dog"] = [PetState.Sleep];
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        _preloaded.Clear();
        _retained.Clear();

        // Act
        _viewModel.SelectCard(_viewModel.Cards.Single(card => card.FolderName == "dog"));

        // Assert
        _preloaded.Should().BeEmpty();
        _retained.Should().BeEmpty();
    }

    /// <summary>
    /// A preload that fails is only a lost head start: the preview still works and nothing is thrown.
    /// </summary>
    [Fact]
    public async Task RestartPreviews_PreloadFails_DoesNotThrow()
    {
        // Arrange
        await CreateAsync("cat");
        await _viewModel.RefreshAsync();
        _preloaded.Clear();
        _preloadFailure = new IOException("atlas unreadable");

        // Act
        var act = () => _viewModel.RestartPreviews();

        // Assert
        act.Should().NotThrow();
        await EventuallyAsync(() => _preloaded.Count > 0);
        _preloaded.Should().NotBeEmpty();
    }

    /// <summary>
    /// A pet whose pictures cannot be read ahead of time is shown as one that cannot be used, with the reason.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_PreloadFails_ShowsPetAsBroken()
    {
        // Arrange
        await CreateAsync("cat");
        _preloadFailure = new IOException("atlas unreadable");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single().IsAvailable.Should().BeFalse();
        _viewModel.Cards.Single().LoadError.Should().Contain(Strings.ErrorFileInUse);
    }
}

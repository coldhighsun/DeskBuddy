using DeskBuddy.App.Resources;
using System.IO;
using Microsoft.Extensions.Logging;
using DeskBuddy.App.Rendering;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Application.Abstractions;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Switching a pet on or off, which leaves it out of the tray menu and the automatic change.
/// </content>
public partial class PetsTabViewModelTests
{
    /// <summary>
    /// Pets that the user has switched off in the settings show as switched off, and the pet in use shows as offered
    /// whatever the settings say.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_HiddenPetsInSettings_ShowsThemSwitchedOffExceptThePetInUse()
    {
        // Arrange
        await CreateAsync("cat", "dog", "fox");
        await _settings.UpdateAsync(settings => settings with { PetName = "cat", HiddenPets = ["dog", "cat"] }, TestContext.Current.CancellationToken);

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        _viewModel.Cards.Single(card => card.FolderName == "dog").IsShown.Should().BeFalse();
        _viewModel.Cards.Single(card => card.FolderName == "fox").IsShown.Should().BeTrue();
        _viewModel.Cards.Single(card => card.FolderName == "cat").IsShown.Should().BeTrue("the pet in use is always offered");
    }

    /// <summary>
    /// Flipping the switch of a pet off puts it on the list of pets that are switched off, and flipping it on takes it off.
    /// </summary>
    [Fact]
    public async Task ToggleShownCommand_SwitchFlipped_UpdatesTheSettings()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        dog.IsShown = false;
        await _viewModel.ToggleShownCommand.ExecuteAsync(dog);
        var hiddenAfterSwitchingOff = _settings.Current.HiddenPets;
        dog.IsShown = true;
        await _viewModel.ToggleShownCommand.ExecuteAsync(dog);

        // Assert
        hiddenAfterSwitchingOff.Should().Equal("dog");
        _settings.Current.HiddenPets.Should().BeEmpty();
    }

    /// <summary>
    /// Switching a pet off twice (or on twice) does not put it on the list twice.
    /// </summary>
    [Fact]
    public async Task ToggleShownCommand_SwitchedOffTwice_IsOnTheListOnce()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");
        dog.IsShown = false;

        // Act
        await _viewModel.ToggleShownCommand.ExecuteAsync(dog);
        await _viewModel.ToggleShownCommand.ExecuteAsync(dog);

        // Assert
        _settings.Current.HiddenPets.Should().Equal("dog");
    }

    /// <summary>
    /// The switch of the pet in use does nothing: the pet in use is always offered, and the switch is disabled.
    /// </summary>
    [Fact]
    public async Task ToggleShownCommand_PetInUse_ChangesNothing()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        await _settings.UpdateAsync(settings => settings with { PetName = "cat" }, TestContext.Current.CancellationToken);
        await _viewModel.RefreshAsync();
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");

        // Act
        cat.IsShown = false;
        await _viewModel.ToggleShownCommand.ExecuteAsync(cat);

        // Assert
        cat.CanChangeShown.Should().BeFalse();
        _settings.Current.HiddenPets.Should().BeEmpty();
    }

    /// <summary>
    /// A pet that could not be loaded is shown as broken, cannot be offered, and has no switch to flip.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_BrokenPet_IsBrokenAndCannotBeOffered()
    {
        // Arrange
        await CreateAsync("cat", "broken");

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        var broken = _viewModel.Cards.Single(card => card.FolderName == "broken");
        broken.IsBroken.Should().BeTrue();
        broken.CanChangeShown.Should().BeFalse();
        _viewModel.Cards.Single(card => card.FolderName == "cat").IsBroken.Should().BeFalse();
    }

    /// <summary>
    /// A change of the pet in use (or of the list) in the settings shows on the switches at once.
    /// </summary>
    [Fact]
    public async Task SettingsChanged_PetSwitchedOffElsewhere_ShowsOnTheCard()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _settings.UpdateAsync(settings => settings with { HiddenPets = ["dog"] }, TestContext.Current.CancellationToken);

        // Assert
        dog.IsShown.Should().BeFalse();
    }

    /// <summary>
    /// When the choice cannot be saved, whatever the reason, the switch goes back to what the settings say.
    /// </summary>
    [Fact]
    public async Task ToggleShownCommand_SettingsRefuseTheChange_SwitchShowsTheSettingsAgain()
    {
        // Arrange
        _store.LoadException = new IOException("unreadable");
        await CreateAsync("cat", "dog");
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");
        dog.IsShown = false;

        // Act
        var act = () => _viewModel.ToggleShownCommand.ExecuteAsync(dog);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        dog.IsShown.Should().BeTrue();
    }
}

using DeskBuddy.App.Resources;
using System.IO;
using Microsoft.Extensions.Logging;
using DeskBuddy.App.Rendering;
using DeskBuddy.App.ViewModels;
using DeskBuddy.Application.Abstractions;

namespace DeskBuddy.App.Tests.ViewModels;

/// <content>
/// Deleting a pet of the user's own from the panel.
/// </content>
public partial class PetsTabViewModelTests
{
    /// <summary>
    /// A pet in the user's folder can be deleted; one that comes with the application, and the pet in use, cannot, and say why.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_Pets_SetWhichCanBeDeletedAndTheReasonForTheOthers()
    {
        // Arrange
        await CreateAsync("cat", "dog", "fox");
        _catalog.Removable.Add("cat");
        _catalog.Removable.Add("dog");
        await _settings.UpdateAsync(settings => settings with { PetName = "cat" }, TestContext.Current.CancellationToken);

        // Act
        await _viewModel.RefreshAsync();

        // Assert
        var cat = _viewModel.Cards.Single(card => card.FolderName == "cat");
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");
        var fox = _viewModel.Cards.Single(card => card.FolderName == "fox");
        dog.CanDeleteNow.Should().BeTrue();
        dog.DeleteToolTip.Should().Be(Strings.PetsDelete);
        cat.CanDeleteNow.Should().BeFalse();
        cat.DeleteToolTip.Should().Be(Strings.PetsDeleteInUse);
        fox.CanDeleteNow.Should().BeFalse();
        fox.DeleteToolTip.Should().Be(Strings.PetsDeleteShipped);
    }

    /// <summary>
    /// After the user agrees, the pet's folder is removed (to the Recycle Bin) and the pet leaves the list.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_UserAgrees_RemovesThePetAndRefreshesTheList()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _confirmations.Should().Equal(("dog", false));
        _catalog.Removals.Should().Equal(("dog", false));
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat");
        _viewModel.PetError.Should().BeEmpty();
    }

    /// <summary>
    /// Deleting the user's copy of a pet that also comes with the application shows the shipped pet again: its card is made
    /// anew instead of the card of the deleted copy being kept under the same name.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_CopyStoodInForAShippedPet_ShowsANewCardForTheShippedOne()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _catalog.NamesStayWhenRemoved = true;
        await _viewModel.RefreshAsync();
        var copy = _viewModel.Cards.Single(card => card.FolderName == "dog");
        _loader.Requested.Clear();

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(copy);

        // Assert
        var shipped = _viewModel.Cards.Single(card => card.FolderName == "dog");
        shipped.Should().NotBeSameAs(copy);
        shipped.CanDelete.Should().BeFalse();
        _loader.Requested.Should().ContainSingle(path => path.EndsWith("dog", StringComparison.Ordinal));
    }

    /// <summary>
    /// When the user says no, nothing is removed.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_UserDeclines_RemovesNothing()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _confirmAnswer = false;
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _confirmations.Should().Equal(("dog", false));
        _catalog.Removals.Should().BeEmpty();
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat", "dog");
    }

    /// <summary>
    /// When the Recycle Bin cannot be used the user is asked again, about deleting for good, and the pet goes if they agree.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_RecycleBinUnavailableAndUserAgrees_DeletesForGood()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _catalog.RecycleFails = true;
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _confirmations.Should().Equal(("dog", false), ("dog", true));
        _catalog.Removals.Should().Equal(("dog", false), ("dog", true));
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat");
    }

    /// <summary>
    /// When the Recycle Bin cannot be used and the user does not want a permanent deletion, the pet stays.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_RecycleBinUnavailableAndUserDeclinesTheSecondQuestion_KeepsThePet()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _catalog.RecycleFails = true;
        _confirmAnswers.Enqueue(true);
        _confirmAnswers.Enqueue(false);
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _catalog.Removals.Should().Equal(("dog", false));
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat", "dog");
    }

    /// <summary>
    /// The pet in use and a pet that comes with the application are not deleted, and the user is not even asked.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_PetInUseOrShippedPet_DoesNothing()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("cat");
        await _settings.UpdateAsync(settings => settings with { PetName = "cat" }, TestContext.Current.CancellationToken);
        await _viewModel.RefreshAsync();

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(_viewModel.Cards.Single(card => card.FolderName == "cat"));
        await _viewModel.DeleteCommand.ExecuteAsync(_viewModel.Cards.Single(card => card.FolderName == "dog"));

        // Assert
        _confirmations.Should().BeEmpty();
        _catalog.Removals.Should().BeEmpty();
    }

    /// <summary>
    /// A pet that could not be loaded can be deleted when it is in the user's folder.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_BrokenPetInUsersFolder_IsDeleted()
    {
        // Arrange
        await CreateAsync("cat", "broken");
        _catalog.Removable.Add("broken");
        await _viewModel.RefreshAsync();
        var broken = _viewModel.Cards.Single(card => card.FolderName == "broken");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(broken);

        // Assert
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat");
    }

    /// <summary>
    /// A folder that could not be removed is reported and the pet stays in the list.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_RemovalFails_ReportsItAndKeepsThePet()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _catalog.RemoveResult = PetRemoval.Failed;
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _viewModel.PetError.Should().Be(Strings.PetsDeleteFailed);
        _viewModel.Cards.Select(card => card.FolderName).Should().Equal("cat", "dog");
    }

    /// <summary>
    /// A pet that is no longer removable when the removal is tried (the folder is gone from the user's folder) says so.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_NotRemovableAnyMore_ReportsThatItCannotBeDeleted()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        _catalog.RemoveResult = PetRemoval.NotRemovable;
        await _viewModel.RefreshAsync();
        var dog = _viewModel.Cards.Single(card => card.FolderName == "dog");

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(dog);

        // Assert
        _viewModel.PetError.Should().Be(Strings.PetsDeleteShipped);
    }

    /// <summary>
    /// A pet that is deleted is taken off the list of pets that are switched off, so a pet put back under the same name
    /// starts as offered.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_PetWasSwitchedOff_IsTakenOffTheList()
    {
        // Arrange
        await CreateAsync("cat", "dog", "fox");
        _catalog.Removable.Add("dog");
        await _settings.UpdateAsync(settings => settings with { HiddenPets = ["dog", "fox"] }, TestContext.Current.CancellationToken);
        await _viewModel.RefreshAsync();

        // Act
        await _viewModel.DeleteCommand.ExecuteAsync(_viewModel.Cards.Single(card => card.FolderName == "dog"));

        // Assert
        _settings.Current.HiddenPets.Should().Equal("fox");
    }

    /// <summary>
    /// Without a way to ask the user nothing is deleted: a pet is not deleted without asking.
    /// </summary>
    [Fact]
    public async Task DeleteCommand_NoWayToAsk_RemovesNothing()
    {
        // Arrange
        await CreateAsync("cat", "dog");
        _catalog.Removable.Add("dog");
        var tab = new PetsTabViewModel(
            _settings,
            _catalog,
            _loader,
            new PetSwitcher(_settings, _loader, _catalog, _settings.Current.PetName, _ => { }, NullLogger<PetSwitcher>.Instance),
            _ => null);
        await tab.RefreshAsync();

        // Act
        await tab.DeleteCommand.ExecuteAsync(tab.Cards.Single(card => card.FolderName == "dog"));

        // Assert
        _catalog.Removals.Should().BeEmpty();
    }
}

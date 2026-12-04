using System.Windows;
using DeskBuddy.Domain.Movement;

namespace DeskBuddy.App.Tests.Presentation.Placement;

/// <summary>
/// Tests for <see cref="WorkAreaMath"/>.
/// </summary>
public sealed class WorkAreaMathTests
{
    /// <summary>
    /// A walk range over one 1920 x 1080 monitor with a 40 pixel taskbar, without a seam.
    /// </summary>
    private static readonly WalkRange SingleMonitor = new(
        0,
        1920,
        0,
        1040,
        new PixelRect(0, 0, 1920, 1080),
        [],
        1,
        [new PixelRect(0, 0, 1920, 1040)]);

    /// <summary>
    /// On one monitor the area is the work area divided by the scaling, with no correction for the width of the pet.
    /// </summary>
    [Fact]
    public void ToDipArea_SingleMonitor_DividesByScaling()
    {
        // Act
        var area = WorkAreaMath.ToDipArea(SingleMonitor, 1.5, 2, 100);

        // Assert
        area.Should().Be(new Rect(0, 0, 1920 / 1.5, 1040 / 2.0));
    }

    /// <summary>
    /// Across a seam the far end moves by the width the pet gains or loses in pixels at the scaling of the monitor there,
    /// so the pet still fits when it gets there.
    /// </summary>
    [Fact]
    public void ToDipArea_SeamWithLargerScalingAtFarEnd_ShrinksRightEnd()
    {
        // Arrange
        var range = SingleMonitor with { Right = 3840, Seams = [1920], RightScale = 2 };

        // Act
        var area = WorkAreaMath.ToDipArea(range, 1, 1, 100);

        // Assert: the pet is 100 pixels wide here but 200 at the far end, so the end is 100 pixels short.
        area.Right.Should().Be(3840 - 100);
    }

    /// <summary>
    /// The bounds keep the whole window inside the area: the right and bottom limits leave room for the pet.
    /// </summary>
    [Fact]
    public void BoundsFor_Area_LeavesRoomForThePet()
    {
        // Act
        var bounds = WorkAreaMath.BoundsFor(new Rect(10, 0, 1000, 800), top: 5, bottom: 780, petWidth: 64, petHeight: 80);

        // Assert
        bounds.Should().Be(new MovementBounds(10, 1010 - 64, 5, 700));
    }

    /// <summary>
    /// With a single monitor there is nothing to leave.
    /// </summary>
    [Fact]
    public void HasLeftMonitor_NoSeams_ReturnsFalse()
    {
        // Act
        var result = WorkAreaMath.HasLeftMonitor(0, new PixelRect(0, 0, 1920, 1080), new PixelRect(5000, 0, 5100, 80));

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// A monitor with no size (not worked out yet) never counts as left.
    /// </summary>
    [Fact]
    public void HasLeftMonitor_EmptyMonitor_ReturnsFalse()
    {
        // Act
        var result = WorkAreaMath.HasLeftMonitor(1, default, new PixelRect(5000, 0, 5100, 80));

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// The pet has left once its centre is on the other side of the monitor's edge; the right edge belongs to the next
    /// monitor.
    /// </summary>
    [Theory]
    [InlineData(100, false)]
    [InlineData(1850, false)]
    [InlineData(1870, true)]
    [InlineData(-60, true)]
    public void HasLeftMonitor_CenterOutsideMonitor_ReturnsTrue(int windowLeft, bool expected)
    {
        // Arrange: the window is 100 pixels wide, so its centre is 50 pixels from its left edge.
        var window = new PixelRect(windowLeft, 0, windowLeft + 100, 80);

        // Act
        var result = WorkAreaMath.HasLeftMonitor(1, new PixelRect(0, 0, 1920, 1080), window);

        // Assert
        result.Should().Be(expected);
    }
}

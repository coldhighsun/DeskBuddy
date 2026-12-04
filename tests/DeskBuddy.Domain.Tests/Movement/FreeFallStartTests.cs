namespace DeskBuddy.Domain.Tests.Movement;

/// <summary>
/// Tests for <see cref="FreeFall.ShouldStart"/>.
/// </summary>
public class FreeFallStartTests
{
    /// <summary>
    /// A plain drop from high up starts a fall.
    /// </summary>
    [Fact]
    public void ShouldStart_PlainDropHighAbove_ReturnsTrue()
    {
        // Act
        var result = FreeFall.ShouldStart(dropY: 100, landingY: 600, minHeight: 160, throwVelocityY: 0);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// A plain drop close to the ground just settles.
    /// </summary>
    [Fact]
    public void ShouldStart_PlainDropNearGround_ReturnsFalse()
    {
        // Act
        var result = FreeFall.ShouldStart(dropY: 560, landingY: 600, minHeight: 160, throwVelocityY: 0);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// A pet thrown upwards flies even from the ground.
    /// </summary>
    [Fact]
    public void ShouldStart_ThrownUpFromGround_ReturnsTrue()
    {
        // Act
        var result = FreeFall.ShouldStart(dropY: 600, landingY: 600, minHeight: 160, throwVelocityY: -300);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// A throw downwards from the ground does not start a fall: there is nowhere to fall to.
    /// </summary>
    [Fact]
    public void ShouldStart_ThrownDownFromGround_ReturnsFalse()
    {
        // Act
        var result = FreeFall.ShouldStart(dropY: 600, landingY: 600, minHeight: 160, throwVelocityY: 300);

        // Assert
        result.Should().BeFalse();
    }
}

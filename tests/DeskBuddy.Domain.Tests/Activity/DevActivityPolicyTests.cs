namespace DeskBuddy.Domain.Tests.Activity;

/// <summary>
/// Tests for <see cref="DevActivityPolicy"/>.
/// </summary>
public class DevActivityPolicyTests
{
    /// <summary>
    /// How long the conditions may lapse before the pet gets up, in the test options.
    /// </summary>
    private static readonly TimeSpan ExitGrace = TimeSpan.FromSeconds(20);

    /// <summary>
    /// The fake clock shared by the policy under test.
    /// </summary>
    private readonly FakeTimeProvider _clock = new();

    /// <summary>
    /// The policy under test.
    /// </summary>
    private readonly DevActivityPolicy _policy;

    /// <summary>
    /// Initializes a new instance of the <see cref="DevActivityPolicyTests"/> class.
    /// </summary>
    public DevActivityPolicyTests()
    {
        var options = new PetBehaviorOptions { DevExitGrace = ExitGrace };
        _policy = new DevActivityPolicy(options, _clock) { Processes = ["Code", "rider64"] };
    }

    /// <summary>
    /// A development tool in front counts as developing.
    /// </summary>
    [Fact]
    public void Update_ToolInFront_IsDeveloping()
    {
        // Act
        var result = _policy.Update("Code");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Process names are matched ignoring case.
    /// </summary>
    [Fact]
    public void Update_ProcessNameInOtherCase_IsDeveloping()
    {
        // Act
        var result = _policy.Update("RIDER64");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// An application that is not a development tool does not count.
    /// </summary>
    [Fact]
    public void Update_OtherApplication_IsNotDeveloping()
    {
        // Act
        var result = _policy.Update("chrome");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// An unknown foreground process does not count.
    /// </summary>
    [Fact]
    public void Update_NoForegroundProcess_IsNotDeveloping()
    {
        // Act
        var result = _policy.Update(null);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// A short look at another application does not end the session.
    /// </summary>
    [Fact]
    public void Update_BriefSwitchAway_StaysDevelopingDuringGrace()
    {
        // Arrange
        _policy.Update("Code");
        _policy.Update("chrome");

        // Act
        _clock.Advance(ExitGrace - TimeSpan.FromSeconds(1));
        var result = _policy.Update("chrome");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Once the grace period is over the session ends.
    /// </summary>
    [Fact]
    public void Update_SwitchedAwayLongerThanGrace_StopsDeveloping()
    {
        // Arrange
        _policy.Update("Code");
        _policy.Update("chrome");

        // Act
        _clock.Advance(ExitGrace);
        var result = _policy.Update("chrome");

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Coming back to the tool within the grace period restarts the grace period for the next time.
    /// </summary>
    [Fact]
    public void Update_ReturnToToolDuringGrace_RestartsGrace()
    {
        // Arrange
        _policy.Update("Code");
        _policy.Update("chrome");
        _clock.Advance(ExitGrace - TimeSpan.FromSeconds(1));
        _policy.Update("Code");
        _policy.Update("chrome");

        // Act
        _clock.Advance(ExitGrace - TimeSpan.FromSeconds(1));
        var result = _policy.Update("chrome");

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// The time since the user last developed is unknown before they ever did, and counts up afterwards.
    /// </summary>
    [Fact]
    public void SinceDeveloping_IsNullUntilDevelopedThenCountsUp()
    {
        // Arrange
        var before = _policy.SinceDeveloping;
        _policy.Update("Code");
        _clock.Advance(ExitGrace);
        _policy.Update("chrome");
        _clock.Advance(TimeSpan.FromMinutes(2));
        _policy.Update("chrome");

        // Assert
        before.Should().BeNull();
        _policy.SinceDeveloping.Should().Be(TimeSpan.FromMinutes(2));
    }

    /// <summary>
    /// Changing the tool list takes effect on the next update.
    /// </summary>
    [Fact]
    public void Update_ProcessesChanged_UsesNewList()
    {
        // Arrange
        _policy.Processes = ["notepad++"];

        // Act
        var code = _policy.Update("Code");
        var notepad = _policy.Update("notepad++");

        // Assert
        code.Should().BeFalse();
        notepad.Should().BeTrue();
    }
}

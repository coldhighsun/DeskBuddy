namespace DeskBuddy.Domain.Activity;

/// <summary>
/// Decides whether it is late at night: between 23:00 and 05:00 by the local clock, and how often the pet may say so.
/// </summary>
/// <param name="timeProvider">The time source; the local time zone decides what counts as night.</param>
public sealed class LateNightPolicy(TimeProvider timeProvider)
{
    /// <summary>
    /// The hour at which the night begins.
    /// </summary>
    private const int NightStartHour = 23;

    /// <summary>
    /// The hour at which the night ends.
    /// </summary>
    private const int NightEndHour = 5;

    /// <summary>
    /// The shortest time between two remarks about the hour, so going back and forth between a development tool and
    /// something else does not make the pet repeat itself.
    /// </summary>
    public static readonly TimeSpan RemarkCooldown = TimeSpan.FromMinutes(30);

    /// <summary>
    /// When the pet last remarked on the hour, or <see langword="null"/> if it has not.
    /// </summary>
    private DateTimeOffset? _lastRemarkAt;

    /// <summary>
    /// Tells whether it is night.
    /// </summary>
    /// <returns><see langword="true"/> between 23:00 and 05:00 by the local clock.</returns>
    public bool IsLateNight()
    {
        var hour = timeProvider.GetLocalNow().Hour;
        return hour >= NightStartHour || hour < NightEndHour;
    }

    /// <summary>
    /// Asks whether the pet may remark on the hour now, and counts it as said if so.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if it is night and the last remark was at least <see cref="RemarkCooldown"/> ago.
    /// </returns>
    public bool TryRemark()
    {
        var now = timeProvider.GetUtcNow();
        if (!IsLateNight() || (_lastRemarkAt is { } last && now - last < RemarkCooldown))
        {
            return false;
        }

        _lastRemarkAt = now;
        return true;
    }
}

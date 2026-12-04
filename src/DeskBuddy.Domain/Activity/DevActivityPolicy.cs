namespace DeskBuddy.Domain.Activity;

/// <summary>
/// Decides whether the user is developing: a development tool is in front, whether or not the user is typing. Once
/// that holds it keeps holding for a grace period after the tool leaves the front, so a quick look at a browser does
/// not flip the answer back and forth.
/// </summary>
/// <param name="options">The timings: how long the grace period lasts.</param>
/// <param name="timeProvider">The time source.</param>
public sealed class DevActivityPolicy(PetBehaviorOptions options, TimeProvider timeProvider)
{
    /// <summary>
    /// Whether the user is considered to be developing right now.
    /// </summary>
    private bool _isDeveloping;

    /// <summary>
    /// The moment the conditions first lapsed while developing, or <see langword="null"/> while they hold.
    /// </summary>
    private DateTimeOffset? _unmetSince;

    /// <summary>
    /// The last moment the user counted as developing, or <see langword="null"/> if never.
    /// </summary>
    private DateTimeOffset? _lastDevelopingAt;

    /// <summary>
    /// Gets or sets the names of the processes (without <c>.exe</c>) that count as development tools.
    /// </summary>
    public IReadOnlyList<string> Processes { get; set; } = [];

    /// <summary>
    /// Gets how long ago the user last counted as developing: zero while they are, <see langword="null"/> if they
    /// never have since the application started.
    /// </summary>
    public TimeSpan? SinceDeveloping => _lastDevelopingAt is { } last ? timeProvider.GetUtcNow() - last : null;

    /// <summary>
    /// Re-evaluates whether the user is developing.
    /// </summary>
    /// <param name="foregroundProcess">
    /// The name of the process owning the foreground window without <c>.exe</c>, or <see langword="null"/> if unknown.
    /// </param>
    /// <returns>
    /// <see langword="true"/> while a development tool has been in front, and for the grace period after
    /// that stops being so.
    /// </returns>
    public bool Update(string? foregroundProcess)
    {
        var conditionsMet = foregroundProcess is not null
            && Processes.Contains(foregroundProcess, StringComparer.OrdinalIgnoreCase);

        var now = timeProvider.GetUtcNow();
        if (conditionsMet)
        {
            _isDeveloping = true;
            _unmetSince = null;
        }
        else if (_isDeveloping)
        {
            _unmetSince ??= now;
            if (now - _unmetSince >= options.DevExitGrace)
            {
                _isDeveloping = false;
                _unmetSince = null;
            }
        }

        if (_isDeveloping)
        {
            _lastDevelopingAt = now;
        }

        return _isDeveloping;
    }
}

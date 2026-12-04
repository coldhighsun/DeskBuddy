using System.Windows;
using DeskBuddy.Domain.Movement;

namespace DeskBuddy.App.Presentation;

/// <summary>
/// The arithmetic behind the pet window's cached work area, free of any window so it can be tested.
/// </summary>
public static class WorkAreaMath
{
    /// <summary>
    /// Turns the walkable range, in device pixels, into the range the pet moves in, in device-independent pixels of the
    /// scaling the window has now.
    /// </summary>
    /// <param name="range">The walkable range, in device pixels.</param>
    /// <param name="scaleX">Device pixels per device-independent pixel, horizontally, of the pet window now.</param>
    /// <param name="scaleY">Device pixels per device-independent pixel, vertically, of the pet window now.</param>
    /// <param name="petWidth">The width of the pet window, in device-independent pixels.</param>
    /// <returns>
    /// The range. With several monitors the pet is as wide in pixels at the far end as the scaling of the monitor there
    /// makes it, not as it is on the monitor it is on now; the end is moved so that the pet still fits when it gets there.
    /// </returns>
    public static Rect ToDipArea(WalkRange range, double scaleX, double scaleY, double petWidth)
    {
        var right = range.Seams.Count > 0
            ? range.Right + (petWidth * (scaleX - range.RightScale))
            : range.Right;
        return new Rect(
            range.Left / scaleX,
            range.Top / scaleY,
            (right - range.Left) / scaleX,
            (range.Bottom - range.Top) / scaleY);
    }

    /// <summary>
    /// Works out the range the top-left corner of the pet window may take.
    /// </summary>
    /// <param name="workArea">The cached work area, in device-independent pixels.</param>
    /// <param name="top">The top edge the pet keeps to, in device-independent pixels.</param>
    /// <param name="bottom">The taskbar line the pet keeps to, in device-independent pixels.</param>
    /// <param name="petWidth">The width of the pet window.</param>
    /// <param name="petHeight">The height of the pet window.</param>
    /// <returns>The bounds: the window's edges stay inside the area.</returns>
    public static MovementBounds BoundsFor(Rect workArea, double top, double bottom, double petWidth, double petHeight)
    {
        return new MovementBounds(workArea.Left, workArea.Right - petWidth, top, bottom - petHeight);
    }

    /// <summary>
    /// Tells whether the pet has moved on to another monitor than the one the cached work area was worked out for, which
    /// changes its taskbar line and scaling.
    /// </summary>
    /// <param name="seamCount">How many seams the walkable row has; none means the pet is limited to one monitor.</param>
    /// <param name="monitor">The whole area of the monitor the work area was worked out for.</param>
    /// <param name="window">The pet window, in device pixels.</param>
    /// <returns><see langword="true"/> if the centre of the pet is no longer on that monitor.</returns>
    public static bool HasLeftMonitor(int seamCount, PixelRect monitor, PixelRect window)
    {
        if (seamCount == 0 || monitor.Width <= 0)
        {
            return false;
        }

        var center = window.Left + (window.Width / 2);
        return center < monitor.Left || center >= monitor.Right;
    }
}

namespace AIDispatchLoadPlanner.Services;

/// <summary>
/// Decides between the desktop and mobile layouts from the window width. ViewModels and state are
/// shared, so a resize swaps presentation without losing anything.
/// </summary>
public sealed class LayoutService
{
    /// <summary>Widths at or above this are the desktop layout (dp).</summary>
    public const double DesktopBreakpoint = 900;

    public double Width { get; private set; }
    public bool IsDesktopLayout { get; private set; }

    /// <summary>Raised only when the layout flips, not on every resize.</summary>
    public event EventHandler? LayoutChanged;

    /// <summary>Raised whenever the width changes (used to size equal-width panels).</summary>
    public event EventHandler? WidthChanged;

    public void UpdateWidth(double width)
    {
        if (double.IsNaN(width) || double.IsInfinity(width) || width <= 0) return;
        var widthChanged = Math.Abs(width - Width) > 0.5;
        Width = width;
        if (widthChanged) WidthChanged?.Invoke(this, EventArgs.Empty);
        var desktop = width >= DesktopBreakpoint;
        if (desktop == IsDesktopLayout) return;
        IsDesktopLayout = desktop;
        LayoutChanged?.Invoke(this, EventArgs.Empty);
    }
}

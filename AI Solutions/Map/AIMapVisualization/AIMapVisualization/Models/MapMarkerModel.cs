using Syncfusion.Maui.Maps;

namespace AIMapVisualization.Models;

/// <summary>
/// A Syncfusion map marker that carries the data its template needs.
/// <see cref="IsSelected"/> is bindable so selection changes redraw the marker without rebuilding the collection.
/// </summary>
public sealed class MapMarkerModel : MapMarker
{
	public static readonly BindableProperty IsSelectedProperty =
		BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(MapMarkerModel), false);

	public string LocationId { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	/// <summary>Category symbol drawn inside the marker.</summary>
	public string Glyph { get; init; } = string.Empty;

	/// <summary>Classification symbol drawn on the marker badge. Empty for neutral markers.</summary>
	public string Code { get; init; } = string.Empty;

	public bool HasCode => Code.Length > 0;

	public string FillColor { get; init; } = "#64748B";

	public string TextColor { get; init; } = "#334155";

	public bool IsSelected
	{
		get => (bool)GetValue(IsSelectedProperty);
		set => SetValue(IsSelectedProperty, value);
	}
}

using GeoServiceAvailability.Models;

namespace GeoServiceAvailability.Services;

/// <summary>The one palette used for shapes, legend swatches and badges, identical for every category.</summary>
public static class AvailabilityPalette
{
	public static readonly Color Neutral = Color.FromArgb("#D5DAE1");
	public static readonly Color High = Color.FromArgb("#7BC896");
	public static readonly Color Moderate = Color.FromArgb("#F2CF5B");
	public static readonly Color Low = Color.FromArgb("#E57A73");

	public static Color GetFill(AvailabilityLevel level) => level switch
	{
		AvailabilityLevel.High => High,
		AvailabilityLevel.Moderate => Moderate,
		AvailabilityLevel.Low => Low,
		_ => Neutral
	};

	public static Color GetBadgeBackground(AvailabilityLevel level) => level switch
	{
		AvailabilityLevel.High => Color.FromArgb("#DCF3E3"),
		AvailabilityLevel.Moderate => Color.FromArgb("#FCF1C4"),
		AvailabilityLevel.Low => Color.FromArgb("#FADAD7"),
		_ => Color.FromArgb("#E2E8F0")
	};

	public static Color GetBadgeText(AvailabilityLevel level) => level switch
	{
		AvailabilityLevel.High => Color.FromArgb("#166534"),
		AvailabilityLevel.Moderate => Color.FromArgb("#854D0E"),
		AvailabilityLevel.Low => Color.FromArgb("#B91C1C"),
		_ => Color.FromArgb("#475569")
	};
}

/// <summary>Turns regions and classifications into shape-layer data items and the dynamic legend.</summary>
public sealed class MapVisualizationService
{
	public IReadOnlyList<MapRegionItem> BuildNeutralItems(IReadOnlyList<RegionModel> regions) =>
		regions.Select(r => new MapRegionItem { RegionId = r.RegionId, Name = r.Name, Fill = AvailabilityPalette.Neutral }).ToList();

	public IReadOnlyList<MapRegionItem> BuildItems(IReadOnlyList<RegionAvailabilityModel> regions) =>
		regions.Select(r => new MapRegionItem
		{
			RegionId = r.RegionId,
			Name = r.RegionName,
			Fill = AvailabilityPalette.GetFill(r.Level)
		}).ToList();

	public (string Title, IReadOnlyList<LegendItemModel> Items) BuildLegend(ServiceCategory category) =>
		($"{ServiceCatalog.GetDisplayName(category)} Availability",
		[
			new("High", AvailabilityPalette.High),
			new("Moderate", AvailabilityPalette.Moderate),
			new("Low", AvailabilityPalette.Low)
		]);
}

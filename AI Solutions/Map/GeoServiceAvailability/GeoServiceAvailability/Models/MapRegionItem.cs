namespace GeoServiceAvailability.Models;

/// <summary>Data item bound to the SfMaps shape layer. <see cref="RegionId"/> matches the GeoJSON "regionId" property.</summary>
public sealed class MapRegionItem
{
	public string RegionId { get; init; } = string.Empty;
	public string Name { get; init; } = string.Empty;

	/// <summary>Shape fill read by the shape layer through ShapeColorValuePath.</summary>
	public Color Fill { get; init; } = Colors.LightGray;
}

public sealed record LegendItemModel(string Label, Color Color);

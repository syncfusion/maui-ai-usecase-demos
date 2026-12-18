namespace GeoServiceAvailability.Models;

/// <summary>A demonstration service zone loaded from regions.json.</summary>
public sealed class RegionModel
{
	public string RegionId { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public int Population { get; set; }
	public double ReferenceLatitude { get; set; }
	public double ReferenceLongitude { get; set; }
}

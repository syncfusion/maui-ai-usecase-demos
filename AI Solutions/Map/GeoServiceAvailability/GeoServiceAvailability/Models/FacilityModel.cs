namespace GeoServiceAvailability.Models;

/// <summary>A fictional facility loaded from facilities.json.</summary>
public sealed class FacilityModel
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public ServiceCategory Category { get; set; }
	public string Subtype { get; set; } = string.Empty;
	public string RegionId { get; set; } = string.Empty;
	public double Latitude { get; set; }
	public double Longitude { get; set; }
}

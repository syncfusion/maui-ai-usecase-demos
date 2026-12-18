namespace GeoServiceAvailability.Models;

public enum ServiceCategory
{
	Healthcare,
	Sports,
	Education,
	PublicTransport
}

public enum AnalysisIntent
{
	GeneralAvailability,
	LowAvailability
}

/// <summary>Ordered so that a higher value always means better availability. None means "not analyzed / no data".</summary>
public enum AvailabilityLevel
{
	None = 0,
	Low = 1,
	Moderate = 2,
	High = 3
}

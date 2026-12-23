using CommunityToolkit.Mvvm.ComponentModel;

namespace GeoServiceAvailability.Models;

/// <summary>Metrics calculated in C# for one region, plus the AI classification once it has been validated.</summary>
public sealed partial class RegionAvailabilityModel : ObservableObject
{
	/// <summary>True for the single region that matches the view model's selected region ID.</summary>
	[ObservableProperty]
	private bool _isSelected;

	public string RegionId { get; init; } = string.Empty;
	public string RegionName { get; init; } = string.Empty;
	public int Population { get; init; }
	public int FacilityCount { get; init; }
	public double FacilitiesPer10000 { get; init; }

	/// <summary>Straight-line distance from the region's reference point to the nearest matching facility, or null when no matching facility exists.</summary>
	public double? NearestDistanceKm { get; init; }

	/// <summary>Relative score from 0 to 1 calculated in C# across the eight regions.</summary>
	public double BaselineScore { get; init; }
	public AvailabilityLevel BaselineLevel { get; init; }

	/// <summary>Final classification validated against the baseline. None until the AI result has been applied.</summary>
	public AvailabilityLevel Level { get; set; }
	public string Insight { get; set; } = string.Empty;

	public string FacilityCountText => FacilityCount.ToString();
	public string PopulationText => Population.ToString("N0");
	public string NearestDistanceText => NearestDistanceKm is { } km ? $"{km:0.0} km" : "n/a";
	public string DensityText => FacilitiesPer10000.ToString("0.00");
	public string LevelText => Level switch
	{
		AvailabilityLevel.High => "HIGH AVAILABILITY",
		AvailabilityLevel.Moderate => "MODERATE AVAILABILITY",
		AvailabilityLevel.Low => "LOW AVAILABILITY",
		_ => "NO DATA"
	};
}

/// <summary>The outcome of the C# analysis for one search.</summary>
public sealed class AvailabilityAnalysisResult
{
	public required IReadOnlyList<RegionAvailabilityModel> Regions { get; init; }

	/// <summary>False when no matching facility exists anywhere in the dataset.</summary>
	public bool HasData { get; init; }
	public int MatchingFacilityCount { get; init; }
}

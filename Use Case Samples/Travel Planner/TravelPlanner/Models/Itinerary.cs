using System.ComponentModel;
using System.Runtime.CompilerServices;
using TravelPlanner.Services;

namespace TravelPlanner.Models;

public class ItineraryPlan
{
    public string Destination { get; set; } = "";
    public string Overview { get; set; } = "";
    public string Focus { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public List<ItineraryDay> Days { get; set; } = new();
    public List<Experience> Experiences { get; set; } = new();
    public ItinerarySummary Summary { get; set; } = new();
    public bool IsSample { get; set; }

    public string OverviewText => string.IsNullOrWhiteSpace(Overview)
        ? "Distances, times and prices are estimates."
        : $"{Overview} Distances, times and prices are estimates.";
    public string DateRangeText => $"{StartDate:MMM d} – {EndDate:MMM d, yyyy}";
    public string NightsText => $"{Summary.TotalDays} days · {Summary.TotalNights} nights";
    public string SubtitleText => $"{DateRangeText} • {Summary.TotalDays} Days / {Summary.TotalNights} Nights";
    public string CuratedStopsText => $"{Summary.TotalAttractions} Points";
}

public class ItineraryDay : INotifyPropertyChanged
{
    private bool _isSelected;

    public int Number { get; set; }
    public DateTime Date { get; set; }
    public string Theme { get; set; } = "";
    public string Area { get; set; } = "";
    public List<string> PlacesInOrder { get; set; } = new();
    public ItineraryBlock Morning { get; set; } = new();
    public ItineraryBlock Afternoon { get; set; } = new();
    public ItineraryBlock Evening { get; set; } = new();

    // Set by the view model so the day tab can show the active state.
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public string DayLabel => $"DAY {Number:00}";
    public string TabDateText => Date.ToString("MMM d");
    public string BannerTitle => $"Day {Number}: {Date:dddd, MMM d, yyyy}";
    public string HighlightsText => $"{PlacesInOrder.Count} Highlights";
    public IReadOnlyList<ItineraryBlock> Blocks => new[] { Morning, Afternoon, Evening };
}

public class ItineraryBlock
{
    public string Title { get; set; } = "";
    public string StartTime { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Tip { get; set; }
    public string? SunsetPoint { get; set; }
    public List<Attraction> Attractions { get; set; } = new();
    public List<TransitLeg> Transit { get; set; } = new();
    public List<Restaurant> Meals { get; set; } = new();

    public string TimeRange => string.IsNullOrWhiteSpace(StartTime) ? Duration : $"{StartTime} – {Duration}";
    public string PeriodLabel => Title.ToUpperInvariant();
    public string PhotoSource => Attractions.FirstOrDefault()?.ImageSourceOrPlaceholder ?? PlaceImages.For(null, Title);
    public string PhotoCaption => Attractions.FirstOrDefault()?.Name ?? "";
}

public record RoutePoint(double Latitude, double Longitude);

public class Attraction
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Duration { get; set; } = "";
    public int DurationMinutes { get; set; }
    public string BestTime { get; set; } = "";
    public string? EntryFee { get; set; }
    public string Highlights { get; set; } = "";
    public string? ImageUrl { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Road points from this stop to the next stop in visiting order, as suggested by the AI.
    public List<RoutePoint> RouteToNext { get; set; } = new();

    public string EntryFeeText => string.IsNullOrWhiteSpace(EntryFee) ? "Free or not available" : EntryFee;
    public string ImageSourceOrPlaceholder => string.IsNullOrWhiteSpace(ImageUrl) ? PlaceImages.For(Category, Name) : ImageUrl;
}

public class Restaurant
{
    public string Name { get; set; } = "";
    public string Cuisine { get; set; } = "";
    public string CostRange { get; set; } = "";
    public string PopularDishes { get; set; } = "";
    public string DistanceFromPreviousStop { get; set; } = "";
    public double? Rating { get; set; }
    public string? ImageUrl { get; set; }

    // Empty when the AI gave no rating, so the star line is hidden.
    public string RatingText => Rating is > 0 ? $"★ {Rating:0.0}" : "";
}

public class TransitLeg
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public double? DistanceKm { get; set; }
    public int? TravelMinutes { get; set; }
    public string Mode { get; set; } = "";
    public string? TrafficNote { get; set; }

    public string ChipText =>
        $"{(TravelMinutes.HasValue ? $"{TravelMinutes} min" : "Not estimated")} {Mode} · " +
        $"{(DistanceKm.HasValue ? $"{DistanceKm:0.0} km" : "Not estimated")}" +
        (string.IsNullOrWhiteSpace(TrafficNote) ? "" : $"\n{TrafficNote}");
}

public class Experience
{
    public string Name { get; set; } = "";
    public string Duration { get; set; } = "";
    public string BestTime { get; set; } = "";
    public string WhyRecommended { get; set; } = "";
    public string? PriceRange { get; set; }
}

public class ItinerarySummary
{
    public int TotalDays { get; set; }
    public int TotalNights { get; set; }
    public int TotalAttractions { get; set; }
    public int TotalSightseeingMinutes { get; set; }
    public string BudgetInsights { get; set; } = "";
    public List<string> TravelTips { get; set; } = new();

    public string SightseeingText => $"{TotalSightseeingMinutes / 60} h {TotalSightseeingMinutes % 60:00} min";
}

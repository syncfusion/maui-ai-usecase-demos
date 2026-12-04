using TravelPlanner.Models;

namespace TravelPlanner.Services;

/// <summary>
/// Builds a sample itinerary for every travel date. Used when Azure OpenAI is unavailable or returns an invalid result.
/// </summary>
public static class SampleItineraryFactory
{
    static readonly string[] Themes =
    {
        "City Exploration", "Historical Attractions", "Adventure & Outdoors", "Food & Markets", "Relaxed Day"
    };

    public static ItineraryPlan Create(TripInput input)
    {
        var destination = string.IsNullOrWhiteSpace(input.Destination) ? "your destination" : input.Destination;
        var start = input.StartDate!.Value.Date;
        var end = input.EndDate!.Value.Date;
        var dayCount = (end - start).Days + 1;

        var plan = new ItineraryPlan
        {
            Destination = destination,
            Overview = $"Sample itinerary for {destination}. Times, distances and prices are placeholders, not live data.",
            StartDate = start,
            EndDate = end,
            IsSample = true,
        };

        for (var i = 0; i < dayCount; i++)
        {
            var n = i + 1;
            var theme = Themes[i % Themes.Length];
            plan.Days.Add(new ItineraryDay
            {
                Number = n,
                Date = start.AddDays(i),
                Theme = theme,
                Area = $"{destination} central",
                PlacesInOrder = { $"Sample morning stop, day {n}", $"Sample afternoon stop, day {n}", $"Sample evening stop, day {n}" },
                Morning = Block("Morning Activities", "09:00", "2 h 30 min", $"Start the day with {theme.ToLowerInvariant()} near the centre.",
                    $"Sample morning attraction, day {n}", "Landmark", 150, "Early morning", "Free or not available"),
                Afternoon = Block("Afternoon Activities", "13:00", "3 h", "Visit a nearby attraction after lunch.",
                    $"Sample afternoon attraction, day {n}", "Culture", 180, "Afternoon", "$10-15"),
                Evening = Block("Evening Activities", "18:00", "2 h", "Enjoy the evening at a local viewpoint.",
                    $"Sample evening attraction, day {n}", "Viewpoint", 120, "Evening", null, sunsetPoint: "Sample sunset viewpoint"),
            });
            plan.Days[^1].Morning.Meals.Add(SampleRestaurant("Sample breakfast café", "Café", "$5-10", "Pastries, coffee"));
            plan.Days[^1].Afternoon.Meals.Add(SampleRestaurant("Sample lunch bistro", "Local", "$10-20", "Daily special, salad"));
            plan.Days[^1].Evening.Meals.Add(SampleRestaurant("Sample dinner restaurant", "Regional", "$20-35", "Signature main course, dessert"));
        }

        plan.Experiences.Add(new Experience
        {
            Name = $"Sample walking food tour in {destination}",
            Duration = "3 h",
            BestTime = "Late morning",
            WhyRecommended = "Covers local dishes and neighbourhoods in one walk.",
            PriceRange = "$30-45",
        });
        plan.Experiences.Add(new Experience
        {
            Name = $"Sample cultural show in {destination}",
            Duration = "1 h 30 min",
            BestTime = "Evening",
            WhyRecommended = "A short, local performance that suits every pace.",
            PriceRange = "$20-30",
        });

        var attractions = plan.Days.Sum(d => d.Morning.Attractions.Count + d.Afternoon.Attractions.Count + d.Evening.Attractions.Count);
        var minutes = plan.Days.Sum(d => d.Morning.Attractions.Sum(a => a.DurationMinutes)
            + d.Afternoon.Attractions.Sum(a => a.DurationMinutes)
            + d.Evening.Attractions.Sum(a => a.DurationMinutes));

        plan.Summary = new ItinerarySummary
        {
            TotalDays = dayCount,
            TotalNights = Math.Max(dayCount - 1, 0),
            TotalAttractions = attractions,
            TotalSightseeingMinutes = minutes,
            BudgetInsights = $"Sample budget for a {input.Budget.ToLowerInvariant()} trip. Check current prices before you go.",
            TravelTips = new List<string>
            {
                "Buy a multi-day transit pass if you plan to use public transport daily.",
                "Book popular attractions for the time slot you want.",
            },
        };

        return plan;
    }

    static ItineraryBlock Block(string title, string startTime, string duration, string description,
        string attractionName, string category, int minutes, string bestTime, string? entryFee, string? sunsetPoint = null)
    {
        return new ItineraryBlock
        {
            Title = title,
            StartTime = startTime,
            Duration = duration,
            Description = description,
            Tip = "Sample tip: arrive a little early to avoid queues.",
            SunsetPoint = sunsetPoint,
            Attractions =
            {
                new Attraction
                {
                    Name = attractionName,
                    Description = "A sample attraction used when live recommendations are not available.",
                    Category = category,
                    Duration = duration,
                    DurationMinutes = minutes,
                    BestTime = bestTime,
                    EntryFee = entryFee,
                    Highlights = "Sample highlight",
                }
            },
            Transit =
            {
                new TransitLeg { From = "Hotel", To = attractionName, DistanceKm = 2.0, TravelMinutes = 15, Mode = "Metro" }
            },
        };
    }

    static Restaurant SampleRestaurant(string name, string cuisine, string cost, string dishes) => new()
    {
        Name = name,
        Cuisine = cuisine,
        CostRange = cost,
        PopularDishes = dishes,
        DistanceFromPreviousStop = "Sample distance",
    };
}

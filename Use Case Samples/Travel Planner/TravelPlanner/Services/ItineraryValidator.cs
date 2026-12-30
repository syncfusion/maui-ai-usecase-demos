using TravelPlanner.Models;

namespace TravelPlanner.Services;

/// <summary>
/// Checks that an AI itinerary covers every travel date and has activities in every part of every day.
/// </summary>
public static class ItineraryValidator
{
    public static bool IsValid(ItineraryPlan plan)
    {
        var expectedDays = (plan.EndDate.Date - plan.StartDate.Date).Days + 1;
        if (plan.Days.Count != expectedDays)
            return false;

        foreach (var day in plan.Days)
        {
            if (day.Morning.Attractions.Count == 0 || day.Afternoon.Attractions.Count == 0 || day.Evening.Attractions.Count == 0)
                return false;

            var stops = day.Morning.Attractions.Count + day.Afternoon.Attractions.Count + day.Evening.Attractions.Count;
            if (stops < 2)
                return false;
        }

        return true;
    }
}

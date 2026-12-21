using System;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.AI.OpenAI;
using TravelPlanner.Models;

namespace TravelPlanner.Services
{
    public class OpenAIServices
    {
        private static readonly string _endpoint = (Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? string.Empty).TrimEnd('/');
        private static readonly string _apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY") ?? string.Empty;
        private static readonly string _deploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_CHAT_DEPLOYMENT") ?? "gpt-4o-mini";

        // True when Azure OpenAI credentials look usable (non-empty, non-placeholder).
        public static bool HasAzureCredentials =>
            !string.IsNullOrWhiteSpace(_endpoint) &&
            !string.IsNullOrWhiteSpace(_apiKey) &&
            !_apiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
            !_apiKey.StartsWith("GIVE_", StringComparison.OrdinalIgnoreCase);

        public OpenAIServices()
        {
            // All configuration is read from environment variables (AZURE_OPENAI_*).
            // Do not hardcode secrets in source. See README.md for setup instructions.
        }

        /// <summary>
        /// Asks Azure OpenAI for a complete day-by-day itinerary covering every travel date.
        /// Throws when the service cannot be reached or returns no content; the caller decides on fallback.
        /// </summary>
        public async Task<ItineraryPlan> GetItineraryAsync(TripInput input, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(input);

            if (!HasAzureCredentials)
                throw new InvalidOperationException("Azure OpenAI credentials are not configured.");

            var dayCount = (input.EndDate!.Value.Date - input.StartDate!.Value.Date).Days + 1;
            var systemPrompt = BuildItinerarySystemPrompt(input.ActivityLevel);
            var userPrompt = BuildItineraryUserPrompt(input, dayCount);

            var content = await CompleteChatAsync(systemPrompt, userPrompt, maxTokens: 12000, jsonOutput: true, ct);
            if (string.IsNullOrWhiteSpace(content))
                throw new InvalidOperationException("Azure OpenAI returned an empty response.");

            return ParseItinerary(content, input);
        }

        // One chat completion through the Azure OpenAI SDK. The request body is sent as JSON with
        // max_completion_tokens: the SDK's typed MaxOutputTokenCount option is sent as max_tokens,
        // which this model rejects.
        private static async Task<string> CompleteChatAsync(string systemPrompt, string userPrompt, int maxTokens, bool jsonOutput, CancellationToken ct)
        {
            var client = new AzureOpenAIClient(new Uri(_endpoint), new AzureKeyCredential(_apiKey));
            var chatClient = client.GetChatClient(_deploymentName);

            var payload = new Dictionary<string, object>
            {
                ["messages"] = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                ["max_completion_tokens"] = maxTokens,
            };
            if (jsonOutput)
                payload["response_format"] = new { type = "json_object" };

            var body = BinaryContent.Create(BinaryData.FromObjectAsJson(payload));
            ClientResult result = await chatClient.CompleteChatAsync(body, new RequestOptions { CancellationToken = ct });

            using var doc = JsonDocument.Parse(result.GetRawResponse().Content.ToMemory());
            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? string.Empty;
        }

        static string BuildItinerarySystemPrompt(string activityLevel)
        {
            var pace = activityLevel switch
            {
                "Relaxed" => "Relaxed: 3 attractions per day, one in each of morning, afternoon and evening, with long breaks.",
                "Packed" => "Packed: 5 to 6 stops per day, using the full day.",
                _ => "Moderate: 3 to 4 stops per day, with time to rest."
            };

            return
                "You are a travel-planning assistant. Return only a JSON object, with no text around it, following this shape: " +
                "{ \"overview\": string, " +
                "\"days\": [ { \"number\": int, \"date\": \"yyyy-MM-dd\", \"theme\": string, \"area\": string, \"placesInOrder\": [string], " +
                "\"morning\": Block, \"afternoon\": Block, \"evening\": Block, " +
                "\"breakfast\": [Restaurant], \"lunch\": [Restaurant], \"dinner\": [Restaurant] } ], " +
                "\"experiences\": [ { \"name\": string, \"duration\": string, \"bestTime\": string, \"whyRecommended\": string, \"priceRange\": string|null } ], " +
                "\"summary\": { \"budgetInsights\": string, \"travelTips\": [string] } } " +
                "Block = { \"title\": string, \"startTime\": \"HH:mm\", \"duration\": string, \"description\": string, \"tip\": string|null, \"sunsetPoint\": string|null, " +
                "\"attractions\": [ { \"name\": string, \"description\": string, \"category\": string, \"duration\": string, \"durationMinutes\": int, \"bestTime\": string, \"entryFee\": string|null, \"highlights\": string, \"latitude\": number|null, \"longitude\": number|null, \"routeToNext\": [ { \"latitude\": number, \"longitude\": number } ] } ], " +
                "\"transit\": [ { \"from\": string, \"to\": string, \"distanceKm\": number|null, \"travelMinutes\": int|null, \"mode\": string, \"trafficNote\": string|null } ] } " +
                "Restaurant = { \"name\": string, \"cuisine\": string, \"costRange\": string, \"popularDishes\": string, \"distanceFromPreviousStop\": string, \"rating\": number|null }. " +
                "Rules: " +
                "1. Return one entry in days for every date requested, in order, with no empty day. " +
                "2. Every day must have attractions in the morning, afternoon and evening blocks, and at least two stops in total. " +
                "3. Minimise travel time between attractions, group nearby attractions together, avoid overcrowding a day and balance sightseeing with rest. " +
                "4. Prioritise the traveller's interests and budget. Spread attractions across the trip's days without repeating a place. " +
                "5. Include a local experience or night activity in the evening block. " +
                "6. Give a transit entry for every pair of consecutive stops, including the pair across two blocks, with distance, time, mode and any traffic consideration. " +
                "7. Give 3 to 5 experiences for the whole trip, covering local cultural shows, food tours, adventure activities, cruises, shopping districts and hidden gems where they fit the destination. " +
                "8. Use null for any value you do not know; never invent a rating. " +
                "9. For each attraction, give routeToNext: 3 to 8 latitude and longitude points that follow the real streets from that attraction to the next stop in visiting order (the next attraction in the same day, or the first attraction of the next block). Use an empty array for the last stop of each day. " +
                "Pace: " + pace;
        }

        static string BuildItineraryUserPrompt(TripInput input, int dayCount)
        {
            var travellers = input.TripType switch
            {
                "Solo" => "Solo (one person)",
                "Couple" => "Couple (two people)",
                "Friends" => "Friends (a group of three or more people)",
                _ => input.TripType
            };

            return
                $"Destination: {input.Destination}\n" +
                $"Dates: {input.StartDate:yyyy-MM-dd} to {input.EndDate:yyyy-MM-dd} ({dayCount} days)\n" +
                $"Traveller type: {travellers}\n" +
                $"Interests: {string.Join(", ", input.Interests)}\n" +
                $"Budget category: {input.Budget}\n" +
                $"Preferred activity level: {input.ActivityLevel}\n" +
                "Give realistic distances, travel times and entry fees, and say in the overview that distances, times and prices are estimates. " +
                "Give costs as short ranges, such as \"$15-25\".";
        }

        // Parses the AI JSON into the itinerary model. Missing optional fields stay null or empty.
        static ItineraryPlan ParseItinerary(string content, TripInput input)
        {
            if (content.StartsWith("```"))
            {
                int start = content.IndexOf('{');
                int end = content.LastIndexOf('}');
                if (start >= 0 && end > start)
                    content = content.Substring(start, end - start + 1);
            }

            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            var plan = new ItineraryPlan
            {
                Destination = input.Destination,
                StartDate = input.StartDate!.Value.Date,
                EndDate = input.EndDate!.Value.Date,
                Overview = TryGetString(root, "overview"),
            };

            var index = 0;
            foreach (var d in GetArray(root, "days"))
            {
                index++;
                var places = GetArray(d, "placesInOrder").Select(p => p.GetString() ?? "").Where(p => p.Length > 0).ToList();
                var day = new ItineraryDay
                {
                    Number = index,
                    Date = plan.StartDate.AddDays(index - 1),
                    Theme = TryGetString(d, "theme"),
                    Area = TryGetString(d, "area"),
                    PlacesInOrder = places,
                    Morning = ParseBlock(d, "morning"),
                    Afternoon = ParseBlock(d, "afternoon"),
                    Evening = ParseBlock(d, "evening"),
                };
                day.Morning.Meals = GetArray(d, "breakfast").Select(ParseRestaurant).ToList();
                day.Afternoon.Meals = GetArray(d, "lunch").Select(ParseRestaurant).ToList();
                day.Evening.Meals = GetArray(d, "dinner").Select(ParseRestaurant).ToList();
                PlaceTransitLegs(day);
                plan.Days.Add(day);
            }

            foreach (var e in GetArray(root, "experiences"))
            {
                plan.Experiences.Add(new Experience
                {
                    Name = TryGetString(e, "name"),
                    Duration = TryGetString(e, "duration"),
                    BestTime = TryGetString(e, "bestTime"),
                    WhyRecommended = TryGetString(e, "whyRecommended"),
                    PriceRange = NullIfEmpty(TryGetString(e, "priceRange")),
                });
            }

            if (root.TryGetProperty("summary", out var summary))
            {
                plan.Summary.BudgetInsights = TryGetString(summary, "budgetInsights");
                plan.Summary.TravelTips = GetArray(summary, "travelTips").Select(t => t.GetString() ?? "").Where(t => t.Length > 0).ToList();
            }

            return plan;
        }

        // A leg goes after the block that holds its starting stop; a leg whose stop is not found stays in the block it came from.
        static void PlaceTransitLegs(ItineraryDay day)
        {
            var blocks = new[] { day.Morning, day.Afternoon, day.Evening };
            var legs = blocks.Select(b => (Block: b, Legs: b.Transit.ToList())).ToList();
            foreach (var block in blocks)
                block.Transit = new List<TransitLeg>();

            foreach (var (origin, originLegs) in legs)
            {
                foreach (var leg in originLegs)
                {
                    var owner = blocks.FirstOrDefault(b => b.Attractions.Any(a => string.Equals(a.Name, leg.From, StringComparison.OrdinalIgnoreCase))) ?? origin;
                    owner.Transit.Add(leg);
                }
            }
        }

        static ItineraryBlock ParseBlock(JsonElement day, string name)
        {
            if (!day.TryGetProperty(name, out var b) || b.ValueKind != JsonValueKind.Object)
                return new ItineraryBlock();

            return new ItineraryBlock
            {
                Title = TryGetString(b, "title"),
                StartTime = TryGetString(b, "startTime"),
                Duration = TryGetString(b, "duration"),
                Description = TryGetString(b, "description"),
                Tip = NullIfEmpty(TryGetString(b, "tip")),
                SunsetPoint = NullIfEmpty(TryGetString(b, "sunsetPoint")),
                Attractions = GetArray(b, "attractions").Select(ParseAttraction).ToList(),
                Transit = GetArray(b, "transit").Select(ParseTransit).ToList(),
            };
        }

        static Attraction ParseAttraction(JsonElement a)
        {
            var minutes = TryGetDouble(a, "durationMinutes");
            return new Attraction
            {
                Name = TryGetString(a, "name"),
                Description = TryGetString(a, "description"),
                Category = TryGetString(a, "category"),
                Duration = TryGetString(a, "duration"),
                DurationMinutes = minutes > 0 ? (int)minutes : 0,
                BestTime = TryGetString(a, "bestTime"),
                EntryFee = NullIfEmpty(TryGetString(a, "entryFee")),
                Highlights = TryGetString(a, "highlights"),
                Latitude = TryGetOptionalDouble(a, "latitude"),
                Longitude = TryGetOptionalDouble(a, "longitude"),
                RouteToNext = ParseRoutePoints(a),
            };
        }

        static List<RoutePoint> ParseRoutePoints(JsonElement attraction) => GetArray(attraction, "routeToNext")
            .Select(p => (Lat: TryGetOptionalDouble(p, "latitude"), Lon: TryGetOptionalDouble(p, "longitude")))
            .Where(p => p.Lat.HasValue && p.Lon.HasValue)
            .Select(p => new RoutePoint(p.Lat!.Value, p.Lon!.Value))
            .ToList();

        static Restaurant ParseRestaurant(JsonElement r) => new()
        {
            Name = TryGetString(r, "name"),
            Cuisine = TryGetString(r, "cuisine"),
            CostRange = TryGetString(r, "costRange"),
            PopularDishes = TryGetString(r, "popularDishes"),
            DistanceFromPreviousStop = TryGetString(r, "distanceFromPreviousStop"),
            Rating = TryGetOptionalDouble(r, "rating"),
        };

        static TransitLeg ParseTransit(JsonElement t)
        {
            var minutes = TryGetOptionalDouble(t, "travelMinutes");
            return new TransitLeg
            {
                From = TryGetString(t, "from"),
                To = TryGetString(t, "to"),
                DistanceKm = TryGetOptionalDouble(t, "distanceKm"),
                TravelMinutes = minutes.HasValue ? (int)minutes.Value : null,
                Mode = TryGetString(t, "mode"),
                TrafficNote = NullIfEmpty(TryGetString(t, "trafficNote")),
            };
        }

        public async Task<string> GetRawResponseAsync(string systemPrompt, string userPrompt, CancellationToken ct = default)
        {
            if (!HasAzureCredentials)
                return "Azure OpenAI credentials are not configured.";

            try
            {
                if (string.IsNullOrWhiteSpace(systemPrompt)) systemPrompt = "You are a helpful assistant.";
                if (string.IsNullOrWhiteSpace(userPrompt)) return string.Empty;

                return await CompleteChatAsync(systemPrompt, userPrompt, maxTokens: 1400, jsonOutput: false, ct);
            }
            catch (Exception ex)
            {
                return $"Azure OpenAI request failed: {ex.Message}";
            }
        }

        static IEnumerable<JsonElement> GetArray(JsonElement obj, string name)
        {
            if (obj.TryGetProperty(name, out var arr) && arr.ValueKind == JsonValueKind.Array)
                return arr.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object || e.ValueKind == JsonValueKind.String).ToList();
            return Enumerable.Empty<JsonElement>();
        }

        static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

        static string TryGetString(JsonElement obj, string name)
        {
            if (obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var v))
            {
                if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? string.Empty;
                if (v.ValueKind == JsonValueKind.Number) return v.ToString();
            }
            return string.Empty;
        }

        static double TryGetDouble(JsonElement obj, string name) => TryGetOptionalDouble(obj, name) ?? 0;

        static double? TryGetOptionalDouble(JsonElement obj, string name)
        {
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(name, out var v)) return null;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
            if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ds)) return ds;
            return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TravelPlanner.Models;

namespace TravelPlanner.Services
{
    public class OpenAIServices
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        private static readonly string _endpoint = (Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? string.Empty).TrimEnd('/');
        private static readonly string _apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY") ?? string.Empty;
        private static readonly string _deploymentName = Environment.GetEnvironmentVariable("AZURE_OPENAI_CHAT_DEPLOYMENT") ?? "gpt-4o-mini";
        private static readonly string _apiVersion = Environment.GetEnvironmentVariable("AZURE_OPENAI_API_VERSION") ?? "2024-08-01-preview";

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

            var url = $"{_endpoint}/openai/deployments/{_deploymentName}/chat/completions?api-version={_apiVersion}";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.TryAddWithoutValidation("api-key", _apiKey);

            var payload = new
            {
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                response_format = new { type = "json_object" },
                max_tokens = 6000,
                top_p = 1.0
            };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await _httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var errBody = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException($"Azure OpenAI request failed with {(int)resp.StatusCode} {resp.ReasonPhrase}: {errBody}");
            }

            using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(content))
                throw new InvalidOperationException("Azure OpenAI returned an empty response.");

            return ParseItinerary(content, input);
        }

        static string BuildItinerarySystemPrompt(string activityLevel)
        {
            var pace = activityLevel switch
            {
                "Relaxed" => "Relaxed: at most 2 attractions per day, with long breaks and a slow pace.",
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
                "\"attractions\": [ { \"name\": string, \"description\": string, \"category\": string, \"duration\": string, \"durationMinutes\": int, \"bestTime\": string, \"entryFee\": string|null, \"highlights\": string, \"latitude\": number|null, \"longitude\": number|null } ], " +
                "\"transit\": [ { \"from\": string, \"to\": string, \"distanceKm\": number|null, \"travelMinutes\": int|null, \"mode\": string, \"trafficNote\": string|null } ] } " +
                "Restaurant = { \"name\": string, \"cuisine\": string, \"costRange\": string, \"popularDishes\": string, \"distanceFromPreviousStop\": string, \"rating\": number|null }. " +
                "Rules: " +
                "1. Return one entry in days for every date requested, in order, with no empty day. " +
                "2. Every day must have attractions in the morning, afternoon and evening blocks, and at least two stops in total. " +
                "3. Minimise travel time between attractions, group nearby attractions together, avoid overcrowding a day and balance sightseeing with rest. " +
                "4. Prioritise the traveller's interests and budget. Handle multi-day trips by spreading attractions across days. " +
                "5. Give a transit entry between consecutive stops with distance, time, mode and any traffic consideration. " +
                "6. Use null for any value you do not know; never invent a rating. " +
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
                "Give realistic distances, travel times and entry fees, and say in the overview that they are estimates. " +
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
                plan.Days.Add(new ItineraryDay
                {
                    Number = index,
                    Date = plan.StartDate.AddDays(index - 1),
                    Theme = TryGetString(d, "theme"),
                    Area = TryGetString(d, "area"),
                    PlacesInOrder = places,
                    Morning = ParseBlock(d, "morning"),
                    Afternoon = ParseBlock(d, "afternoon"),
                    Evening = ParseBlock(d, "evening"),
                    Breakfast = GetArray(d, "breakfast").Select(ParseRestaurant).ToList(),
                    Lunch = GetArray(d, "lunch").Select(ParseRestaurant).ToList(),
                    Dinner = GetArray(d, "dinner").Select(ParseRestaurant).ToList(),
                });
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
            };
        }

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

                var url = $"{_endpoint}/openai/deployments/{_deploymentName}/chat/completions?api-version={_apiVersion}";
                using var req = new HttpRequestMessage(HttpMethod.Post, url);
                req.Headers.TryAddWithoutValidation("api-key", _apiKey);

                var payload = new
                {
                    messages = new object[]
                    {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt ?? string.Empty }
                    },
                    max_tokens = 1400,
                    top_p = 1.0
                };
                req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                using var resp = await _httpClient.SendAsync(req, ct);
                if (!resp.IsSuccessStatusCode)
                {
                    var errBody = await resp.Content.ReadAsStringAsync(ct);
                    throw new HttpRequestException($"Azure OpenAI request failed with {(int)resp.StatusCode} {resp.ReasonPhrase}: {errBody}");
                }
                using var stream = await resp.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                var content = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();
                return content ?? string.Empty;
            }
            catch (System.Net.Sockets.SocketException)
            {
                return "Azure OpenAI could not be reached. Check the endpoint and network connection.";
            }
            catch (HttpRequestException ex)
            {
                return ex.Message;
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

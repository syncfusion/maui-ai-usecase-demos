namespace TravelPlanner.Services;

/// <summary>
/// Picks a bundled picture for an attraction without a photo URL. The first rule whose keyword
/// appears in the category or name wins. When no keyword matches, one of the pictures is picked
/// at random, so the placeholder is never shown. The pick is stable for the same text, so a
/// card keeps its picture when the screen is redrawn.
/// </summary>
public static class PlaceImages
{
    static readonly (string Image, string[] Keywords)[] Rules =
    {
        ("beach.jpg", new[] { "beach", "coast", "island", "shore", "bay" }),
        ("viewpoint_sunset.jpg", new[] { "sunset", "sunrise", "viewpoint", "lookout", "overlook" }),
        ("mountain.jpg", new[] { "mountain", "hike", "hiking", "trek", "peak", "trail" }),
        ("adventure.jpg", new[] { "adventure", "kayak", "zipline", "climb", "diving", "outdoor" }),
        ("park.jpg", new[] { "park", "garden", "nature", "forest", "lake", "wildlife", "zoo" }),
        ("spiritual.jpg", new[] { "temple", "church", "mosque", "shrine", "spiritual", "monastery", "cathedral" }),
        ("museum_art.jpg", new[] { "museum", "art", "gallery" }),
        ("culture_history.jpg", new[] { "culture", "history", "historic", "heritage", "ruins", "monument", "palace" }),
        ("city_landmark.jpg", new[] { "city", "landmark", "skyline", "square", "tower", "bridge" }),
        ("food_markets.jpg", new[] { "food", "market", "tour" }),
        ("restaurant_cafe.jpg", new[] { "restaurant", "cafe", "café", "dinner", "lunch", "breakfast", "bistro" }),
        ("shopping.jpg", new[] { "shopping", "shop", "mall", "souvenir", "boutique" }),
        ("nightlife_entertainment.jpg", new[] { "nightlife", "night", "entertainment", "show", "concert", "club", "music" }),
        ("luxury.jpg", new[] { "luxury", "resort", "spa", "yacht", "hotel" }),
    };

    static readonly string[] AllImages = Rules.Select(r => r.Image).ToArray();

    public static string For(string? category, string? name)
    {
        var text = $"{category} {name}";
        foreach (var (image, keywords) in Rules)
        {
            if (keywords.Any(k => text.Contains(k, StringComparison.OrdinalIgnoreCase)))
                return image;
        }

        // Sum of the characters, not string.GetHashCode, which changes between runs.
        var seed = text.Sum(c => (int)c);
        return AllImages[seed % AllImages.Length];
    }
}

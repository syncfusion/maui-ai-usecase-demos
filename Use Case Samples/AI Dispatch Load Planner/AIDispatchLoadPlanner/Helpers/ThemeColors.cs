namespace AIDispatchLoadPlanner.Helpers;

/// <summary>Resolves colour tokens from Resources/Styles/Colors.xaml ({Token}Light / {Token}Dark).</summary>
internal static class ThemeColors
{
    public static Color Light(string key) => Lookup(key + "Light");
    public static Color Dark(string key) => Lookup(key + "Dark");

    private static Color Lookup(string resourceKey) =>
        Application.Current?.Resources.TryGetValue(resourceKey, out var value) == true && value is Color color
            ? color
            : Colors.Gray;

    /// <summary>Binds a view's colour property to a token so it follows light/dark changes.</summary>
    public static void Apply(BindableObject target, BindableProperty property, string key) =>
        target.SetAppThemeColor(property, Light(key), Dark(key));
}

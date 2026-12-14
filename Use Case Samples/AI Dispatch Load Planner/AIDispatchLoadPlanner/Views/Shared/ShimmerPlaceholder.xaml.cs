namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>List-shaped loading placeholder. Show it only while data is genuinely loading.</summary>
public partial class ShimmerPlaceholder : ContentView
{
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(ShimmerPlaceholder), true,
            propertyChanged: (b, _, n) =>
            {
                var self = (ShimmerPlaceholder)b;
                self.Shimmer.IsActive = (bool)n;
                self.IsVisible = (bool)n;
            });

    public ShimmerPlaceholder()
    {
        InitializeComponent();
        SemanticProperties.SetDescription(this, "Loading");
    }

    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
}

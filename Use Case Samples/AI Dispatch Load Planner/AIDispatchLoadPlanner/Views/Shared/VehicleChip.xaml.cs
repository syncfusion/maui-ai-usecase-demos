using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>Vehicle name with its fixed colour. The colour is decoration; the name is always shown.</summary>
public partial class VehicleChip : ContentView
{
    public static readonly BindableProperty VehicleNameProperty =
        BindableProperty.Create(nameof(VehicleName), typeof(string), typeof(VehicleChip), "",
            propertyChanged: (b, _, _) => ((VehicleChip)b).Render());

    public static readonly BindableProperty ColorTokenProperty =
        BindableProperty.Create(nameof(ColorToken), typeof(string), typeof(VehicleChip), "",
            propertyChanged: (b, _, _) => ((VehicleChip)b).Render());

    public VehicleChip()
    {
        InitializeComponent();
        Render();
    }

    public string VehicleName
    {
        get => (string)GetValue(VehicleNameProperty);
        set => SetValue(VehicleNameProperty, value);
    }

    /// <summary>Colour token from the seed data (Blue, Teal, Orange, Purple).</summary>
    public string ColorToken
    {
        get => (string)GetValue(ColorTokenProperty);
        set => SetValue(ColorTokenProperty, value);
    }

    private void Render()
    {
        NameLabel.Text = VehicleName;
        ThemeColors.Apply(Dot, VisualElement.BackgroundColorProperty, StatePresentation.VehicleColorKey(ColorToken));
        SemanticProperties.SetDescription(Chip, VehicleName);
    }
}

using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;
using Syncfusion.Maui.Gauges;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>Weight or volume bar. Values come from C#; this control only draws them.</summary>
public partial class CapacityGauge : ContentView
{
    public static readonly BindableProperty CaptionProperty = Prop<string>(nameof(Caption), "");
    public static readonly BindableProperty DetailProperty = Prop<string>(nameof(Detail), "");
    public static readonly BindableProperty ValueProperty = Prop<double>(nameof(Value), 0d);
    public static readonly BindableProperty StateProperty = Prop<CapacityState>(nameof(State), CapacityState.Normal);

    public CapacityGauge()
    {
        InitializeComponent();
        Render();
    }

    private static BindableProperty Prop<T>(string name, T defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(CapacityGauge), defaultValue,
            propertyChanged: (b, _, _) => ((CapacityGauge)b).Render());

    public string Caption { get => (string)GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public CapacityState State { get => (CapacityState)GetValue(StateProperty); set => SetValue(StateProperty, value); }

    private void Render()
    {
        var visual = StatePresentation.ForCapacity(State);
        CaptionLabel.Text = Caption;
        DetailLabel.Text = Detail;
        StateIcon.Text = visual.Icon;
        StateLabel.Text = visual.Text;
        Bar.Value = Math.Clamp(Value, 0, 100);
        ThemeColors.Apply(StateIcon, Label.TextColorProperty, visual.ColorKey);
        ThemeColors.Apply(StateLabel, Label.TextColorProperty, visual.ColorKey);
        Bar.SetAppTheme(BarPointer.FillProperty,
            (Brush)new SolidColorBrush(ThemeColors.Light(visual.ColorKey)),
            (Brush)new SolidColorBrush(ThemeColors.Dark(visual.ColorKey)));
        SemanticProperties.SetDescription(this, $"{Caption}: {Detail}. {visual.AccessibleName}");
    }
}

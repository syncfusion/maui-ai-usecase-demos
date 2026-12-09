using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>A pill showing text, icon and colour for one state. Mapping comes from <see cref="StatePresentation"/>.</summary>
public partial class StateChip : ContentView
{
    public static readonly BindableProperty PresentationProperty =
        BindableProperty.Create(nameof(Presentation), typeof(StateVisual), typeof(StateChip), null,
            propertyChanged: (b, _, _) => ((StateChip)b).Render());

    public StateChip() => InitializeComponent();

    public StateVisual? Presentation
    {
        get => (StateVisual?)GetValue(PresentationProperty);
        set => SetValue(PresentationProperty, value);
    }

    private void Render()
    {
        if (Presentation is not { } visual)
        {
            IsVisible = false;
            return;
        }

        IsVisible = true;
        IconLabel.Text = visual.Icon;
        TextLabel.Text = visual.Text;
        ThemeColors.Apply(IconLabel, Label.TextColorProperty, visual.ColorKey);
        ThemeColors.Apply(TextLabel, Label.TextColorProperty, visual.ColorKey);
        ThemeColors.Apply(Chip, VisualElement.BackgroundColorProperty, visual.BackgroundKey);
        SemanticProperties.SetDescription(Chip, visual.AccessibleName);
    }
}

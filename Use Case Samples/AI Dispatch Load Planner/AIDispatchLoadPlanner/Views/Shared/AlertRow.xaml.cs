using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>One operational alert: severity label, icon, colour and the C#-generated message.</summary>
public partial class AlertRow : ContentView
{
    public static readonly BindableProperty SeverityProperty =
        BindableProperty.Create(nameof(Severity), typeof(AlertSeverity), typeof(AlertRow), AlertSeverity.Info,
            propertyChanged: (b, _, _) => ((AlertRow)b).Render());

    public static readonly BindableProperty MessageProperty =
        BindableProperty.Create(nameof(Message), typeof(string), typeof(AlertRow), "",
            propertyChanged: (b, _, _) => ((AlertRow)b).Render());

    public AlertRow()
    {
        InitializeComponent();
        Render();
    }

    public AlertSeverity Severity
    {
        get => (AlertSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    private void Render()
    {
        var visual = StatePresentation.ForSeverity(Severity);
        IconLabel.Text = visual.Icon;
        SeverityLabel.Text = visual.Text;
        MessageLabel.Text = Message;
        ThemeColors.Apply(IconLabel, Label.TextColorProperty, visual.ColorKey);
        ThemeColors.Apply(SeverityLabel, Label.TextColorProperty, visual.ColorKey);
        ThemeColors.Apply(Row, VisualElement.BackgroundColorProperty, visual.BackgroundKey);
        SemanticProperties.SetDescription(Row, $"{visual.AccessibleName}: {Message}");
    }
}

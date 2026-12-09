using System.Windows.Input;
using AIDispatchLoadPlanner.Helpers;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>
/// Empty data, no filter results, missing credentials, service failure and similar states: icon, title,
/// explanation and an optional action such as Retry.
/// </summary>
public partial class StateMessageView : ContentView
{
    public static readonly BindableProperty IconProperty = Prop<string>(nameof(Icon), "");
    public static readonly BindableProperty TitleProperty = Prop<string>(nameof(Title), "");
    public static readonly BindableProperty MessageProperty = Prop<string>(nameof(Message), "");
    public static readonly BindableProperty ActionTextProperty = Prop<string>(nameof(ActionText), "");
    public static readonly BindableProperty ActionCommandProperty = Prop<ICommand?>(nameof(ActionCommand), null);
    public static readonly BindableProperty ColorKeyProperty = Prop<string>(nameof(ColorKey), "StateBlue");

    public StateMessageView()
    {
        InitializeComponent();
        Render();
    }

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(StateMessageView), defaultValue,
            propertyChanged: (b, _, _) => ((StateMessageView)b).Render());

    public string Icon { get => (string)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public string ActionText { get => (string)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }
    public ICommand? ActionCommand { get => (ICommand?)GetValue(ActionCommandProperty); set => SetValue(ActionCommandProperty, value); }
    public string ColorKey { get => (string)GetValue(ColorKeyProperty); set => SetValue(ColorKeyProperty, value); }

    private void Render()
    {
        IconLabel.Text = Icon;
        TitleLabel.Text = Title;
        MessageLabel.Text = Message;
        ThemeColors.Apply(IconLabel, Label.TextColorProperty, ColorKey);
        ActionButton.Text = ActionText;
        ActionButton.Command = ActionCommand;
        ActionButton.IsVisible = !string.IsNullOrEmpty(ActionText) && ActionCommand is not null;
        SemanticProperties.SetDescription(this, $"{Title}. {Message}");
    }
}

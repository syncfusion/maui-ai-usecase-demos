using System.Windows.Input;
using Microsoft.Maui.Controls.Xaml;

namespace AIDispatchLoadPlanner.Views.Shared;

[ContentProperty(nameof(Body))]
public partial class CollapsibleSection : ContentView
{
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(
            nameof(Title),
            typeof(string),
            typeof(CollapsibleSection),
            string.Empty,
            propertyChanged: OnPropertyChanged);

    public static readonly BindableProperty IsExpandedProperty =
        BindableProperty.Create(
            nameof(IsExpanded),
            typeof(bool),
            typeof(CollapsibleSection),
            false,
            propertyChanged: OnPropertyChanged);

    public static readonly BindableProperty ShowHeaderProperty =
        BindableProperty.Create(
            nameof(ShowHeader),
            typeof(bool),
            typeof(CollapsibleSection),
            true,
            propertyChanged: OnPropertyChanged);

    public static readonly BindableProperty BodyProperty =
        BindableProperty.Create(
            nameof(Body),
            typeof(View),
            typeof(CollapsibleSection),
            null,
            propertyChanged: OnBodyChanged);

    public CollapsibleSection()
    {
        InitializeComponent();
        UpdateUI();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    public View? Body
    {
        get => (View?)GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    private static void OnPropertyChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        ((CollapsibleSection)bindable).UpdateUI();
    }

    private static void OnBodyChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var control = (CollapsibleSection)bindable;

        if (control.BodyHost != null)
        {
            control.BodyHost.Content = newValue as View;
        }
    }

    private void OnToggle(object? sender, EventArgs e)
    {
        IsExpanded = !IsExpanded;
    }

    private void UpdateUI()
    {
        if (HeaderButton == null || BodyHost == null)
            return;

        HeaderButton.Text =
            $"{(IsExpanded ? "\u25BE" : "\u25B8")} {Title}";

        HeaderButton.IsVisible = ShowHeader;

        BodyHost.IsVisible =
            !ShowHeader || IsExpanded;
    }
}
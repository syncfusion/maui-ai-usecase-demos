namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>Blocks the page while a real operation runs, e.g. the AI call. Never used for decoration.</summary>
public partial class LoadingOverlay : ContentView
{
    public static readonly BindableProperty IsBusyProperty =
        BindableProperty.Create(nameof(IsBusy), typeof(bool), typeof(LoadingOverlay), false,
            propertyChanged: (b, _, n) => ((LoadingOverlay)b).Apply((bool)n));

    public static readonly BindableProperty MessageProperty =
        BindableProperty.Create(nameof(Message), typeof(string), typeof(LoadingOverlay), "Working...",
            propertyChanged: (b, _, n) => ((LoadingOverlay)b).MessageLabel.Text = (string)n);

    public LoadingOverlay()
    {
        InitializeComponent();
        MessageLabel.Text = Message;
    }

    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }

    private void Apply(bool busy)
    {
        Indicator.IsRunning = busy;
        IsVisible = busy;
        SemanticProperties.SetDescription(this, busy ? Message : null);
    }
}

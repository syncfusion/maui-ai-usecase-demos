using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.ViewModels;
using AIDispatchLoadPlanner.ViewModels.Approved;
using AIDispatchLoadPlanner.Views;
using AIDispatchLoadPlanner.Views.Approved;
using AIDispatchLoadPlanner.Views.Intake;
using AIDispatchLoadPlanner.Views.Review;

namespace AIDispatchLoadPlanner;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    // The page is not injected here on purpose. Resolving it as a constructor parameter would build every view
    // before InitializeComponent() has loaded Colors.xaml and Styles.xaml, and each StaticResource lookup would fail.
    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(
            _services.GetRequiredService<AppHostPage>())
        {
            Title = "AI Dispatch Load Planner"
        };
    }
}


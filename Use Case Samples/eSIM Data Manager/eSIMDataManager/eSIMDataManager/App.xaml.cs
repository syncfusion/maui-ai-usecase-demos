using eSIMDataManager.ViewModels;

namespace eSIMDataManager;

public partial class App : Application
{
    private readonly MainViewModel viewModel;

    public App(MainViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
#if ANDROID || IOS
        return new Window(new MobileHostPage(viewModel));
#else
        return new Window(new AppShell(viewModel));
#endif
    }
}

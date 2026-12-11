using Microsoft.Extensions.DependencyInjection;

namespace ConflictDetector
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var services = IPlatformApplication.Current?.Services;
            var page = services?.GetService<MainPage>() ?? new MainPage();
            if (page.BindingContext is null && services?.GetService<ViewModels.ConflictDetectorViewModel>() is { } viewModel)
                page.BindingContext = viewModel;
            return new Window(page);
        }
    }
}
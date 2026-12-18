using GeoServiceAvailability.Views;

namespace GeoServiceAvailability
{
	public partial class App : Application
	{
		private readonly IServiceProvider _services;

		public App(IServiceProvider services)
		{
			InitializeComponent();
			_services = services;
		}

		protected override Window CreateWindow(IActivationState? activationState)
		{
			// Resolve the page here, after the App and its resources exist. Taking MainPage in the
			// constructor builds it before Application.Current is set, so StaticResource lookups
			// of app-level keys (e.g. "Line") fail.
			var mainPage = _services.GetRequiredService<MainPage>();
			return new Window(mainPage) { Title = "GeoService AI" };
		}
	}
}

using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Core.Hosting;
using GeoServiceAvailability.Services;
using GeoServiceAvailability.ViewModels;
using GeoServiceAvailability.Views;

namespace GeoServiceAvailability
{
	public static class MauiProgram
	{
		public static MauiApp CreateMauiApp()
		{
			string? licenseKey = Environment.GetEnvironmentVariable("SYNCFUSION_LICENSE_KEY");
			if (!string.IsNullOrWhiteSpace(licenseKey))
			{
				Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(licenseKey);
			}

			var builder = MauiApp.CreateBuilder();
			builder
				.UseMauiApp<App>()
				.ConfigureSyncfusionCore()
				.ConfigureFonts(fonts =>
				{
					fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
					fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				});

			builder.Services.AddSingleton<LocationDataService>();
			builder.Services.AddSingleton<AvailabilityAnalysisService>();
			builder.Services.AddSingleton<MapVisualizationService>();
			builder.Services.AddSingleton<IAIAvailabilityService, AIAvailabilityService>();
			builder.Services.AddSingleton<MainViewModel>();
			builder.Services.AddSingleton<MainPage>();

#if DEBUG
			builder.Logging.AddDebug();
#endif

			return builder.Build();
		}
	}
}

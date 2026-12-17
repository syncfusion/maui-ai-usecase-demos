using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Core.Hosting;
using AIMapVisualization.Models;
using AIMapVisualization.Services;
using AIMapVisualization.ViewModels;
using AIMapVisualization.Views;

namespace AIMapVisualization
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

			builder.Services.AddSingleton<MapThresholds>();
			builder.Services.AddSingleton<LocationDataService>();
			builder.Services.AddSingleton<LocationSearchService>();
			builder.Services.AddSingleton<MarkerVisualizationService>();
			builder.Services.AddSingleton<IAIIntentService, AzureOpenAIIntentService>();
			builder.Services.AddSingleton<MainViewModel>();
			builder.Services.AddSingleton<MainPage>();

#if DEBUG
			builder.Logging.AddDebug();
#endif

			return builder.Build();
		}
	}
}

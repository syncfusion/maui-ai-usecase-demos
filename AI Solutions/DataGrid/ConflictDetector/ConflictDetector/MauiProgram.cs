using ConflictDetector.Services;
using ConflictDetector.ViewModels;
using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Core.Hosting;

namespace ConflictDetector;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureSyncfusionCore()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<IRequirementRepository, InMemoryRequirementRepository>();
        builder.Services.AddSingleton<IConflictAnalyzer, AzureOpenAIConflictAnalyzer>();
        builder.Services.AddSingleton<IConflictReportExporter, ConflictReportExporter>();
        builder.Services.AddSingleton<ConflictDetectorViewModel>();
        builder.Services.AddSingleton<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}

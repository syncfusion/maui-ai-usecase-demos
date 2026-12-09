using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Ai;
using AIDispatchLoadPlanner.ViewModels;
using AIDispatchLoadPlanner.ViewModels.Approved;
using AIDispatchLoadPlanner.ViewModels.Intake;
using AIDispatchLoadPlanner.ViewModels.Review;
using AIDispatchLoadPlanner.Views;
using AIDispatchLoadPlanner.Views.Approved;
using AIDispatchLoadPlanner.Views.Intake;
using AIDispatchLoadPlanner.Views.Review;
using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Core.Hosting;

namespace AIDispatchLoadPlanner;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        SyncfusionLicense.Register();

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureSyncfusionCore()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("MaterialIcons-Regular.ttf", "MaterialIcons");
                fonts.AddFont("MauiMaterialAssets.ttf", "MaterialAssets");
            });

        // Pure services: one in-memory session for the whole app.
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<EligibilityValidationService>();
        builder.Services.AddSingleton<CapacityCalculationService>();
        builder.Services.AddSingleton<TimingCalculationService>();
        builder.Services.AddSingleton<PlanValidationService>();
        builder.Services.AddSingleton<IDispatchDataService, DispatchDataService>();
        builder.Services.AddSingleton<DispatchSessionService>();
        builder.Services.AddSingleton<LayoutService>();
        builder.Services.AddSingleton<NavigationService>();
        builder.Services.AddSingleton<ModalService>();

        // AI: credentials live in SecureStorage only; the client is the single HTTP surface.
        builder.Services.AddSingleton<ISecretStore, MauiSecretStore>();
        builder.Services.AddSingleton<ISeedSource, MauiSeedSource>();
        builder.Services.AddSingleton<AiConfigurationService>();
        builder.Services.AddSingleton<AiEnvironmentImporter>();
        // One shared HttpClient for the app's lifetime (avoids socket exhaustion without needing IHttpClientFactory).
        // The client enforces its own two-minute timeout per request, so this one is set just above it.
        builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromMinutes(2.5) });
        builder.Services.AddSingleton<IChatCompletionClient, AzureOpenAIChatClient>();
        builder.Services.AddSingleton<PlanningRequestBuilder>();
        builder.Services.AddSingleton<SuggestedPlanValidator>();
        builder.Services.AddSingleton<DispatchPlanningService>();

        builder.Services.AddSingleton<PackageIntakeViewModel>();
        builder.Services.AddSingleton<PackageIntakeView>();
        builder.Services.AddSingleton<DispatchPlanReviewViewModel>();
        builder.Services.AddSingleton<DispatchPlanReviewView>();
        builder.Services.AddSingleton<ManifestExportService>();
        builder.Services.AddSingleton<IManifestExporter>(sp => sp.GetRequiredService<ManifestExportService>());
        builder.Services.AddSingleton<ApprovedDispatchPlanViewModel>();
        builder.Services.AddSingleton<ApprovedDispatchPlanView>();

        builder.Services.AddSingleton<AppHostViewModel>();
        builder.Services.AddSingleton<AppHostPage>();


        // Modal content: the same view is shown in the desktop dialog and the mobile bottom sheet.
        builder.Services.AddSingleton<IModalViewFactory>(new ModalViewFactory()
            .Register<PackageEditorViewModel, PackageEditorView>()
            .Register<VehicleEditorViewModel, VehicleEditorView>()
            .Register<ConfigureAiViewModel, ConfigureAiView>()
            .Register<ConfirmationViewModel, ConfirmationView>()
            .Register<ShipmentDetailsViewModel, ShipmentDetailsView>()
            .Register<AssignVehicleViewModel, AssignVehicleView>()
            .Register<DeferShipmentViewModel, DeferShipmentView>()
            .Register<PlanningConsiderationsViewModel, PlanningConsiderationsView>()
            .Register<AlternativePlanViewModel, AlternativePlanView>()
            .Register<ApprovePlanViewModel, ApprovePlanView>());

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}

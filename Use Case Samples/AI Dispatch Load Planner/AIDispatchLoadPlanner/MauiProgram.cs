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
        builder.Services.AddSingleton(new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(2.5)
        });
        builder.Services.AddSingleton<IChatCompletionClient, AzureOpenAIChatClient>();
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
        ModalViewFactory.Register<PackageEditorViewModel, PackageEditorView>();
        ModalViewFactory.Register<VehicleEditorViewModel, VehicleEditorView>();
        ModalViewFactory.Register<ConfigureAiViewModel, ConfigureAiView>();
        ModalViewFactory.Register<ConfirmationViewModel, ConfirmationView>();
        ModalViewFactory.Register<ShipmentDetailsViewModel, ShipmentDetailsView>();
        ModalViewFactory.Register<AssignVehicleViewModel, AssignVehicleView>();
        ModalViewFactory.Register<DeferShipmentViewModel, DeferShipmentView>();
        ModalViewFactory.Register<PlanningConsiderationsViewModel, PlanningConsiderationsView>();
        ModalViewFactory.Register<AlternativePlanViewModel, AlternativePlanView>();
        ModalViewFactory.Register<ApprovePlanViewModel, ApprovePlanView>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}

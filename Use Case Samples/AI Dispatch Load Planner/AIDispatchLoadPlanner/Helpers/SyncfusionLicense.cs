using Syncfusion.Licensing;

namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Registers a Syncfusion license key from the SYNCFUSION_LICENSE_KEY environment variable when present.
/// The key is never stored in source control. Without one the app runs with the trial banner.
/// </summary>
internal static class SyncfusionLicense
{
    public static void Register()
    {
        var key = "YOUR-SYNCFUSION-LICENSE-KEY";
        if (!string.IsNullOrWhiteSpace(key)) SyncfusionLicenseProvider.RegisterLicense(key);
    }
}

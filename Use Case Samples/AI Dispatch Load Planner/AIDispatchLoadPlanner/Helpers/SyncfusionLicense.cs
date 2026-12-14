using Syncfusion.Licensing;

namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Registers a Syncfusion license key read from the SYNCFUSION_LICENSE_KEY environment variable (desktop only).
/// The key is never stored in source control. Without one the app runs with the trial banner.
/// </summary>
internal static class SyncfusionLicense
{
    public static void Register()
    {
#if WINDOWS || MACCATALYST
        var key = Environment.GetEnvironmentVariable("SYNCFUSION_LICENSE_KEY");
        if (!string.IsNullOrWhiteSpace(key)) SyncfusionLicenseProvider.RegisterLicense(key);
#endif
    }
}

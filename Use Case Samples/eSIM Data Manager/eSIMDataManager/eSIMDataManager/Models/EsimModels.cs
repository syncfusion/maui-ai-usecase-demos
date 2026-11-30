using CommunityToolkit.Mvvm.ComponentModel;

namespace eSIMDataManager.Models;

public enum CoverageType { Local, Regional, Global }
public enum PlanType { Limited, Unlimited }
public enum NetworkType { FourG, FiveG }
public enum ProfileStatus { Active, ReadyToInstall, Expired }

public sealed record Plan(
    string Id,
    string Country,
    string Region,
    string Provider,
    double DataLimitGb,
    int ValidityDays,
    decimal Price,
    NetworkType Network,
    CoverageType Coverage,
    PlanType Type,
    string CountryCode = "",
    string Badge = "",
    string NetworkLabel = "",
    string AllocationNote = "",
    string ValidityNote = "",
    string FeatureList = "")
{
    public string DataLabel => Type == PlanType.Unlimited ? "Unlimited" : $"{DataLimitGb:0.#} GB";
}

public sealed partial class EsimProfile : ObservableObject
{
    public required string Id { get; init; }
    public required string ProfileName { get; init; }
    public required string Country { get; init; }
    public required string Carrier { get; init; }
    public required NetworkType Network { get; init; }

    [ObservableProperty]
    private ProfileStatus status;

    public required string Iccid { get; init; }
    public required string ActivationCode { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemainingGb))]
    [NotifyPropertyChangedFor(nameof(TotalGb))]
    [NotifyPropertyChangedFor(nameof(UsagePercent))]
    [NotifyPropertyChangedFor(nameof(UsageFraction))]
    private double allocatedGb;

    public double TotalGb => AllocatedGb;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RemainingGb))]
    [NotifyPropertyChangedFor(nameof(UsagePercent))]
    [NotifyPropertyChangedFor(nameof(UsageFraction))]
    private double consumedGb;

    public double RemainingGb => Math.Max(0, AllocatedGb - ConsumedGb);

    [ObservableProperty]
    private DateTime? activationDate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DaysRemaining))]
    private DateTime expiryDate;

    public int DaysRemaining => Math.Max(0, (ExpiryDate.Date - DateTime.Today).Days);
    public double UsagePercent => AllocatedGb <= 0 ? 0 : Math.Clamp(ConsumedGb / AllocatedGb * 100, 0, 100);
    public double UsageFraction => UsagePercent / 100;
    public List<DailyUsage> DailyUsage { get; init; } = [];
}

public sealed record DailyUsage(string Day, double UsedGb);

public sealed record TopUpPack(double DataGb, decimal Price, int ExtensionDays, string Description, string? Tag = null, bool IsPopular = false)
{
    public string DataLabel => $"{DataGb:0} GB";
    public string ExtensionLabel => $"+{ExtensionDays} Days extension";
    public string PriceText { get; } = $"${Price:0.00}";
    public string PricePerGbText { get; } = $"${Price / (decimal)DataGb:0.00}/GB";
}

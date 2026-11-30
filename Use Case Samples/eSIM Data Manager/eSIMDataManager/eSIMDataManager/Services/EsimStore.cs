using System.Collections.ObjectModel;
using eSIMDataManager.Models;

namespace eSIMDataManager.Services;

public sealed class EsimStore
{
    private int idCounter;
    private int iccidCounter = 254;

    public ObservableCollection<EsimProfile> Profiles { get; } = [];
    public IReadOnlyList<Plan> Plans { get; } =
    [
        new("jp-5-15", "Japan", "Moshi Moshi 5G", "SoftBank Corp.", 5, 15, 8.50m, NetworkType.FiveG, CoverageType.Local, PlanType.Limited,
            "JP", "★ Best Value", "◢ 5G mmWave", "High-Speed 5G", "From activation",
            "⇅  Instant QR Code delivery via email & app\n◉  Personal Hotspot & Tethering allowed\n▤  Local Japanese IP routing (Low ping)"),
        new("jp-unl-7", "Japan", "Tokyo Unlimited Pass", "NTT Docomo", 0, 7, 14m, NetworkType.FiveG, CoverageType.Local, PlanType.Unlimited,
            "JP", "◉ 5G Fast", "5G Fast", "3GB/day full-speed", "From scan",
            "∞  Uncapped browsing after fair-use\n◉  Direct Docomo Tier-1 backbone\n▦  Instant 1-click activation"),
        new("us-10-30", "United States", "Coast-to-Coast 5G", "T-Mobile / AT&T Auto", 10, 30, 18m, NetworkType.FiveG, CoverageType.Local, PlanType.Limited,
            "US", "◈ 5G Ultra", "5G Ultra", "Nationwide 5G", "Monthly flexible",
            "➤  Dual network auto-switching\n◉  High-speed Hotspot enabled\n▦  Encrypted enterprise APN"),
        new("eu-20-30", "Europe Regional", "EuroConnect 33 Nations", "Orange & Vodafone", 20, 30, 26.50m, NetworkType.FiveG, CoverageType.Regional, PlanType.Limited,
            "EU", "♧ 33 Countries", "33 Countries", "Regional Data", "Seamless cross-border",
            "⇄  Zero reconnection crossing borders\n◉  EU GDPR Compliant privacy routing\n▤  Full tethering support in all 33 states"),
        new("kr-5-10", "South Korea", "Seoul FastPass 5G", "SK Telecom", 5, 10, 9.20m, NetworkType.FiveG, CoverageType.Local, PlanType.Limited,
            "KR", "♆ Ultra Latency", "Ultra Latency", "High-Speed 5G", "City & Provincial",
            "⇅  Korean 5G Ultra-wideband\n▦  Instant e-delivery in < 30 seconds\n▤  Bilingual live chat setup guidance"),
        new("fr-10-15", "France", "Bonjour High-Speed", "Bouygues Telecom", 10, 15, 12m, NetworkType.FiveG, CoverageType.Local, PlanType.Limited,
            "FR", "▥ 5G Ready", "5G Ready", "High-Speed 5G", "France & Monaco",
            "◉  Unrestricted hotspot for laptops\n◉  Zero ID or passport verification\n☷  Pre-configured APN profile"),
    ];
    public IReadOnlyList<TopUpPack> TopUpPacks { get; } =
    [
        new(1, 3, 7, "Ideal for instant messaging & navigation"),
        new(3, 7, 15, "Best balance for remote work & city sharing", "Most Popular", true),
        new(5, 10, 30, "High-speed streaming and continuous hotspots", "Best Value")
    ];
    public event EventHandler? Changed;
    public EsimProfile? SelectedProfile { get; set; }
    public EsimProfile? ActiveProfile => Profiles.FirstOrDefault(p => p.Status == ProfileStatus.Active);

    public EsimStore()
    {
        var active = new EsimProfile
        {
            Id = "demo-jp-active", ProfileName = "Japan 5G Explorer", Country = "Japan", Carrier = "SoftBank Corp.", Network = NetworkType.FiveG,
            Status = ProfileStatus.Active, Iccid = "DEMO-8931-0248", ActivationCode = "LPA:1$demo.carrier.example$SAMPLEJP001",
            AllocatedGb = 10, ConsumedGb = 6.8, ActivationDate = DateTime.Today.AddDays(-4), ExpiryDate = DateTime.Today.AddDays(6),
            DailyUsage = [new("Mon", .8), new("Tue", 1.1), new("Wed", .9), new("Thu", 1.4), new("Fri", 1.0), new("Sat", .9), new("Sun", .7)]
        };
        Profiles.Add(active);
        Profiles.Add(new EsimProfile
        {
            Id = "demo-fr-ready", ProfileName = "France City Break", Country = "France", Carrier = "HexaTel (demo)", Network = NetworkType.FourG,
            Status = ProfileStatus.ReadyToInstall, Iccid = "DEMO-8931-0249", ActivationCode = "LPA:1$demo.carrier.example$SAMPLEFR001",
            AllocatedGb = 5, ConsumedGb = 0, ExpiryDate = DateTime.Today.AddDays(15)
        });
        Profiles.Add(new EsimProfile
        {
            Id = "demo-us-expired", ProfileName = "USA Road Trip", Country = "USA", Carrier = "Liberty Connect (demo)", Network = NetworkType.FiveG,
            Status = ProfileStatus.Expired, Iccid = "DEMO-8931-0200", ActivationCode = "LPA:1$demo.carrier.example$SAMPLEUS000",
            AllocatedGb = 5, ConsumedGb = 5, ActivationDate = DateTime.Today.AddDays(-40), ExpiryDate = DateTime.Today.AddDays(-10)
        });
        Profiles.Add(new EsimProfile
        {
            Id = "demo-th-expired", ProfileName = "Thailand Unlimited", Country = "Thailand", Carrier = "AIS / TrueMove (demo)", Network = NetworkType.FourG,
            Status = ProfileStatus.Expired, Iccid = "DEMO-8931-0201", ActivationCode = "LPA:1$demo.carrier.example$SAMPLETH000",
            AllocatedGb = 15, ConsumedGb = 15, ActivationDate = DateTime.Today.AddDays(-120), ExpiryDate = DateTime.Today.AddDays(-90)
        });
        Profiles.Add(new EsimProfile
        {
            Id = "demo-it-expired", ProfileName = "Italy City Explorer", Country = "Italy", Carrier = "Roma Mobile (demo)", Network = NetworkType.FourG,
            Status = ProfileStatus.Expired, Iccid = "DEMO-8931-0202", ActivationCode = "LPA:1$demo.carrier.example$SAMPLEIT000",
            AllocatedGb = 3, ConsumedGb = 2.7, ActivationDate = DateTime.Today.AddDays(-75), ExpiryDate = DateTime.Today.AddDays(-60)
        });
        SelectedProfile = active;
    }

    public IReadOnlyList<Plan> SearchPlans(string search, string? country, CoverageType? coverage, NetworkType? network, PlanType? type, int? days)
    {
        var query = search.Trim();
        var countryFilter = country?.Trim() switch
        {
            "USA" => "United States",
            "Korea" => "South Korea",
            "Europe" or "Europe (33)" => "Europe Regional",
            var value => value
        };

        return Plans.Where(p => (string.IsNullOrEmpty(query) || p.Country.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Region.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Provider.Contains(query, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrEmpty(countryFilter) || p.Country.Equals(countryFilter, StringComparison.OrdinalIgnoreCase))
            && (coverage is null || p.Coverage == coverage) && (network is null || p.Network == network)
            && (type is null || p.Type == type) && (days is null || p.ValidityDays == days)).ToList();
    }

    public EsimProfile Purchase(Plan plan)
    {
        var nextId = Interlocked.Increment(ref idCounter);
        var profile = new EsimProfile
        {
            Id = $"demo-{nextId:D3}", ProfileName = $"{plan.Country} {plan.Network} Traveler", Country = plan.Country, Carrier = plan.Provider,
            Network = plan.Network, Status = ProfileStatus.ReadyToInstall, Iccid = $"DEMO-8931-{Interlocked.Increment(ref iccidCounter):D4}", ActivationCode = $"LPA:1$demo.carrier.example$SAMPLE{plan.Id.ToUpperInvariant().Replace('-', '0')}",
            AllocatedGb = plan.Type == PlanType.Unlimited ? 0 : plan.DataLimitGb, ConsumedGb = 0, ExpiryDate = DateTime.Today.AddDays(plan.ValidityDays)
        };
        Profiles.Add(profile);
        SelectedProfile = profile;
        Changed?.Invoke(this, EventArgs.Empty);
        return profile;
    }

    public bool Activate(EsimProfile profile)
    {
        if (profile.Status != ProfileStatus.ReadyToInstall) return false;
        profile.Status = ProfileStatus.Active;
        profile.ActivationDate = DateTime.Today;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool TopUp(EsimProfile profile, TopUpPack pack)
    {
        if (profile.Status != ProfileStatus.Active) return false;
        profile.AllocatedGb += pack.DataGb;
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Renew(EsimProfile profile)
    {
        profile.ConsumedGb = 0;
        profile.ExpiryDate = DateTime.Today.AddDays(14);
        if (profile.Status == ProfileStatus.Expired)
        {
            profile.Status = ProfileStatus.Active;
            profile.ActivationDate = DateTime.Today;
        }
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

}

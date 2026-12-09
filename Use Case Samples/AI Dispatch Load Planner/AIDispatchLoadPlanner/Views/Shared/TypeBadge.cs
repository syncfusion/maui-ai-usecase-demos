using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>Package type badge. Every shipment gets one, including Standard.</summary>
public sealed class TypeBadge : StateChip
{
    public static readonly BindableProperty PackageTypeProperty =
        BindableProperty.Create(nameof(PackageType), typeof(PackageType), typeof(TypeBadge), PackageType.Standard,
            propertyChanged: (b, _, n) => ((TypeBadge)b).Presentation = StatePresentation.ForPackageType((PackageType)n));

    public TypeBadge() => Presentation = StatePresentation.ForPackageType(PackageType.Standard);

    public PackageType PackageType
    {
        get => (PackageType)GetValue(PackageTypeProperty);
        set => SetValue(PackageTypeProperty, value);
    }
}

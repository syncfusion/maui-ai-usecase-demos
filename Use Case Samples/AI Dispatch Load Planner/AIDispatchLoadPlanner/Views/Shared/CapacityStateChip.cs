using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>Capacity state: Normal, Near Capacity, Review, Over Capacity. Text, icon and colour together.</summary>
public sealed class CapacityStateChip : StateChip
{
    public static readonly BindableProperty StateProperty =
        BindableProperty.Create(nameof(State), typeof(CapacityState), typeof(CapacityStateChip), CapacityState.Normal,
            propertyChanged: (b, _, n) => ((CapacityStateChip)b).Presentation = StatePresentation.ForCapacity((CapacityState)n));

    public CapacityStateChip() => Presentation = StatePresentation.ForCapacity(CapacityState.Normal);

    public CapacityState State
    {
        get => (CapacityState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }
}

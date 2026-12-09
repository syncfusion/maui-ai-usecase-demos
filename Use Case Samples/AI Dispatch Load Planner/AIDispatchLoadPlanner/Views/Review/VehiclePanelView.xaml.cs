using AIDispatchLoadPlanner.ViewModels.Review;
using Syncfusion.Maui.ListView;

namespace AIDispatchLoadPlanner.Views.Review;

/// <summary>
/// Everything about one vehicle. <see cref="IsCompact"/> switches between the desktop panel (full row actions,
/// details inline) and the mobile content (compact rows, details behind a disclosure). View plumbing only.
/// </summary>
public partial class VehiclePanelView : ContentView
{
    public static readonly BindableProperty IsCompactProperty =
        BindableProperty.Create(nameof(IsCompact), typeof(bool), typeof(VehiclePanelView), false,
            propertyChanged: (b, _, _) => ((VehiclePanelView)b).ApplyMode());

    public VehiclePanelView()
    {
        InitializeComponent();
        ApplyMode();
    }

    public bool IsCompact { get => (bool)GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }

    private void ApplyMode()
    {
        ShipmentList.ItemTemplate = (DataTemplate)Resources[IsCompact ? "CompactRow" : "DesktopRow"];
        ShipmentList.ItemSize = IsCompact ? VehiclePanelViewModel.CompactRowHeight : VehiclePanelViewModel.ShipmentRowHeight;
        ShipmentList.SetBinding(HeightRequestProperty,
            new Binding(IsCompact ? nameof(VehiclePanelViewModel.CompactShipmentsHeight) : nameof(VehiclePanelViewModel.ShipmentsHeight)));
        DetailsSection.ShowHeader = IsCompact;
        DetailsSection.IsExpanded = !IsCompact;
    }

    private void OnShipmentTapped(object? sender, Syncfusion.Maui.ListView.ItemTappedEventArgs e)
    {
        if (e.DataItem is ShipmentRowViewModel row) row.Commands?.Open?.Execute(row);
    }
}

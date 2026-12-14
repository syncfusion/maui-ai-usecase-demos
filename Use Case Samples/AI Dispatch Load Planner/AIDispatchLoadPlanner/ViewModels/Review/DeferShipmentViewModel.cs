using AIDispatchLoadPlanner.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Review;

/// <summary>Mark for Future Dispatch. The reason is mandatory and recorded on the shipment.</summary>
public sealed partial class DeferShipmentViewModel : ObservableObject
{
    private readonly DispatchSessionService _session;
    private readonly ModalService _modal;

    public DeferShipmentViewModel(DispatchSessionService session, ModalService modal, string packageId)
    {
        _session = session;
        _modal = modal;
        PackageId = packageId;
        var package = session.Session.Packages.First(p => p.Id == packageId);
        Heading = $"{package.Id} \u00B7 {package.Destination}";
    }

    public string PackageId { get; }
    public string Heading { get; }

    [ObservableProperty] private string _reason = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";
    public bool HasError => ErrorMessage.Length > 0;

    [RelayCommand]
    private void Confirm()
    {
        var result = _session.Defer(PackageId, Reason);
        if (!result.IsSuccess) { ErrorMessage = result.FirstError ?? "The shipment could not be deferred."; return; }
        _modal.Close(ModalOutcome.Primary, PackageId);
    }

    [RelayCommand] private void Cancel() => _modal.Close(ModalOutcome.Dismissed);
}

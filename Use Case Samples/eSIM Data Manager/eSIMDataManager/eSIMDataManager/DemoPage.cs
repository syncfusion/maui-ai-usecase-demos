using eSIMDataManager.Controls;
using eSIMDataManager.Models;
using eSIMDataManager.ViewModels;
using Syncfusion.Maui.Buttons;
using Syncfusion.Maui.Popup;

namespace eSIMDataManager;

public class DemoPage
{
    private MainViewModel ViewModel { get; }

    /// <summary>True on the phone targets, where every dialog is presented as a bottom sheet.</summary>
    private static bool IsBottomSheetHost =>
#if ANDROID || IOS
        true;
#else
        false;
#endif

    private readonly SfPopup qrPopup = new()
    {
        ShowHeader = false,
        ShowFooter = false,
        WidthRequest = 700,
        StaysOpen = true,
        AutoSizeMode = PopupAutoSizeMode.Height,
        PopupStyle = new PopupStyle
        {
            PopupBackground = Colors.White,
            MessageBackground = Colors.White,
            CornerRadius = 10
        }
    };
    private readonly SfPopup topUpPopup = new()
    {
        ShowHeader = false,
        ShowFooter = false,
        WidthRequest = 720,
        StaysOpen = true,
        AutoSizeMode = PopupAutoSizeMode.Height,
        PopupStyle = new PopupStyle { PopupBackground = Colors.White, MessageBackground = Colors.White }
    };
    private readonly SfPopup purchasePopup = new()
    {
        ShowHeader = false,
        ShowFooter = false,
        WidthRequest = 520,
        StaysOpen = true,
        AutoSizeMode = PopupAutoSizeMode.Height,
        PopupStyle = new PopupStyle
        {
            PopupBackground = Colors.White,
            MessageBackground = Colors.White,
            CornerRadius = 16
        }
    };
    private TopUpPopupContent? topUpContent;
    private QrPopupContent? qrContent;
    private PurchasePopupContent? purchaseContent;
    private double availableTopUpWidth = 720;
    private double availableHeight;
    private EsimProfile? popupProfile;

    public DemoPage(MainViewModel viewModel)
    {
        ViewModel = viewModel;
    }

    public SfPopup TopUpPopupView => topUpPopup;

    public SfPopup QrPopupView => qrPopup;

    public SfPopup PurchasePopupView => purchasePopup;

    public void UpdateTopUpPopupWidth(double availableWidth, double availableHeight = 0)
    {
        if (availableHeight > 0) this.availableHeight = availableHeight;
        // Remember the real width on every path. The mobile branch used to return before
        // this assignment, so the popups were sized from the 720 default instead of the
        // actual screen width.
        availableTopUpWidth = availableWidth;

        if (IsBottomSheetHost)
        {
            ApplyBottomSheet(qrPopup, availableWidth);
            ApplyBottomSheet(topUpPopup, availableWidth);
            ApplyBottomSheet(purchasePopup, availableWidth);
            topUpContent?.SetCompact(true);
            qrContent?.SetCompact(true);
            purchaseContent?.SetCompact(true);
            var viewport = this.availableHeight > 0 ? this.availableHeight : 640;
            topUpContent?.SetViewport(viewport);
            qrContent?.SetViewport(viewport);
            purchaseContent?.SetViewport(viewport);
            // Push the scroll cap down to the content now that the sheet size is known.
            topUpContent?.ApplyViewport();
            qrContent?.ApplyViewport();
            purchaseContent?.ApplyViewport();
            return;
        }

        var compact = availableWidth < 620;
        var width = compact ? Math.Max(320, availableWidth - 24) : Math.Clamp(availableWidth - 32, 480, 720);
        topUpPopup.WidthRequest = width;
        topUpPopup.AutoSizeMode = PopupAutoSizeMode.Height;
        topUpContent?.SetCompact(compact);

        qrPopup.WidthRequest = Math.Clamp(availableWidth - 32, 320, 700);
        if (this.availableHeight > 0)
        {
            // Size to content but never taller than the screen, so the footer stays visible
            // and the body scrolls instead of overflowing.
            qrPopup.AutoSizeMode = PopupAutoSizeMode.Height;
            qrPopup.MaximumHeightRequest = (int)Math.Max(360, this.availableHeight - 24);
        }
        qrContent?.SetCompact(qrPopup.WidthRequest < 620);
        if (this.availableHeight > 0)
            qrContent?.SetViewport(this.availableHeight);

        purchasePopup.WidthRequest = Math.Clamp(availableWidth - 32, 320, 520);
        if (this.availableHeight > 0)
        {
            purchasePopup.AutoSizeMode = PopupAutoSizeMode.Height;
            purchasePopup.MaximumHeightRequest = (int)Math.Max(360, this.availableHeight - 24);
        }
        purchaseContent?.SetCompact(purchasePopup.WidthRequest < 420);
    }

    /// <summary>
    /// Turns the popup into a full-width bottom sheet: anchored to the bottom edge, with the
    /// slide-up animation used by mobile sheets. The sheet rounds only the top corners
    /// because the bottom edge sits flush against the screen.
    /// </summary>
    private void ApplyBottomSheet(SfPopup target, double availableWidth)
    {
        // The sheet spans the full width of the screen, edge to edge.
        target.WidthRequest = Math.Max(320, availableWidth);
        // The sheet hugs its content and never grows past the visible screen.
        target.AutoSizeMode = PopupAutoSizeMode.Height;
        target.AnimationMode = PopupAnimationMode.SlideOnBottom;
        target.PopupStyle.CornerRadius = BottomSheetChrome.TopCorners();

        var viewport = (int)Math.Max(360, availableHeight > 0 ? availableHeight : 640);
        target.MaximumHeightRequest = viewport;
    }

    /// <summary>
    /// Keeps a bottom sheet anchored to the bottom edge of the screen. The sheet hugs its
    /// content, so the top edge moves as the content grows or shrinks.
    /// </summary>
    private void AnchorSheetToBottom(SfPopup target)
    {
        if (!IsBottomSheetHost) return;

        var viewport = (int)Math.Max(360, availableHeight > 0 ? availableHeight : 640);

        // The popup itself is not laid out by the MAUI visual tree, so its Height stays
        // unset. The measured height of the sheet content is used instead.
        var sheetHeight = target.Height > 0 ? target.Height : 0;
        if (sheetHeight <= 0)
        {
            if (target == qrPopup && qrContent != null)
                sheetHeight = qrContent.SheetHeight;
            else if (target == topUpPopup && topUpContent != null)
                sheetHeight = topUpContent.SheetHeight;
            else if (target == purchasePopup && purchaseContent != null)
                sheetHeight = purchaseContent.SheetHeight;
        }
        if (sheetHeight <= 0) return;

        target.StartY = Math.Max(0, viewport - (int)Math.Ceiling(sheetHeight));
    }

    private void ShowQrPopup(EsimProfile? profile)
    {
        if (qrContent is not null)
            CloseQrPopup();

        popupProfile = profile ?? ViewModel.SelectedProfile;
        var content = new QrPopupContent(popupProfile);
        qrContent = content;
        content.SetSheet(IsBottomSheetHost);
        content.ScannedRequested += OnQrScannedRequested;
        content.CloseRequested += OnQrCloseRequested;
        content.SheetResized += OnQrSheetResized;
        qrPopup.ContentTemplate = new DataTemplate(() => content.Content);
        // On mobile the sheet always uses the stacked arrangement; the wide layout is
        // reserved for the desktop dialog.
        content.SetCompact(IsBottomSheetHost || qrPopup.WidthRequest < 620);
        UpdateTopUpPopupWidth(availableTopUpWidth);
        AnchorSheetToBottom(qrPopup);
        qrPopup.Show();
    }

    private void OnQrScannedRequested(object? sender, EventArgs e)
    {
        if (popupProfile is { Status: ProfileStatus.ReadyToInstall } readyProfile)
            ViewModel.Store.Activate(readyProfile);
        CloseQrPopup();
    }

    private void OnQrCloseRequested(object? sender, EventArgs e) => CloseQrPopup();

    private void OnQrSheetResized(object? sender, EventArgs e) => AnchorSheetToBottom(qrPopup);

    private void CloseQrPopup()
    {
        qrPopup.Dismiss();
        if (qrContent is not { } content)
            return;

        content.ScannedRequested -= OnQrScannedRequested;
        content.CloseRequested -= OnQrCloseRequested;
        content.SheetResized -= OnQrSheetResized;
        content.Dispose();
        qrContent = null;
        qrPopup.ContentTemplate = new DataTemplate(() => new Grid());
    }

    public void QrActiveClicked(object? sender, EventArgs e) => ShowQrPopup(ViewModel.ActiveProfile);
    public async void TopUpActiveClicked(object? sender, EventArgs e) => await OpenTopUp(ViewModel.ActiveProfile);
    public void QrItemClicked(object? sender, EventArgs e) => ShowQrPopup((sender as Element)?.BindingContext as EsimProfile);
    public async void TopUpItemClicked(object? sender, EventArgs e) => await OpenTopUp((sender as Element)?.BindingContext as EsimProfile);

    private async Task OpenTopUp(EsimProfile? profile)
    {
        if (profile is null || profile.Status != ProfileStatus.Active) { await ViewModel.TopUpCommand.ExecuteAsync(profile); return; }
        popupProfile = profile;
        ViewModel.TopUpProfile = profile;
        ViewModel.SelectedTopUpGb = 3;

        if (topUpContent is not null)
            CloseTopUp();

        var content = new TopUpPopupContent(ViewModel);
        topUpContent = content;
        content.SetSheet(IsBottomSheetHost);
        content.CloseRequested += OnTopUpCloseRequested;
        content.CancelRequested += OnTopUpCloseRequested;
        content.ChangePaymentRequested += OnChangePaymentRequested;
        content.PurchaseRequested += OnTopUpPurchaseRequested;
        content.SheetResized += OnTopUpSheetResized;

        topUpPopup.ContentTemplate = new DataTemplate(() => content.Content);
        UpdateTopUpPopupWidth(availableTopUpWidth);
        AnchorSheetToBottom(topUpPopup);
        topUpPopup.Show();
    }

    private void CloseTopUp()
    {
        topUpPopup.Dismiss();
        if (topUpContent is not { } content)
            return;

        content.CloseRequested -= OnTopUpCloseRequested;
        content.CancelRequested -= OnTopUpCloseRequested;
        content.ChangePaymentRequested -= OnChangePaymentRequested;
        content.PurchaseRequested -= OnTopUpPurchaseRequested;
        content.SheetResized -= OnTopUpSheetResized;
        content.Dispose();
        topUpContent = null;
        topUpPopup.ContentTemplate = new DataTemplate(() => new Grid());
    }

    private void OnTopUpCloseRequested(object? sender, EventArgs e) => CloseTopUp();

    private void OnTopUpSheetResized(object? sender, EventArgs e) => AnchorSheetToBottom(topUpPopup);

    private void OnTopUpPurchaseRequested(object? sender, EventArgs e)
    {
        if (popupProfile is { } profile)
            ConfirmTopUp(profile);
    }

    private async void ConfirmTopUp(EsimProfile profile)
    {
        if (profile.Status != ProfileStatus.Active)
            return;

        CloseTopUp();
        await ViewModel.TopUpVM.ConfirmTopUpCommand.ExecuteAsync(null);
    }

    private async void OnChangePaymentRequested(object? sender, EventArgs e) =>
        await ViewModel.TopUpVM.ChangePaymentMethodCommand.ExecuteAsync(null);

    public void ActivateItemClicked(object? sender, EventArgs e) => ShowQrPopup((sender as Element)?.BindingContext as EsimProfile);
    public async void RenewItemClicked(object? sender, EventArgs e) => await ViewModel.RenewCommand.ExecuteAsync((sender as Element)?.BindingContext as EsimProfile);
    public void QrSelectedClicked(object? sender, EventArgs e) => ShowQrPopup(ViewModel.SelectedProfile);
    public void BuyPlanClicked(object? sender, EventArgs e)
    {
        var plan = (sender as Element)?.BindingContext as Plan ?? ViewModel.SelectedPlan;
        if (plan is null) return;
        ViewModel.SelectedPlan = plan;
        OpenPurchase(plan);
    }

    /// <summary>Opens the Purchase Plan checkout dialog for the given plan.</summary>
    private void OpenPurchase(Plan plan)
    {
        if (purchaseContent is not null)
            ClosePurchase();

        var content = new PurchasePopupContent(plan);
        purchaseContent = content;
        content.SetSheet(IsBottomSheetHost);
        content.CloseRequested += OnPurchaseCloseRequested;
        content.CancelRequested += OnPurchaseCloseRequested;
        content.ChangePaymentRequested += OnChangePaymentRequested;
        content.PurchaseRequested += OnPurchaseRequested;
        content.SheetResized += OnPurchaseSheetResized;

        purchasePopup.ContentTemplate = new DataTemplate(() => content.Content);
        UpdateTopUpPopupWidth(availableTopUpWidth);
        AnchorSheetToBottom(purchasePopup);
        purchasePopup.Show();
    }

    private void ClosePurchase()
    {
        purchasePopup.Dismiss();
        if (purchaseContent is not { } content)
            return;

        content.CloseRequested -= OnPurchaseCloseRequested;
        content.CancelRequested -= OnPurchaseCloseRequested;
        content.ChangePaymentRequested -= OnChangePaymentRequested;
        content.PurchaseRequested -= OnPurchaseRequested;
        content.SheetResized -= OnPurchaseSheetResized;
        content.Dispose();
        purchaseContent = null;
        purchasePopup.ContentTemplate = new DataTemplate(() => new Grid());
    }

    private void OnPurchaseCloseRequested(object? sender, EventArgs e) => ClosePurchase();

    private void OnPurchaseSheetResized(object? sender, EventArgs e) => AnchorSheetToBottom(purchasePopup);

    private async void OnPurchaseRequested(object? sender, EventArgs e)
    {
        if (ViewModel.SelectedPlan is { } plan)
            await ConfirmPurchase(plan);
    }

    /// <summary>Completes the simulated purchase. No payment is taken and no eSIM is provisioned.</summary>
    private async Task ConfirmPurchase(Plan plan)
    {
        ClosePurchase();
        ViewModel.SelectedPlan = plan;
        await ViewModel.StoreVM.ConfirmPurchaseCommand.ExecuteAsync(null);
    }
    public void DestinationClicked(object? sender, EventArgs e) { var text = sender switch { Syncfusion.Maui.Core.SfChip chip => chip.Text, Syncfusion.Maui.Buttons.SfButton button => button.Text, _ => null }; if (!string.IsNullOrWhiteSpace(text)) { var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries); ViewModel.SelectCountry(words.Length > 1 ? string.Join(' ', words.Skip(1)) : words[0]); } }
    public void FilterClicked(object? sender, EventArgs e) { if (sender is Syncfusion.Maui.Buttons.SfButton button && button.Text is not null) ViewModel.SelectCoverage(button.Text); }
    public void NetworkFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) { if (e.AddedItems?.FirstOrDefault() is string value) ViewModel.SetNetworkFilter(value); }
    public void QuotaFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) { if (e.AddedItems?.FirstOrDefault() is string value) ViewModel.SetQuotaFilter(value); }
    public void DurationFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) { if (e.AddedItems?.FirstOrDefault() is string value) ViewModel.SetDurationFilter(value); }
    public void SortFilterSelected(object? sender, Syncfusion.Maui.Inputs.SelectionChangedEventArgs e) { if (e.AddedItems?.FirstOrDefault() is string value) ViewModel.SetSortFilter(value); }
}

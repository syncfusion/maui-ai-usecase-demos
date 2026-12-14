using System.ComponentModel;
using AIDispatchLoadPlanner.Helpers;
using AIDispatchLoadPlanner.ViewModels;

namespace AIDispatchLoadPlanner.Views.Shared;

/// <summary>
/// Frame shared by the desktop dialog and the mobile bottom sheet. The body view is created only while this
/// surface is the active container, so the content ViewModel is never bound to two views at once.
/// </summary>
public partial class ModalSurface : ContentView
{
    public static readonly BindableProperty IsActiveProperty =
        BindableProperty.Create(nameof(IsActive), typeof(bool), typeof(ModalSurface), false,
            propertyChanged: (b, _, _) => ((ModalSurface)b).RefreshBody());

    private AppHostViewModel? _host;

    public ModalSurface() => InitializeComponent();

    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_host is not null) _host.PropertyChanged -= OnHostPropertyChanged;
        _host = BindingContext as AppHostViewModel;
        if (_host is not null) _host.PropertyChanged += OnHostPropertyChanged;
        UpdateBodyRowSizing();
        RefreshBody();
    }

    private void OnHostPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppHostViewModel.ModalContent)) RefreshBody();
        if (e.PropertyName == nameof(AppHostViewModel.IsDesktopLayout)) UpdateBodyRowSizing();
    }

    private void UpdateBodyRowSizing() =>
        ModalLayout.RowDefinitions[2].Height = _host?.IsDesktopLayout == true
            ? GridLength.Auto
            : new GridLength(1, GridUnitType.Star);

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        RefreshBody();
    }

    private void RefreshBody()
    {
        var factory = Handler?.MauiContext?.Services.GetService<IModalViewFactory>();
        BodyHost.Content = IsActive ? factory?.Create(_host?.ModalContent) : null;
    }
}

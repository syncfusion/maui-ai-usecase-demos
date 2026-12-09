namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Maps a modal content ViewModel type to the view that renders it. The same view is used inside the
/// desktop dialog and the mobile bottom sheet.
/// </summary>
public static class ModalViewFactory
{
    private static readonly Dictionary<Type, Func<View>> Map = new();

    public static void Register<TViewModel, TView>() where TView : View, new() =>
        Map[typeof(TViewModel)] = () => new TView();

    public static View? Create(object? viewModel)
    {
        if (viewModel is null || !Map.TryGetValue(viewModel.GetType(), out var create)) return null;
        var view = create();
        view.BindingContext = viewModel;
        return view;
    }
}

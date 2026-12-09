namespace AIDispatchLoadPlanner.Helpers;

/// <summary>
/// Maps a modal content ViewModel type to the view that renders it. The same view is used inside the
/// desktop dialog and the mobile bottom sheet.
/// </summary>
public interface IModalViewFactory
{
    View? Create(object? viewModel);
}

public sealed class ModalViewFactory : IModalViewFactory
{
    private readonly Dictionary<Type, Func<View>> _map = new();

    public ModalViewFactory Register<TViewModel, TView>() where TView : View, new()
    {
        _map[typeof(TViewModel)] = () => new TView();
        return this;
    }

    public View? Create(object? viewModel)
    {
        if (viewModel is null || !_map.TryGetValue(viewModel.GetType(), out var create)) return null;
        var view = create();
        view.BindingContext = viewModel;
        return view;
    }
}

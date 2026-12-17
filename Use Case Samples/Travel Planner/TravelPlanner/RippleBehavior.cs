namespace TravelPlanner;

// Repeats an expanding, fading ripple on the element while it is visible, used for the place highlight on the map.
public class RippleBehavior : Behavior<VisualElement>
{
    private CancellationTokenSource? _cts;

    protected override void OnAttachedTo(VisualElement bindable)
    {
        base.OnAttachedTo(bindable);
        _cts = new CancellationTokenSource();
        _ = RippleAsync(bindable, _cts.Token);
    }

    protected override void OnDetachingFrom(VisualElement bindable)
    {
        _cts?.Cancel();
        _cts = null;
        base.OnDetachingFrom(bindable);
    }

    private static async Task RippleAsync(VisualElement element, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (!element.IsVisible)
            {
                await Task.Delay(200);
                continue;
            }

            element.Scale = 0.5;
            element.Opacity = 0.9;
            await Task.WhenAll(
                element.ScaleToAsync(1.4, 1000, Easing.CubicOut),
                element.FadeToAsync(0, 1000, Easing.CubicOut));
        }
    }
}

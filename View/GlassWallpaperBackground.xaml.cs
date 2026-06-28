namespace PROJEKALPROGDRAFT.Views;

public partial class GlassWallpaperBackground : ContentView
{
    private CancellationTokenSource? animationToken;

    public GlassWallpaperBackground()
    {
        InitializeComponent();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        if (Handler != null)
            StartAnimations();
        else
            StopAnimations();
    }

    private void StartAnimations()
    {
        if (animationToken != null)
            return;

        animationToken = new CancellationTokenSource();

        _ = AnimateShapeAsync(BlobOne, 35, 25, 9000, animationToken.Token);
        _ = AnimateShapeAsync(BlobTwo, -30, 35, 10500, animationToken.Token);
        _ = AnimateShapeAsync(BlobThree, 28, -30, 9800, animationToken.Token);
    }

    private void StopAnimations()
    {
        animationToken?.Cancel();
        animationToken?.Dispose();
        animationToken = null;
    }

    private async Task AnimateShapeAsync(
        VisualElement element,
        double moveX,
        double moveY,
        uint duration,
        CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.WhenAll(
                    element.TranslateTo(moveX, moveY, duration, Easing.CubicInOut),
                    element.RotateTo(element.Rotation + 20, duration, Easing.CubicInOut),
                    element.FadeTo(0.55, duration / 2, Easing.CubicInOut)
                );

                if (token.IsCancellationRequested)
                    break;

                await Task.WhenAll(
                    element.TranslateTo(-moveX, -moveY, duration, Easing.CubicInOut),
                    element.RotateTo(element.Rotation - 20, duration, Easing.CubicInOut),
                    element.FadeTo(0.28, duration / 2, Easing.CubicInOut)
                );

                if (token.IsCancellationRequested)
                    break;

                await element.TranslateTo(0, 0, duration, Easing.CubicInOut);
            }
            catch
            {
                break;
            }
        }
    }
}
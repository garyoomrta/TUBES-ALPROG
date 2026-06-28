namespace PROJEKALPROGDRAFT.Views;

public partial class AnimatedBlueBackground : ContentView
{
    private CancellationTokenSource? animationToken;

    public AnimatedBlueBackground()
    {
        InitializeComponent();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();

        if (Handler != null)
        {
            StartAnimations();
        }
        else
        {
            StopAnimations();
        }
    }

    private void StartAnimations()
    {
        if (animationToken != null)
            return;

        animationToken = new CancellationTokenSource();

        _ = AnimateShapeAsync(BlobOne, 35, 25, 9000, animationToken.Token);
        _ = AnimateShapeAsync(BlobTwo, -30, 35, 10500, animationToken.Token);
        _ = AnimateShapeAsync(BlobThree, 28, -30, 9800, animationToken.Token);
        _ = AnimateShapeAsync(BlobFour, -40, -25, 12000, animationToken.Token);
        _ = AnimateShapeAsync(SmallShapeOne, -20, 25, 7600, animationToken.Token);
        _ = AnimateShapeAsync(SmallShapeTwo, 25, -20, 8200, animationToken.Token);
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
                    element.RotateTo(element.Rotation + 18, duration, Easing.CubicInOut),
                    element.FadeTo(0.75, duration / 2, Easing.CubicInOut)
                );

                if (token.IsCancellationRequested)
                    break;

                await Task.WhenAll(
                    element.TranslateTo(-moveX, -moveY, duration, Easing.CubicInOut),
                    element.RotateTo(element.Rotation - 18, duration, Easing.CubicInOut),
                    element.FadeTo(0.35, duration / 2, Easing.CubicInOut)
                );

                if (token.IsCancellationRequested)
                    break;

                await Task.WhenAll(
                    element.TranslateTo(0, 0, duration, Easing.CubicInOut),
                    element.RotateTo(0, duration, Easing.CubicInOut),
                    element.FadeTo(0.55, duration / 2, Easing.CubicInOut)
                );
            }
            catch
            {
                break;
            }
        }
    }
}
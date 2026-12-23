using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Showcase.Cameras;
#if ANDROID
using AndroidX.Camera.Core;
using AndroidX.Camera.Core.ResolutionSelector;
using Java.Util.Concurrent;
#endif

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codewatcher
/// <summary>
/// Entrega os quadros da câmera, que o CameraView do Toolkit não dá. No Android, pendura na mesma câmera um
/// ImageAnalysis da CameraX: só o quadro mais novo chega, então uma leitura lenta não acumula fila. No
/// Windows, onde não há acesso aos quadros, tira uma foto atrás da outra, só na memória.
/// </summary>
public sealed partial class CodeWatcher : IDisposable
{
    private readonly CameraView _view;
    private readonly bool _detailed;
    private readonly Action<LumaFrame> _onFrame;
    private readonly CancellationTokenSource _stop = new();

    /// <param name="view">A câmera, já na tela.</param>
    /// <param name="detailed">Quadros maiores, para barras compridas como as de boleto.</param>
    /// <param name="onFrame">Chamado fora da thread da tela, um quadro por vez.</param>
    public CodeWatcher(CameraView view, bool detailed, Action<LumaFrame> onFrame)
    {
        (_view, _detailed, _onFrame) = (view, detailed, onFrame);
        Start();
    }

#if ANDROID
    private ImageAnalysis? _analysis;
    private IExecutorService? _thread;

    private void Start()
    {
        var size = _detailed ? new Android.Util.Size(1920, 1440) : new Android.Util.Size(1280, 960);
        var selector = new ResolutionSelector.Builder()
            .SetAspectRatioStrategy(AspectRatioStrategy.Ratio43FallbackAutoStrategy!) // a mesma proporção da imagem ao vivo
            .SetResolutionStrategy(new ResolutionStrategy(size, ResolutionStrategy.FallbackRuleClosestHigherThenLower))
            .Build();
        _analysis = new ImageAnalysis.Builder()
            .SetResolutionSelector(selector)
            .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)
            .Build();
        _thread = Executors.NewSingleThreadExecutor()!;
        _analysis.SetAnalyzer(_thread, new Analyzer(_onFrame));
        // O Toolkit solta todos os usos quando a câmera abre, troca ou volta: aqui se confere e se liga de novo.
        _ = AttachAsync();
        _view.Dispatcher.StartTimer(TimeSpan.FromMilliseconds(400), () =>
        {
            if (_stop.IsCancellationRequested) return false;
            _ = AttachAsync();
            return true;
        });
    }

    private async Task AttachAsync()
    {
        if (_analysis is not { } analysis) return;
        // Tela girada: os quadros passam a vir com outro giro.
        if (Platform.CurrentActivity?.WindowManager?.DefaultDisplay is { } display && analysis.TargetRotation != (int)display.Rotation)
            analysis.TargetRotation = (int)display.Rotation;
        await CameraDevice.AttachAsync(_view, analysis, () => !_stop.IsCancellationRequested);
    }

    public void Dispose()
    {
        if (_stop.IsCancellationRequested) return;
        _stop.Cancel();
        _analysis?.ClearAnalyzer();
        if (_analysis is { } analysis) _ = CameraDevice.DetachAsync(analysis);
        _thread?.Shutdown();
    }

    private sealed class Analyzer(Action<LumaFrame> onFrame) : Java.Lang.Object, ImageAnalysis.IAnalyzer
    {
        public void Analyze(IImageProxy image)
        {
            try
            {
                // O primeiro plano do YUV já é o brilho. As linhas podem vir com sobra no fim.
                if (image.GetPlanes() is not [{ Buffer: { } buffer } plane, ..]) return;
                var address = buffer.GetDirectBufferAddress();
                var pixels = new byte[image.Width * image.Height];
                for (var y = 0; y < image.Height; y++)
                    System.Runtime.InteropServices.Marshal.Copy(address + y * plane.RowStride, pixels, y * image.Width, image.Width);
                onFrame(new LumaFrame(pixels, image.Width, image.Height).Rotate(image.ImageInfo?.RotationDegrees ?? 0));
            }
            finally
            {
                image.Close(); // sem fechar, a CameraX não manda o próximo
            }
        }
    }
#else
    private async void Start()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var photo = await _view.CaptureImage(_stop.Token);
                await Task.Run(() =>
                {
                    using var data = SkiaSharp.SKData.Create(photo);
                    if (data is not null) _onFrame(CodeImage.Load(data, _detailed ? 1920 : 1280));
                }, _stop.Token);
                await Task.Delay(120, _stop.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception)
            {
                await Task.Delay(400); // a câmera ainda está ligando, ou um quadro falhou: o próximo resolve
            }
        }
    }

    public void Dispose() => _stop.Cancel();
#endif
}
// /snippet:control.codewatcher

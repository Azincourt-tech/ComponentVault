using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.autoretry
/// <summary>
/// Tenta de novo sozinho, esperando cada vez mais: 5, 10, 20, 40 e depois 60 segundos. Insistir no mesmo
/// ritmo gasta bateria e derruba de vez um servidor que está voltando.
/// </summary>
public partial class AutoRetry(Func<CancellationToken, Task<bool>> attempt, TimeProvider clock) : ObservableObject
{
    private TaskCompletionSource _now = new();

    /// <summary>Quantos segundos faltam para a próxima tentativa.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message))]
    public partial int Seconds { get; private set; }

    /// <summary>A espera inteira desta vez, para desenhar quanto já passou.</summary>
    [ObservableProperty]
    public partial int Total { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message))]
    public partial bool IsTrying { get; private set; }

    public string Message => IsTrying ? "Tentando agora…" : Seconds == 1 ? "Nova tentativa em 1 segundo" : $"Nova tentativa em {Seconds} segundos";

    public static int WaitFor(int turn) => turn >= 4 ? 60 : 5 << turn;

    /// <summary>Repete até dar certo ou até cancelar.</summary>
    public async Task RunAsync(CancellationToken token)
    {
        for (var turn = 0; !token.IsCancellationRequested; turn++)
        {
            _now = new TaskCompletionSource();
            Total = WaitFor(turn);
            for (Seconds = Total; Seconds > 0 && !_now.Task.IsCompleted; Seconds--)
                await Task.WhenAny(_now.Task, Task.Delay(TimeSpan.FromSeconds(1), clock, token));
            if (token.IsCancellationRequested) return;

            IsTrying = true;
            try
            {
                if (await attempt(token)) return;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
            finally { IsTrying = false; }
        }
    }

    /// <summary>Não espera o resto: a pessoa tocou no botão, ou a rede voltou.</summary>
    [RelayCommand]
    public void TryNow() => _now.TrySetResult();
}
// /snippet:control.autoretry

using Java.Interop;

namespace ComponentVault.App;

/// <summary>
/// Recolhe o que as telas fechadas deixaram na memória. Nada fica preso a elas, mas cada tela vive metade no .NET e metade no
/// Android, e o .NET só vê a metade dele, que é pequena: a coleta automática demorava a vir e soltava pouco. Quem abria
/// muitos componentes em seguida chegava a centenas de MB.
/// A coleta espera a pessoa parar de tocar na tela e só acontece quando há bastante para soltar.
/// </summary>
internal static class MemoryCare
{
    // Referências novas do .NET para o Android: umas quatro telas. Medido no Release: com 1.500, a coleta vinha a cada tela; com
    // 8.000, a pausa passava de 250 ms.
    public static int Enough = 4000;
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(900);

    private static int s_kept; // referências que sobraram da última vez
    private static long s_touchedAt;
    private static bool s_waiting;

    /// <summary>A pessoa está com o dedo na tela, ou acabou de tirar.</summary>
    public static void Touched() => s_touchedAt = Environment.TickCount64;

    /// <summary>Uma tela ou um exemplo acabou de dar lugar a outro.</summary>
    public static async void Tidy()
    {
        if (s_waiting) return;
        s_waiting = true;
        try
        {
            var since = Environment.TickCount64;
            TimeSpan left;
            while ((left = Quiet - TimeSpan.FromMilliseconds(Environment.TickCount64 - Math.Max(since, s_touchedAt))) > TimeSpan.Zero) await Task.Delay(left);

            if (s_kept == 0) s_kept = References; // a primeira tela: o que há agora é do próprio app
            if (References - s_kept < Enough) return;
#if DEBUG || MEMORY_PROBE
            var (before, clock) = (References, System.Diagnostics.Stopwatch.StartNew());
            var stall = WatchStallAsync(clock);
#endif
            // Fora da thread da tela: nela, a espera pelo Android seguraria os quadros.
            await Task.Run(static () =>
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            });
#if DEBUG || MEMORY_PROBE
            clock.Stop();
            Android.Util.Log.Info("CVLEAK", $"coleta {clock.ElapsedMilliseconds}ms, tela parada {await stall}ms, referências {before} > {References}");
#endif
            s_kept = References;
        }
        finally
        {
            s_waiting = false;
        }
    }

    private static int References => JniEnvironment.Runtime.GlobalReferenceCount;

#if DEBUG || MEMORY_PROBE
    // O maior intervalo em que a thread da tela não respondeu durante a coleta.
    private static async Task<long> WatchStallAsync(System.Diagnostics.Stopwatch clock)
    {
        long last = clock.ElapsedMilliseconds, longest = 0;
        while (clock.IsRunning)
        {
            await Task.Delay(1);
            longest = Math.Max(longest, clock.ElapsedMilliseconds - last);
            last = clock.ElapsedMilliseconds;
        }
        return longest;
    }
#endif
}

using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.eartrouble
/// <summary>Por que não deu para ouvir. Cada motivo tem a própria frase e a própria saída.</summary>
public enum EarTrouble { None, NothingHeard, NotUnderstood, MicrophoneDenied, NoNetwork, NoService, LanguageMissing, OnlineSpeechOff, Busy, Unknown }

/// <summary>O que o botão do aviso faz.</summary>
public enum EarRemedy { None, TryAgain, AppSettings, SpeechSettings }

public sealed record EarAdvice(string Title, string Text, string? Button, EarRemedy Remedy);

public static class EarTroubles
{
    /// <summary>
    /// O Toolkit entrega o erro do motor como texto ("Failure in speech engine - NoMatch"), e o Android e o Windows
    /// têm nomes diferentes para a mesma coisa. Aqui eles viram um motivo só.
    /// </summary>
    public static EarTrouble From(Exception? error)
    {
        for (var inner = error; inner is not null; inner = inner.InnerException)
        {
            var known = inner switch
            {
                OperationCanceledException => EarTrouble.None,
                NotSupportedException => EarTrouble.LanguageMissing,
                // No Windows, o texto do erro vem no idioma do sistema; o código, não.
                _ when (uint)inner.HResult == 0x80045509 => EarTrouble.OnlineSpeechOff,
                _ when (uint)inner.HResult is 0x800455BC or 0x800455A0 => EarTrouble.LanguageMissing,
                _ when inner.GetType().Name == "FeatureNotSupportedException" => EarTrouble.NoService,
                _ => FromText(inner.Message),
            };
            if (known != EarTrouble.Unknown) return known;
        }

        return error is null ? EarTrouble.None : EarTrouble.Unknown;
    }

    public static EarTrouble FromText(string message)
    {
        bool Has(string part) => message.Contains(part, StringComparison.OrdinalIgnoreCase);
        // Do mais específico para o mais geral: "NetworkTimeout" é rede, e "SpeechTimeout" é silêncio.
        if (Has("Online Speech Recognition") || Has("privacy policy") || Has("privacy settings")) return EarTrouble.OnlineSpeechOff;
        if (Has("InsufficientPermissions") || Has("MicrophoneUnavailable") || Has("permission")) return EarTrouble.MicrophoneDenied;
        if (Has("Network") || Has("Server")) return EarTrouble.NoNetwork;
        if (Has("Language") || Has("Culture") || Has("Grammar") || Has("recognizer of the required")) return EarTrouble.LanguageMissing;
        if (Has("NoMatch") || Has("AudioQuality")) return EarTrouble.NotUnderstood;
        if (Has("Timeout") || Has("PauseLimit")) return EarTrouble.NothingHeard;
        if (Has("Busy") || Has("TooManyRequests")) return EarTrouble.Busy;
        return EarTrouble.Unknown;
    }

    public static EarAdvice? Explain(EarTrouble trouble) => trouble switch
    {
        EarTrouble.None => null,
        EarTrouble.NothingHeard => new("Não ouvi nada", TapWord.Say("Fale perto do microfone, logo depois de tocar nele."), "Tentar de novo", EarRemedy.TryAgain),
        EarTrouble.NotUnderstood => new("Não entendi", "Tente uma frase curta, num lugar com menos barulho.", "Tentar de novo", EarRemedy.TryAgain),
        EarTrouble.MicrophoneDenied => new("Microfone bloqueado", "Para falar, libere o microfone para este app nas configurações.", "Abrir configurações", EarRemedy.AppSettings),
        EarTrouble.NoNetwork => new("Sem conexão", "A fala é entendida pela internet. Confira a rede ou digite.", "Tentar de novo", EarRemedy.TryAgain),
        EarTrouble.NoService => new("Sem reconhecimento de fala", "Este aparelho não tem um serviço de fala que o app possa usar. Dá para digitar.", null, EarRemedy.None),
        EarTrouble.LanguageMissing => new("Idioma não instalado", "Este idioma de fala não está no aparelho. Instale-o nas configurações ou escolha outro.", "Abrir configurações", EarRemedy.SpeechSettings),
        EarTrouble.OnlineSpeechOff => new("Fala online desligada", "Ligue o reconhecimento de fala online nas configurações de privacidade do Windows.", "Abrir configurações", EarRemedy.SpeechSettings),
        EarTrouble.Busy => new("Microfone ocupado", "O serviço de fala ainda está terminando. Espere um instante.", "Tentar de novo", EarRemedy.TryAgain),
        _ => new("Não deu para ouvir", "O serviço de fala parou sem dizer o motivo.", "Tentar de novo", EarRemedy.TryAgain),
    };
}
// /snippet:control.eartrouble

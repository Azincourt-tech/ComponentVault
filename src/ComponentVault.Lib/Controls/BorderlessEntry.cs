namespace ComponentVault.Lib.Controls;

// Controles nativos sem o adorno da plataforma (sublinhado no Android, caixa no Windows).
// A moldura vem de quem os envolve (VaultTextField, FieldFrame). O handler é ajustado em
// UseVaultDesignSystem e só atinge estes tipos, nunca o Entry/Picker comum.

public class BorderlessEntry : Entry
{
#if ANDROID
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        // O aviso chega antes de o MAUI aplicar as propriedades, e a tecla de ação apagaria a marca.
        if (Handler is not null) Dispatcher.Dispatch(StayInPlace);
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(ReturnType) && Handler is not null) Dispatcher.Dispatch(StayInPlace);
    }

    // Com o celular deitado, o Android troca a tela por um editor dele, que esconde o rótulo, o erro e a
    // máscara. Aqui o campo fica à vista. No mapeamento do handler não dá: o do MAUI entra depois e o substitui.
    private void StayInPlace()
    {
        const Android.Views.InputMethods.ImeFlags inPlace = Android.Views.InputMethods.ImeFlags.NoFullscreen | Android.Views.InputMethods.ImeFlags.NoExtractUi;
        if (Handler?.PlatformView is Android.Widget.TextView native) native.ImeOptions |= (Android.Views.InputMethods.ImeAction)(int)inPlace;
    }
#endif
}

public class BorderlessEditor : Editor
{
}

public class BorderlessPicker : Picker
{
}

public class BorderlessDatePicker : DatePicker
{
}

public class BorderlessTimePicker : TimePicker
{
}

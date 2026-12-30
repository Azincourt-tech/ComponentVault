namespace ComponentVault.Core.Services.Credits;

/// <summary>Onde o crédito aparece na tela Sobre.</summary>
public enum CreditGroup { Components, Foundation, Look, Media }

/// <summary>
/// Um trabalho de terceiros que vai dentro do app: quem fez, sob que licença e o texto dela, que quase toda
/// licença pede que acompanhe o programa.
/// </summary>
public sealed record Credit(string Id, string Name, string Use, string License, string Copyright, string Url, CreditGroup Group)
{
    /// <summary>Nome do texto em Resources/Licenses; nulo quando a licença só pede a indicação.</summary>
    public string? TextName { get; init; }

    /// <summary>A linha inteira para o leitor de tela.</summary>
    public string SpokenName => $"{Name}. {Use.TrimEnd('.')}. Licença {License}";

    /// <summary>O que é preciso saber além da licença.</summary>
    public string? Note { get; init; }

    /// <summary>Pacotes NuGet que este crédito cobre. Um teste garante que todo pacote do projeto está em algum.</summary>
    public IReadOnlyList<string> Packages { get; init; } = [];
}

/// <summary>Conferido na fonte (repositório ou pacote) em 29/12/2026.</summary>
public static class CreditList
{
    private const string Mit = "MIT";
    private const string Apache = "Apache 2.0";
    private const string Microsoft = "Copyright (c) .NET Foundation and Contributors";

    /// <summary>O próprio Component Gallery.</summary>
    public static Credit App { get; } = new("app", "Component Gallery", "Este app", Mit,
        "Copyright (c) 2026 Willian da Silva Almeida", "https://github.com/Azincourt-tech/ComponentVault", CreditGroup.Components) { TextName = "mit" };

    public static IReadOnlyList<Credit> All { get; } =
    [
        // Bibliotecas que aparecem como nível de algum componente
        new("syncfusion", "Syncfusion Toolkit", "Níveis de biblioteca em mais de vinte componentes", Mit,
            "Copyright (c) 2024-2025 Syncfusion Inc.\nAll rights reserved.", "https://github.com/syncfusion/maui-toolkit", CreditGroup.Components)
            { TextName = "mit", Note = "É o toolkit aberto da Syncfusion, e não a linha paga.", Packages = ["Syncfusion.Maui.Toolkit"] },
        new("uraniumui", "UraniumUI", "Campos, abas, formulário e botões no estilo Material", Apache,
            "Enis Necipoglu", "https://github.com/enisn/UraniumUI", CreditGroup.Components)
            { TextName = "apache-2.0", Packages = ["UraniumUI.Material"] },
        new("inputkit", "InputKit e Plainer", "Bases que a UraniumUI usa nos campos", Mit,
            "Copyright (c) 2018 Enis Necipoglu\nCopyright 2022 enisn (Plainer)", "https://github.com/enisn/Xamarin.Forms.InputKit", CreditGroup.Components) { TextName = "mit" },
        new("maui-toolkit", "MAUI Community Toolkit", "Popup, toast, vídeo, áudio, câmera e fala para texto", Mit,
            Microsoft, "https://github.com/CommunityToolkit/Maui", CreditGroup.Components)
            { TextName = "mit", Packages = ["CommunityToolkit.Maui", "CommunityToolkit.Maui.MediaElement", "CommunityToolkit.Maui.Camera"] },
        new("livecharts", "LiveCharts2", "Gráficos", Mit,
            "Copyright (c) 2021 Alberto Rodriguez Orozco", "https://github.com/beto-rodriguez/LiveCharts2", CreditGroup.Components)
            { TextName = "mit", Packages = ["LiveChartsCore.SkiaSharpView.Maui"] },
        new("microcharts", "Microcharts", "Minigráficos", Mit,
            "Copyright (c) 2017 Aloïs Deniel", "https://github.com/microcharts-dotnet/Microcharts", CreditGroup.Components)
            { TextName = "mit", Packages = ["Microcharts.Maui"] },
        new("sharpnado", "Sharpnado.Tabs", "Abas e controle segmentado", Mit,
            "Copyright (c) 2020 Jean-Marie Alfonsi", "https://github.com/roubachof/Sharpnado.Tabs", CreditGroup.Components)
            { TextName = "mit", Packages = ["Sharpnado.Tabs.Maui"] },
        new("calendar", "Plugin.Maui.Calendar", "Agenda com eventos", Mit,
            "Copyright (c) 2023 Yuriy Holembyovskyy", "https://github.com/yurkinh/Plugin.Maui.Calendar", CreditGroup.Components)
            { TextName = "mit", Packages = ["Plugin.Maui.Calendar"] },
        new("zxing", "ZXing.Net", "Leitura e criação de códigos", Apache,
            "Michael Jahn e autores do ZXing", "https://github.com/micjahn/ZXing.Net", CreditGroup.Components)
            { TextName = "apache-2.0", Packages = ["ZXing.Net"] },
        new("zxing-maui", "ZXing.Net.Maui", "Câmera que lê códigos", Mit,
            "Copyright (c) 2021 Jonathan Dick", "https://github.com/Redth/ZXing.Net.Maui", CreditGroup.Components)
            { TextName = "mit", Packages = ["ZXing.Net.Maui.Controls"] },
        new("markdig", "Markdig", "Markdown no leitor de documentos", "BSD 2-Clause",
            "Copyright (c) 2016-2026, Alexandre Mutel", "https://github.com/xoofx/markdig", CreditGroup.Components)
            { TextName = "bsd-2-clause", Packages = ["Markdig"] },
        new("pdfsharp", "PDFsharp", "Cópia de PDF com marca d'água", Mit,
            "Copyright (c) 2001-2026 empira Software GmbH, Troisdorf (Cologne Area), Germany", "https://github.com/empira/PDFsharp", CreditGroup.Components)
            { TextName = "mit", Note = "Versão 6.2.4, sob a licença MIT. As versões novas são AGPL e não estão no app.", Packages = ["PDFsharp"] },

        // O que sustenta o app
        new("maui", ".NET e .NET MAUI", "A base do app", Mit,
            Microsoft, "https://github.com/dotnet/maui", CreditGroup.Foundation)
            { TextName = "mit", Packages = ["Microsoft.Maui.Controls", "Microsoft.Extensions.Logging.Debug", "System.Security.Cryptography.Pkcs"] },
        new("mvvm", "MVVM Toolkit", "Ligação entre as telas e os dados", Mit,
            Microsoft, "https://github.com/CommunityToolkit/dotnet", CreditGroup.Foundation) { TextName = "mit", Packages = ["CommunityToolkit.Mvvm"] },
        new("skiasharp", "SkiaSharp e Skottie", "Desenhos, fotos e animações Lottie", Mit,
            "Copyright (c) 2015-2016 Xamarin, Inc.\nCopyright (c) 2017-2018 Microsoft Corporation.", "https://github.com/mono/SkiaSharp", CreditGroup.Foundation)
            { TextName = "mit", Packages = ["SkiaSharp.Skottie"] },
        new("skia", "Skia", "O motor de desenho dentro do SkiaSharp", "BSD 3-Clause",
            "Copyright (c) 2011 Google Inc. All rights reserved.", "https://skia.org", CreditGroup.Foundation) { TextName = "bsd-3-clause" },
        new("harfbuzz", "HarfBuzz", "Posição das letras nos desenhos", "Old MIT",
            "Google, Inc. e outros", "https://github.com/harfbuzz/harfbuzz", CreditGroup.Foundation) { TextName = "harfbuzz" },
        new("sqlite-net", "sqlite-net", "Preferências e favoritos salvos no aparelho", Mit,
            "Copyright (c) Krueger Systems, Inc.", "https://github.com/praeclarum/sqlite-net", CreditGroup.Foundation)
            { TextName = "mit", Packages = ["sqlite-net-pcl"] },
        new("sqlitepcl", "SQLitePCLRaw", "Acesso ao SQLite", Apache,
            "Copyright 2014-2025 SourceGear, LLC", "https://github.com/ericsink/SQLitePCL.raw", CreditGroup.Foundation) { TextName = "apache-2.0" },
        new("sqlite", "SQLite", "O banco de dados", "Domínio público",
            "Os autores abriram mão dos direitos", "https://sqlite.org/copyright.html", CreditGroup.Foundation),
        new("colorcode", "ColorCode", "Cores da aba Código", Mit,
            Microsoft, "https://github.com/CommunityToolkit/ColorCode-Universal", CreditGroup.Foundation) { TextName = "mit", Packages = ["ColorCode.Core"] },
        new("androidx", "AndroidX, CameraX e Media3", "Telas, câmera, vídeo e áudio no Android", Apache,
            "The Android Open Source Project", "https://github.com/androidx/androidx", CreditGroup.Foundation)
            { TextName = "apache-2.0", Note = "Só na versão Android." },
        new("google-android", "Material, Guava, Gson, Tink e Kotlin", "Apoio às bibliotecas do Android", Apache,
            "Google LLC e JetBrains s.r.o.", "https://github.com/material-components/material-components-android", CreditGroup.Foundation)
            { TextName = "apache-2.0", Note = "Só na versão Android." },
        new("glide", "Glide", "Carregamento de imagens no Android", "BSD, MIT e Apache 2.0",
            "Copyright 2014 Google, Inc. All rights reserved.", "https://github.com/bumptech/glide", CreditGroup.Foundation)
            { TextName = "glide", Note = "Só na versão Android." },
        new("windows-app-sdk", "Windows App SDK e Win2D", "Janelas e controles no Windows", "Termos da Microsoft",
            "© Microsoft Corporation. All rights reserved.", "https://github.com/microsoft/WindowsAppSDK", CreditGroup.Foundation)
            { Note = "Só na versão Windows. Não é código aberto na forma distribuída: vale a licença de software da Microsoft." },
        new("webview2", "WebView2", "Páginas da web no Windows", "BSD 3-Clause",
            "Copyright (C) Microsoft Corporation. All rights reserved.", "https://aka.ms/webview2", CreditGroup.Foundation)
            { TextName = "webview2", Note = "Só na versão Windows." },

        // Letras e ícones
        new("jakarta", "Plus Jakarta Sans", "A fonte do app", "SIL OFL 1.1",
            "Copyright 2020 The Plus Jakarta Sans Project Authors (https://github.com/tokotype/PlusJakartaSans)", "https://github.com/tokotype/PlusJakartaSans", CreditGroup.Look)
            { TextName = "ofl-1.1", Note = "Com o espaço entre as palavras alargado para este app." },
        new("jetbrains-mono", "JetBrains Mono", "A fonte dos códigos e dos números", "SIL OFL 1.1",
            "Copyright 2020 The JetBrains Mono Project Authors (https://github.com/JetBrains/JetBrainsMono)", "https://github.com/JetBrains/JetBrainsMono", CreditGroup.Look)
            { TextName = "ofl-1.1" },
        new("fluent-icons", "Fluent System Icons", "O desenho dos ícones", Mit,
            "Copyright (c) 2020 Microsoft Corporation", "https://github.com/microsoft/fluentui-system-icons", CreditGroup.Look) { TextName = "mit" },
        new("mauiicons", "MauiIcons", "Os ícones dentro do MAUI", Mit,
            "Copyright (c) 2022 AathifMahir", "https://github.com/AathifMahir/MauiIcons", CreditGroup.Look)
            { TextName = "mit", Packages = ["AathifMahir.Maui.MauiIcons.Fluent"] },

        // Mídia
        new("big-buck-bunny", "Big Buck Bunny", "O clipe do player de vídeo", "CC BY 3.0",
            "© 2008, Blender Foundation | www.bigbuckbunny.org", "https://peach.blender.org", CreditGroup.Media)
            { Note = "O app usa um trecho do filme, sem som. A licença Creative Commons Atribuição 3.0 permite usar e adaptar, com crédito aos autores: creativecommons.org/licenses/by/3.0" },
    ];

    public static Credit? Find(string id) => id == App.Id ? App : All.FirstOrDefault(c => c.Id == id);

    /// <summary>O texto da licença, com o nome dos autores no lugar.</summary>
    public static string? TextOf(Credit credit)
    {
        if (credit.TextName is not { } name) return null;

        using var stream = typeof(CreditList).Assembly.GetManifestResourceStream($"licenses/{name}.txt")
            ?? throw new InvalidOperationException($"Falta o texto da licença {name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").Replace("{copyright}", credit.Copyright).Trim();
    }
}

<#
Fotografa telas do app no Windows sem trazer a janela para a frente. Precisa do build de Debug, que é o que aceita o link.

  ./tools/fotografar-windows.ps1 -Telas 'Light|component?id=switch', 'Dark|about'
  ./tools/fotografar-windows.ps1 -Telas 'Glass|component?id=card&variant=card.custom&tab=docs' -Tamanho 390x844

Cada tela é "tema|rota". As fotos saem numeradas em -Pasta. Usa o banco de dados do app instalado nesta conta do Windows: o que
for aberto conta como visto.
#>
param(
    [Parameter(Mandatory)][string[]]$Telas,
    [string]$Pasta = (Join-Path $env:TEMP 'component-gallery-fotos'),
    [string]$Tamanho = '1463x1015',
    [string]$Exe = (Join-Path $PSScriptRoot '../src/ComponentVault.App/bin/Debug/net10.0-windows10.0.19041.0/win-x64/ComponentVault.App.exe')
)
$ErrorActionPreference = 'Stop'
$Telas = @($Telas -split ',') # com pwsh -File, a lista chega como um texto só
if ($Telas -match 'present=true') { throw 'O Apresentar vai para tela cheia, por cima do que a pessoa estiver fazendo. Fotografe-o no Android.' }
if (-not (Test-Path $Exe)) { throw "Não achei $Exe. Compile o Debug do Windows antes." }

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Janela {
    public struct Area { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Area a);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int w, int t, uint f);
}
'@
[void][Janela]::SetProcessDPIAware()

New-Item -ItemType Directory -Force $Pasta | Out-Null
Get-ChildItem $Pasta -Filter '*.png' | Remove-Item # foto antiga no lugar de uma tela que caiu parece que nada mudou
$link = Join-Path $Pasta 'link.txt'
Set-Content $link '' -NoNewline
Remove-Item "$link.pronto" -ErrorAction SilentlyContinue
$env:COMPONENTVAULT_LINK = $link
$env:COMPONENTVAULT_SIZE = $Tamanho
$env:COMPONENTVAULT_THEME = $Telas[0].Split('|')[0]

$app = Start-Process $Exe -PassThru -WindowStyle Minimized
try {
    for ($i = 0; $i -lt 100 -and $app.MainWindowHandle -eq 0 -and -not $app.HasExited; $i++) { Start-Sleep -Milliseconds 300; $app.Refresh() }
    Start-Sleep 6 # a abertura troca a janela
    $app.Refresh()
    $janela = $app.MainWindowHandle
    [void][Janela]::SetWindowPos($janela, [IntPtr]1, 0, 0, 0, 0, 0x13) # atrás de todas, sem mudar o foco

    $n = 0
    foreach ($tela in $Telas) {
        $n++
        [IO.File]::WriteAllText($link, $tela)
        for ($i = 0; $i -lt 120 -and -not $app.HasExited; $i++) {
            Start-Sleep -Milliseconds 150
            if ((Test-Path "$link.pronto") -and (Get-Content "$link.pronto" -Raw) -like "$tela*") { break }
        }
        if ($app.HasExited) { "CAIU em $tela (veja %LOCALAPPDATA%\Component Gallery\crash.log)"; break }
        if ($i -ge 120) { "NÃO ABRIU $tela"; continue }
        Start-Sleep -Milliseconds 700 # o fim das animações

        $a = New-Object Janela+Area
        [void][Janela]::GetWindowRect($janela, [ref]$a)
        $foto = [Drawing.Bitmap]::new($a.R - $a.L, $a.B - $a.T)
        $g = [Drawing.Graphics]::FromImage($foto)
        $dc = $g.GetHdc()
        [void][Janela]::PrintWindow($janela, $dc, 2)
        $g.ReleaseHdc($dc); $g.Dispose()
        $nome = '{0:00}-{1}.png' -f $n, ($tela -replace '[^\w.=-]+', '_')
        $foto.Save((Join-Path $Pasta $nome)); $foto.Dispose()
        Join-Path $Pasta $nome
    }
}
finally {
    if (-not $app.HasExited) { Stop-Process -Id $app.Id }
    Remove-Item Env:COMPONENTVAULT_LINK, Env:COMPONENTVAULT_SIZE, Env:COMPONENTVAULT_THEME
}

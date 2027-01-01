# AGENTS.md

Contexto para quem (pessoa ou agente de IA) for continuar este trabalho em outra máquina. Leia isto, o [README.md](README.md) e o [ROADMAP.md](ROADMAP.md) antes de mexer no código.

## O projeto

O **Component Gallery** é uma vitrine de componentes .NET MAUI (.NET 10) para Android e Windows. ComponentVault é o nome antigo: continua no repositório, nos projetos, nos namespaces, nas variáveis `COMPONENTVAULT_*` e no identificador do app, e não deve aparecer em nada que a pessoa leia. O nome não leva ".NET MAUI" por causa das regras de marca da Microsoft e do limite de 30 caracteres da loja. Embaixo do ícone do Android aparece "Components" (`Label` na `MainActivity`), porque o nome inteiro era cortado. Cada componente aparece em até quatro níveis:

1. **Base MAUI**: o controle cru.
2. **Estilizado**: o mesmo controle levado ao limite com os tokens.
3. **Custom**: desenhado à mão.
4. **Biblioteca**: feito com libs gratuitas do ecossistema.

O objetivo do dono é um app que chame atenção e dê vontade de explorar. A direção pedida é "ousada", com animações e transições, longe de interface genérica com cara de IA.

Os documentos de origem (PRD v2 e o design system inicial em HTML) ficaram fora do repositório, na máquina original. O README e o ROADMAP já trazem o que importa deles.

## Continuar em outra máquina

1. **Clone a `develop`:** `git clone -b develop https://github.com/Azincourt-tech/ComponentVault.git`. A `main` só tem o commit inicial, sem código nem guias.
2. **Autor dos commits, antes do primeiro:** o Git daquela máquina pode estar com outro e-mail. Copie o dos commits existentes:

   ```powershell
   git config --local user.name "$(git log -1 --format=%an)"
   git config --local user.email "$(git log -1 --format=%ae)"
   ```

3. **Instale o que está em "Ambiente"** e rode os testes. Em 31/12/2026 eram 767, todos passando. Se algum falhar num clone novo, o problema é da máquina.
4. **Rode o app** uma vez no Windows e uma no emulador, antes de mudar qualquer coisa.
5. **Continue pelo primeiro item da seção 1 do [ROADMAP.md](ROADMAP.md).** A ordem é do dono.

**Não vêm no clone:** a skill `better-portuguese` (veja "Skills do projeto") e o emulador. Os favoritos e os vistos do app ficam em cada máquina. Ainda não existe chave de assinatura, então não há segredo para copiar.

**Release do Windows:** na primeira máquina, desde 29/12/2026, o antivírus não deixa gravar a `ComponentVault.App.dll` na pasta `obj\Release`. Lá, use o Debug, e deixe o Release com o CI. Não contorne o bloqueio. Em outra máquina ele pode não existir: teste.

## Como trabalhar com o dono

- **Tudo o que ele lê vai em português do Brasil,** inclusive os avisos curtos no meio do trabalho.
- **Commit e envio, só quando ele pedir.** Release, publicação e qualquer coisa paga, também.
- **Mudança de visual ou de cor:** mostre uma imagem de antes e depois, e espere a escolha dele. Correção de defeito não precisa.
- **Um assunto por vez.** Ao terminar, diga o que mudou, o que foi conferido e o que não foi.
- **O computador está em uso durante os testes:** não traga janela para a frente, não abra o Apresentar no Windows, que vai para tela cheia, e não ligue a webcam. Feche só o que você abriu.
- **Extrair o máximo de cada componente** é um pedido permanente (veja "Design system").
- **Nenhum e-mail em arquivo do repositório,** que é público. O `[E-MAIL DE CONTATO]` da política fica como está até ele publicar.

## Ambiente

- SDK .NET 10 (10.0.302 ou mais novo, ver `global.json`) com os workloads do MAUI. O Visual Studio, com "Desenvolvimento .NET Multiplataforma", instala tudo, inclusive o Android SDK. Com outro editor, como o Rider, instale pela linha de comando, na pasta do repositório:

  ```powershell
  dotnet workload install maui-windows maui-android
  ```

  ```powershell
  dotnet build src/ComponentVault.App -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=$env:LOCALAPPDATA\Android\Sdk" "-p:JavaSdkDirectory=$env:LOCALAPPDATA\Android\jdk" -p:AcceptAndroidSdkLicenses=True
  ```

  O segundo comando baixa o Android SDK e o Java que o projeto pede. Em 31/12/2026, numa máquina que já tinha o SDK, ele trouxe o Java 17, e o build do Android passou. Emulador e imagem do sistema ficam de fora.
- Pacotes centralizados em `Directory.Packages.props` (Central Package Management). Para atualizar uma versão, mude lá, não no `.csproj`.
- Os testes usam o Microsoft.Testing.Platform (configurado no `global.json`):

```powershell
dotnet test --project tests/ComponentVault.Tests
dotnet build src/ComponentVault.App -c Release -f net10.0-windows10.0.19041.0
dotnet build src/ComponentVault.App -f net10.0-windows10.0.19041.0 -t:Run
```

- **Android:** roda no emulador desde 17/12/2026 (Pixel 7, API 36, 3 GB de RAM e 4 núcleos; a máquina de desenvolvimento é um i5 de 4 núcleos, então nada mais pesado que isso). Imagem `system-images;android-36;google_apis_playstore;x86_64`, 6 GB de armazenamento e gráficos em `host`. O `adb` e o `emulator` ficam em `platform-tools` e `emulator`, dentro do Android SDK, e podem não estar no PATH.
  - Debug, só o emulador: `dotnet build src/ComponentVault.App -f net10.0-android -r android-x64 -t:Install` (3 a 4 min na primeira vez, menos de 1 min depois).
  - Release para medir desempenho: `-c Release -r android-x64` (uns 6 min, com AOT de todo o código; veja `AndroidEnableProfiledAot` no `.csproj` do App). Sem o `-r`, gera as 4 arquiteturas e leva bem mais. Mais de 10 min passa do limite de comando em primeiro plano: rode em segundo plano.
  - O Debug abre em 13 a 18 s no emulador; o Release, em cerca de 2,2 s (`adb shell am start -W`, linha `TotalTime`). Meça desempenho sempre no Release.
  - Com o Visual Studio aberto desde antes de instalar os workloads, ele sobrescreve o `obj` do App e o build da linha de comando falha sem achar os tipos do MAUI. Feche e abra o Visual Studio.
- Antes de recompilar o app Windows, feche-o (`Get-Process ComponentVault.App | Stop-Process`). Com ele aberto, o build falha por arquivo em uso.

## Versão

Fica só em `AppVersion`, no `Directory.Build.props`, no formato `maior.menor.correção`. O código que o Android compara (`ApplicationVersion`) sai dela: 0.1.0 vira 100, e 1.2.3 vira 10203. Suba a versão a cada Release, senão o Android recusa a atualização.

**Identificador do app:** `tech.azincourt.componentvault`, mantido pelo dono em 29/12/2026. Não troque: outro identificador é outro app no aparelho de quem já instalou, e na Play Store ele não muda mais. Não depende do e-mail da conta da loja.

## Release

`.github/workflows/release.yml`: uma tag `vX.Y.Z`, igual à `AppVersion`, roda os testes, gera os dois APKs (arm64 e x64) e o zip do Windows, e deixa um Release em **rascunho**, que o dono publica. O texto fica em `.github/release-notes.md`.

- **A cada versão, reescreva a seção "O que mudou na X.Y.Z"** do `release-notes.md`, uma frase por item: o app a mostra a quem vai atualizar. O teste falha enquanto o título não tiver a `AppVersion`.
- **Ensaio:** mudar o próprio `release.yml` na `develop` gera os arquivos sem criar Release, assinados com uma chave de teste. Eles ficam 7 dias na página da execução.
- **Os nomes dos arquivos não levam a versão,** para o link `releases/latest/download/<arquivo>` não mudar.
- **Zip do Windows:** use `-p:RuntimeIdentifierOverride=win-x64`, e não `-r win-x64`, que tenta restaurar também o Android e falha. Leva o .NET e o Windows App SDK.
- **O `.exe` e o `.pri` são renomeados juntos** para "Component Gallery": o Windows procura os recursos pelo nome do programa, e só com o `.exe` renomeado o app cai ao abrir (`0xC000027B`).

## Atualização pelo próprio app

A `UpdateViewModel` (Core) conduz tudo, do aviso à instalação, e vive o app inteiro: o Início mostra o aviso, e a tela Sobre, o resto. O `UpdateFeed` fala com a API de Releases, o `UpdateDownload` baixa e confere, e o `IUpdateInstaller` é a parte de cada sistema.

- **Consulta:** no máximo uma por dia, 4 s depois da primeira tela, e calada quando falha. A resposta fica guardada, para o aviso não depender da internet na abertura seguinte. O GitHub aceita 60 consultas por hora de cada rede.
- **Nada acontece sem a pessoa mandar:** baixar e instalar são dois toques.
- **O arquivo se chama `.part` até o SHA-256 bater** com o `SHA256SUMS.txt`. O que tem o nome final está sempre conferido.
- **Android:** quem instala é a tela do sistema, aberta com `ACTION_VIEW` numa tarefa própria. Ela libera a origem na primeira vez, recusa outra assinatura, apaga caches se faltar espaço (até o próprio APK: o app baixa de novo) e oferece abrir no fim. Num app que o Google ainda não conhece, o Play Protect pede para enviar o arquivo antes. A permissão `REQUEST_INSTALL_PACKAGES` está no `AndroidUpdateInstaller.cs`, e não no manifesto.
- **Windows:** o app avisa, mostra os passos e abre a página do Release. O auxiliar que trocava os arquivos e reabria o app foi feito e retirado em 29/12/2026: no primeiro build de Release com ele, a `ComponentVault.App.dll` sumiu do `obj`, e nada mais pôde ser gravado com aquele nome, ao que tudo indica por ação do antivírus. Quem baixasse o app correria o mesmo risco. Não refaça sem um certificado.
- **Play Store:** gere com `-p:StoreBuild=true`, sem a consulta, a seção e a permissão.
- **Testar sem um Release:** `-p:TestUpdateFeed=http://localhost:4180/latest` (no emulador, `10.0.2.2`) aponta para um servidor local que imita a API, e `-p:AppVersion=0.2.0` gera a versão nova. Esse endereço não existe no app publicado.
  - Para repetir a consulta do dia, adiante o relógio do emulador: `adb shell cmd alarm set-time <ms>`, com `settings put global auto_time 0` antes e `1` no fim.
  - Um servidor em Node fecha a conexão 5 s depois de mandar tudo, e o emulador perde o fim do arquivo: aumente o `keepAliveTimeout`.

## Git

- Trabalhe na branch `develop`. A `main` só tem o commit inicial.
- **As duas são protegidas no GitHub** desde 31/12/2026 (regra "Proteger main e develop"): não podem ser apagadas nem ter o histórico reescrito, então `git push --force` é recusado. Corrija mensagem ou commit antes de enviar; depois, só com um commit novo.
- **As tags `v*` também:** depois de enviada, uma tag não se move nem se apaga (regra "Proteger as tags de Release"). Confira a `AppVersion` antes de criar a tag. Se for preciso refazer, o dono desliga a regra por um momento, em Settings, Rules.
- **O CI só aceita ações do próprio GitHub** (`actions/...`), e o de quem é de fora espera a aprovação do dono.
- **Identidade dos commits:** autor "Willian Almeida", com o mesmo e-mail pessoal dos commits existentes (`git log -1 --format='%an <%ae>'`). Configure com `git config --local user.name` e `user.email` antes do primeiro commit. Nunca use o e-mail corporativo.
- Mensagens de commit em pt-BR. **Sem `Co-Authored-By` e sem citar assistente de IA.**
- Só commite quando o dono pedir.

## Arquitetura

```
src/ComponentVault.Core   net10.0 puro: modelos, serviços, ViewModels. Não referencia MAUI (ADR-006).
src/ComponentVault.Lib    design system (tokens, paletas, estilos), controles e previews.
src/ComponentVault.App    Shell, DI, páginas, serviços que dependem de MAUI.
tests/ComponentVault.Tests xUnit v3.
```

- **Injeção:** serviço, ViewModel ou página nova entra no `App/Hosting/ServiceRegistration.cs`, num dos três métodos (Core, plataforma, telas). O `MauiProgram` só os chama. As bibliotecas ficam no `MauiProgram`: o CommunityToolkit só compila com as chamadas dele na mesma cadeia do `UseMauiApp`.
- **Catálogo:** `Core/Services/Metadata/ComponentCatalog*.cs` (um arquivo parcial por categoria). Cada variante aponta para um preview (`[ShowcasePreview("id")]` em `Lib/Showcase/<Pasta>/Previews.cs`) e para snippets.
- **Snippets:** são extraídos do próprio código. A Lib embute os `.xaml`/`.cs` como recurso, e as regiões ficam entre `<!-- snippet:id -->` / `<!-- /snippet:id -->` ou `// snippet:id` / `// /snippet:id`. O `CatalogConsistencyTests` falha se um snippet ou preview citado não existir.
- **Adicionar um componente:**
  1. Crie a pasta em `Lib/Showcase/<NomeNoPlural>`. Use o plural para não colidir com o nome do tipo (ex.: `Buttons`, não `Button`).
  2. Crie as Views com os marcadores de snippet e o `Previews.cs` com os atributos. A explicação do exemplo vai num `Label` no fim, fora do snippet, com o estilo `PreviewNote`: o `PreviewHost` a tira dali, o Detalhe a mostra embaixo da moldura, e no Apresentar e no Lado a lado ela não aparece. Instrução de uso ("toque duplo amplia") não é explicação: fica junto do controle, em outro estilo.
  3. Dê nome, papel e estado ao que não é um controle pronto (veja "Encontradas no leitor de tela").
  4. Adicione a entrada no `ComponentCatalog.<Categoria>.cs`.
  5. Rode os testes.
- **Navegação:** a Home é a única raiz do Shell. O Catálogo (`catalog`), o Detalhe (`component`), o Sobre (`about`) e a Licença (`license`) são empilhados. As barras nativas do Shell ficam escondidas, e a navegação visível é a `NavDock` (`App/Controls/NavDock.cs`). Ela tem duas formas, conforme a largura:
  - **Média e expandida, só no Android** (celular deitado, tablet): cápsula no topo, com voltar, seções com nome e os 3 temas. No Windows ela fica vazia, porque quem navega é o painel lateral (veja "Painel lateral da janela").
  - **Compacta:** barra inferior em largura total, com Início, Catálogo, Sobre e Tema. Seção nova entra no `NavSection`, nas duas formas da barra, na cápsula recolhida (`MiniContent`) e no `UpdateSectionFromStack`. Tocar em Tema troca a barra pelo seletor de temas. No Detalhe, o voltar fica no topo da página. Ao rolar para baixo, a barra se recolhe numa cápsula com a seção atual.

  Página nova entra com `<controls:NavDock Grid.Row="{adaptive:OnWidth Compact=2, Default=0}" Section="..." />` num Grid `Auto,*,Auto`. No celular o conteúdo rola por baixo da barra: a barra leva `ZIndex="1"`, o conteúdo ocupa `Grid.RowSpan="{adaptive:OnWidth Compact=2, Default=1}"` com folga no fim (uns 100 px de `Padding`), e um `<controls:DockScrim Grid.Row="2" ZIndex="1" .../>` esmaece o que passa por trás (veja a Home). Dê `x:Name` aos dois e ligue a rolagem no construtor: `Dock.FoldWith(this, DockFade, ARolagem)`, com uma `ScrollView` ou `CollectionView` por aba.
- **Cabeçalho do Detalhe:** recolhe com a rolagem, em todos os componentes e nas quatro abas (`App/Controls/CollapsingHeader.cs`). Saem o ícone, o título e o resumo; ficam as abas, os níveis e, na faixa compacta, o voltar com o nome pequeno.
  - O seletor de nível fica embaixo das abas e só aparece em Preview e Código (`ShowsTiers`), onde escolhe algo. Em cima delas, ao sumir ele tirava do lugar a aba que a pessoa acabou de tocar.
  - O tamanho do ícone, do nome e dos vãos muda com o espaço, no `ApplyHeight`. No celular, o resumo sai do cabeçalho: ele já está no Catálogo e nos Docs.
  - O cabeçalho fica por cima das rolagens, e cada uma começa com um `Padding` do tamanho dele. Aba nova: ponha a rolagem no Grid sem `Grid.Row`, com `x:Name`, e passe-a ao `CollapsingHeader`.
  - O que passa por trás das abas é recortado na view nativa (`EdgeClip`), porque o fundo animado não deixa tampar com uma cor. O `Clip` do MAUI refaz a geometria a cada quadro da rolagem.
  - O `OnNavigatedTo` ignora parâmetros repetidos: o Shell os entrega de novo quando uma modal fecha por cima da página.
  - Não mova nem redimensione a própria rolagem enquanto ela rola: o toque treme.
- **Responsivo pela largura, não pelo aparelho:**
  - `Lib/Theming/Adaptive.cs` define as faixas: compacta (até 600 px), média (até 1000 px) e expandida. O App atualiza a faixa quando a janela muda de tamanho. Quem decide a compacta é a janela inteira; as outras duas saem do que sobra para a página ao lado do painel.
  - No XAML, use `{adaptive:OnWidth Compact=..., Default=...}`, que muda ao vivo. Não use `OnIdiom`.
  - No código, use `Adaptive.Current.IsCompact` e o evento `ClassChanged`. Use `DeviceInfo.Idiom` só para o que depende de toque, como o alvo de 44 px.
  - Para testar, abra a janela num tamanho com `COMPONENTVAULT_SIZE=390x844` (ou `768x1024`, `1280x800`).
- **Painel lateral da janela** (Windows, a partir de 600 px; pedido do dono em 30/12/2026): `SidePanel` e `PanelRow` (App/Controls), `SidePanelViewModel` (Core, com testes), dentro do menu do Shell (`FlyoutContent`, travado). É um só para o app inteiro, e por isso a busca e as categorias abertas ficam como estavam.
  - **Nasce só com os ícones** (64 px), e a pessoa expande no botão do alto (264 px). A escolha fica guardada. Só expande se a página ainda ficar com 600 px.
  - **Aberto** (pedido do dono em 31/12/2026): o logo fica maior e no meio do alto, com o ícone de fechar no canto, e o voltar vai para a beira da página. Os vãos são 16 entre o logo, a busca e a lista, 4 entre as linhas e 8 depois de uma categoria aberta. Fechado, os ícones ficam mais juntos e não mudam de lugar.
  - **Tudo o que se mexe ao abrir sai de um número só,** `PanelOpen`, de 0 a 1 (`FitPanel`, no `AppShell`, e `Slide`, no `SidePanel`). O painel já fica com a largura do fim, e a beira dele descobre o conteúdo. No caminho, use só deslocamento e opacidade: o que se mede de novo a cada passo faz a abertura engasgar.
  - Só com ícones, a categoria abre um menu do Windows com os componentes dela, e a busca é a do Catálogo.
  - **De um componente para outro, a página é a mesma:** o `ShellNavigationService` chama `SwitchTo`, que mantém a aba, e a `ComponentDetailViewModel` guarda por onde a pessoa passou. Volte sempre por `INavigationService.GoBackAsync()`, e não por `GoToAsync("..")`, que pularia esses passos.
  - **Barra de título:** o voltar, que só aparece quando há para onde ir, e, sem o painel, o logo (`BrandMark`), que com ele é do `SidePanel`. Só o voltar recebe clique (`PassthroughElements`): no resto, o mouse arrasta a janela. Atalhos: Ctrl F, Alt ← e o botão de voltar do mouse (`WindowNavigation`). Com uma página modal por cima, ou no Apresentar, nada disso vale.
  - **Esc nas telas cheias:** a `WindowNavigation` chama o `OnBackButtonPressed` da página modal, o mesmo do voltar do Android. Página nova que abre por cima o implementa fechando primeiro o que tem aberto (menu, busca), e o Esc funciona sem mais nada. O `Modal.PushAsync` devolve o foco a quem a abriu pelo teclado.
  - Página nova na navegação entra no `AppShell.MarkPlace`; categoria nova pede um ícone em `PanelGroup` (o teste falha sem ele).
- **ViewModels** usam CommunityToolkit.Mvvm com campos `[ObservableProperty]`. A navegação passa por `INavigationService`, o tema por `IThemeService`/`IThemeApplier`: nada de `Microsoft.Maui.*` no Core.

## Design system

- **Três temas:** Claro "Pérola", Escuro "Titânio" e Vidro.
  - **Um material para cada um** (escolha do dono em 30/12/2026, entre três direções): pérola fria, titânio cinza e vidro. Antes, o Claro era creme com laranja, o visual mais gasto de telas feitas por IA, e o Escuro usava o mesmo azul-noite do Vidro.
  - **Claro e Escuro são metalizados.** Os cards usam um degradê de cima para baixo (`CardFill`) e uma aresta com brilho em cima e sombra embaixo (`CardStroke`): de aço no Claro, usinada no Escuro. O Claro tem fundo frio e uma luz quente e fraca por trás, que é o que dá a pérola. O Escuro é cinza sem azul, com luz de aço e um pouco de Cayenne, e não tem estrelas: elas são só do Vidro.
  - **Vidro:** superfícies de vidro fumê (azul-noite translúcido, `CardFill`, `Surface*`) sobre luzes Red Ochre, Deep Saffron e Oxblood. As chaves `AmbientBlue/Teal/Rose` mantêm o nome antigo, mas as cores são as da paleta.
    - **Todo texto fica em 4,5:1 ou mais no pior ponto da luz,** e o `ThemeContrastTests` confere. Não volte ao vidro branco: ele clareia a luz justamente atrás do texto (a legenda chegava a 1,3:1).
    - **Para a luz ficar mais viva,** aumente o vermelho, que é vivo e escuro ao mesmo tempo. Laranja e amarelo clareiam muito o fundo e só cabem em dose baixa.
  - No Escuro, `SurfaceAlt` precisa ser mais claro que o topo do `CardFill`, senão selos e chips somem dentro dos cards.
  - No Vidro, `Surface`, `SurfaceRaised` e `CardFill` são translúcidas. O que fica por cima de outro conteúdo (pilha de cartões, folha inferior, ações que abrem sobre a lista, popup) usa `SurfaceOpaque`: igual ao `SurfaceRaised` no Claro e no Escuro, um azul-noite sólido no Vidro (com 95% de opacidade, o texto de trás ainda aparecia no Windows).
  - As cores trocáveis ficam em `Lib/Resources/Theme/LightPalette.xaml`, `DarkPalette.xaml` e `GlassPalette.xaml`. As três têm exatamente as mesmas chaves, e o `ResourceKeyTests` garante isso.
  - Use sempre `{DynamicResource Chave}` para essas cores.
- **Campos "preenchidos":** o estilo `FieldFrame` usa `FieldFill` (tom próprio) e `FieldStroke` (contorno quase invisível), com raio 14. No foco e na validação, chame `FieldFrames.Apply(frame, focused, stateKey)` (`Lib/Theming/FieldFrames.cs`): o campo clareia e ganha o anel de 2px. Não pinte a borda à mão. O `VaultTextField` tem ícone à esquerda (acende no foco) e mostrar/ocultar senha.
  - As cores fixas ficam em `Colors.xaml`, com `StaticResource`. Elas incluem Accent, Success, Danger, Origin* e Tier*.
- **Paleta da marca: "Fiery Red Sunset"** (`#03071E` `#370617` `#6A040F` `#9D0208` `#D00000` `#DC2F02` `#E85D04` `#F48C06` `#FAA307` `#FFBA08`), listada no topo do `Colors.xaml`.
  - O destaque é o Cayenne `#E85D04`, com hover em Deep Saffron `#F48C06` (o Red Ochre quase se confundia com o vermelho de perigo). **O que vai escrito ou desenhado sobre ele é `OnAccent`,** a tinta, com 5,7:1: o branco ficava em 3,5:1. Branco continua só no polegar de switch e slider e no botão de perigo. Ele fica de propósito longe do azul nativo do Windows e do Android, para o nível Estilizado se distinguir do Base. Aparece no botão principal, na pílula da navegação, no filtro e na aba ativos, nos switches, sliders e progresso, e no foco.
  - O fundo do Vidro é o Ink Black `#03071E`. Texto em destaque: Cayenne escurecido no Claro, Orange no Escuro e Amber Flame no Vidro. O Oxblood ficou só para erro: com a mesma cor, "Limpar" parecia um aviso.
  - O ícone são quatro camadas nas cores dos níveis, do Base (embaixo) à cor de destaque (em cima), sobre o Ink Black. O dono escolheu em 29/12/2026: o degradê anterior lembrava o Instagram. O desenho fica dentro do círculo do meio (300 de 456), que é o que o Android mostra. Conferido com as cores novas em 30/12/2026, e mantido.
  - **A tela de abertura do Android segue o claro ou o escuro do sistema** (escolha do dono em 30/12/2026), e não o tema do app, que só é lido depois. São as mesmas quatro camadas, com o vão entre elas recortado, sobre o fundo da primeira tela. Fica tudo em `Platforms/Android/Resources`: o desenho em `splash_layers.xml`, e as cores em `values/splash.xml` e `values-night/splash.xml`, que o `LookTests` confere com as paletas. O `MauiSplashScreen` não serve: grava a cor de fundo dentro da imagem, e no escuro sobrava um disco claro. Os arquivos usam os nomes que o tema de abertura do MAUI procura (`maui_splash_color` e `maui_splash_image`). Mudou o ícone, mude o desenho daqui.
- **Cor por nível,** em todo ponto e selo de nível. Use `OriginBadge Kind="Base|Styled|Custom|Library"` ou o conversor `TierToBrush`:
  - Base: aço `#8B93A1`;
  - Estilizado: Cayenne `#E85D04`;
  - Custom: verde-água `#14A394` (fica frio de propósito, para não se confundir com os níveis quentes);
  - Biblioteca: Amber Flame `#FFBA08`.
  - Em código, use `ThemeColors.SetThemeColor` / `SetThemeBrush`.
- **Troca de tema:** o `VaultThemeManager.Apply(palette)` troca o dicionário e dispara `ThemeColors.PaletteChanged`.
- **Estilos sempre nomeados** (`Style="{StaticResource PrimaryButton}"`), nunca implícitos, para a variante Base continuar crua.
- **Tipografia:** Plus Jakarta Sans (`FontRegular`/`Medium`/`SemiBold`/`Bold`) e JetBrains Mono (`FontMono`). Os arquivos ficam em `App/Resources/Fonts` como `MauiFont`.
- **Transição de página (Hero):** a linha tocável recebe `controls:Hero.Source="True"`, e o ícone e o título, na linha e no destino, recebem `controls:Hero.Key="thumb"` / `"title"`. A página de destino chama `Hero.PlayInto(...)` no `Loaded`. Na volta, o destino chama `Hero.CaptureReturn(...)` no `OnDisappearing`, e a origem chama `Hero.PlayReturn(Root)` no `OnAppearing`, passando o Grid raiz, onde as cópias voam sem o recorte da lista. As posições vêm da janela nativa (`TransformToVisual` no Windows, `GetLocationInWindow` no Android).
- **Cascata em listas:** `controls:Cascade.Item="True"` na raiz do template do item, e `Cascade.Begin()` na página quando a lista deve entrar em sequência (abrir, trocar filtro). Itens que surgem fora dessa janela de 700ms entram parados.
- **Mouse, no Windows** (pedido do dono em 31/12/2026): tudo o que é clicável tem a mãozinha e um destaque suave. Quem tem um toque ganha os dois sozinho (`PointerCue`, chamado pelo `Accessible`); botão e controle do sistema, pelos handlers.
  - O destaque segue o contorno do elemento ou da pílula dentro dele. Quando o desenho está fora do elemento, diga o raio: `PointerCue.Radius`.
  - O que responde ao clique sem ter um toque próprio leva `PointerCue.IsClickable="True"`. Card solto leva também `Lifts`, e sobe 2 px.
  - Não escreva um estado `PointerOver` só para isso: ele troca a cor de uma vez. Fica nos botões, que têm cor própria e ganham a transição.
  - O nível Base fica de fora (`IsRaw`, posto pelo `NativeLook`).
- **Movimento:** use `Motion.Entrance`, `Motion.Delay` e `Motion.Press` (propriedades anexadas em `Lib/Theming/Motion.cs`). O `AmbientBackground` é o fundo de galáxia dos três temas:
  - quatro manchas de luz fluem como líquido, em curvas de Lissajous com frequências inteiras num ciclo de 42s, mais escala e giro;
  - um campo de estrelas pisca e gira devagar, só no Vidro;
  - tudo se move só por `Translation`, `Scale` e `Rotation`, sem disparar layout;
  - o movimento é amplo no Vidro e contido no Claro e no Escuro.
- **Reduzir movimento:** animação nova confere `ReducedMotion.IsOn` (`Lib/Theming/ReducedMotion.cs`) e, se ligado, mostra o estado final direto. Vale para "remover animações" no Android e efeitos de animação desligados no Windows. Animação que se repete sem fim (como a do fundo) precisa parar: com as animações do Android em 0, ela se repetiria sem parar.
- **Vibração:** `Haptics.Tick()` e `Haptics.Confirm()` (`Lib/Theming/Haptics.cs`), só onde o dedo não vê o resultado na hora (encaixe, limite passado, ação confirmada). Botão comum não vibra.
- **Regras de gosto** (adaptadas da taste-skill, Leonxlnx/taste-skill):
  - interface majoritariamente neutra, com uma só cor de destaque (o Cayenne da paleta), usada com intenção nos pontos de ação e estado; o dono pediu mais presença de cor e o acabamento metálico nos temas Claro e Escuro;
  - tinta quase preta;
  - linhas finas no lugar de sombras;
  - corpo 16px;
  - rótulos de 13px, peso 500, em sentence case (nada de maiúsculas espaçadas);
  - sem violeta;
  - um botão primário por tela;
  - movimento curto (press de 90ms, escala 0,985).
- **Extrair o máximo de cada componente** (pedido do dono em 22/12/2026): antes de desenhar, levante tudo o que o controle, a API do sistema ou a biblioteca oferece. Cada recurso que vale a pena vira um exemplo com título no preview, à vista, e não escondido num menu. O que ficar de fora vai para as limitações, com o motivo.
- **Evitar** o padrão "pill + título enorme + CTA + cards de estatística", que o dono achou com cara de IA.
- **Referências visuais:** Mobbin, ScreensDesign, Appshots, Loadmore, o estilo de vidro da Apple e apps populares de Android e iOS. **Não usar o Grial UI Kit** (é pago e foi descartado).
- **Libs:** só 100% livres (MIT ou equivalente, sem cadastro nem chave) e com build para .NET 10. Nenhuma das atuais deve ser removida. No projeto: UraniumUI, CommunityToolkit.Maui, MauiIcons (Fluent), LiveCharts, Sharpnado.Tabs, SkiaSharp, Syncfusion Toolkit, Plugin.Maui.Calendar, Microcharts.Maui, CommunityToolkit.Maui.MediaElement, CommunityToolkit.Maui.Camera, SkiaSharp.Skottie, Markdig (BSD-2-Clause), PDFsharp 6.2.4 (a última estável MIT), ZXing.Net (Apache-2.0) e ZXing.Net.Maui.Controls.
  - **Já avaliadas e fora** (NuGet, 27/11/2026): Mopups, Maui.DataGrid, Plugin.Maui.Audio, SkiaSharp.Extended (veja a seção da animação Lottie), Sharpnado.CollectionView e The49.BottomSheet param no .NET 7, 8 ou 9; HorusStudio MaterialDesignControls não tem Windows; Plugin.Maui.SegmentedControl só tem Windows no .NET 11; Syncfusion paga, DevExpress e Telerik são comerciais. O MediaElement 12 e o Camera 8 já pedem .NET 11. BarcodeScanning.Native.Maui é MIT, mas no Android usa o ML Kit do Google, de código fechado e com termos próprios.
- **Níveis de cada componente** (pedido do dono em 27/11/2026): cada biblioteca que tem o componente ganha a própria aba, e todo componente que dá para desenhar à mão ganha o Custom.
  - Lacunas de propósito: Chart, Segmented, Skeleton, Tabs, Toast, Assinatura, Fala para texto e Animação Lottie não têm Base, porque o MAUI não tem esses controles. Skeleton, Rating e OTP não têm Estilizado: o Custom já resolve. Alert e FAB não têm Biblioteca: não há lib livre com .NET 10. Estados de tela não tem a aba da Syncfusion: ela não traz troca de estados, e o `SfShimmer` e o `SfPullToRefresh` já estão no Skeleton e na List. Layouts também não tem a da Syncfusion: ela não traz um layout próprio, e o `SfCardLayout` já está no Card.

## Textos do app

Revisados em 30/12/2026 com a `better-portuguese`, junto com o README e o texto do Release. Ao escrever um texto novo:

- **Bordão** (pedido do dono em 30/12/2026): "Um componente, quatro jeitos." O anterior, "Do controle cru ao acabado", soava estranho.
- **Frase inteira nas explicações,** com artigo e verbo. Rótulo e botão podem ser curtos.
- **"A pessoa",** e não "o usuário". **"Não deu para",** e não "falha ao".
- **Em português quando há palavra corrente:** esmaecer ou aparecer aos poucos (fade), quicar (bounce), passar o mouse (hover), biblioteca (lib), seta (chevron), esqueleto (placeholder do Skeleton), marcador (a bolinha do slider). Nome de API, de componente e de nível (Custom, Preview, Docs) não muda.
- **"O Base", "o Estilizado", "o Custom",** e não "a variante custom". **A** UraniumUI, **a** Syncfusion, **o** Syncfusion Toolkit.
- **Uma palavra só para cada coisa:** variante (e não variação nem versão), menu (e não painel) para o menu lateral do Windows.
- **Unidade separada do número:** 44 px, 200 ms, 0,3 s. "Cerca de" ou "uns", e não "~".
- **Mudou o visual, confira o texto que fala dele:** cor do botão primário, raio do card e sombra ficaram errados no catálogo depois das trocas de tema, e nenhum teste pega isso.

## Armadilhas já encontradas

### Encontradas no Android (17/12/2026)

- **Degradê radial é medido pelo lado maior.** Numa mancha retangular, o degradê passava do lado menor e terminava numa borda reta. Use um quadrado esticado por `ScaleY`.
- **`DynamicResource` em cada `Span` congela a troca de tema.** Cada mudança de cor remonta o texto inteiro: com centenas de tokens na aba Código, trocar o tema travava o app por 40 s. O `CodeView` fixa as cores e se refaz uma vez no `PaletteChanged`.
- **Não monte o que está escondido.** A aba Código e o modo Apresentar só recebem conteúdo quando aparecem (`VisibleSnippets`, `PresentVariantId`, como já era o `CompareVariants`).
- **Margem negativa é recortada** pelo `Border` que contém o elemento. Use menos `Padding` na moldura.
- **`OnWidth` não funciona dentro de `Setter`** (o estilo não sabe o tipo da propriedade). Use direto no elemento.
- **Bibliotecas não acompanham a troca de tema ao vivo** (Syncfusion, UraniumUI, Sharpnado): o `PreviewHost` monta de novo os previews de biblioteca quando a paleta muda.
- **`SfChipGroup` com `FlexLayout` estica cada chip na largura toda.** Deixe o grupo numa linha que rola.
- **Microcharts desenha em pixels físicos:** multiplique tamanhos de texto e linha pela densidade da tela.
- **O fundo da janela do Android é branco** e aparecia entre uma tela e outra. O `SystemBars` pinta a janela com a cor `Ground` e ajusta os ícones da barra de status (escuros no Claro).
- **Texto de interação:** no celular não há "clique", e no Windows não há "toque". Instrução ("Toque em Enviar") usa `OnPlatform` (`WinUI` e `Default`) no XAML e `TapWord.Say` no código; o `AccessibleTests` falha sem isso. Nome de gesto ("Toque longo") e explicação ficam como estão.
- **Linhas que não cabem no celular:** use `OverflowScroller` (seta e esmaecimento na ponta) para faixas de opções, ou `FlexLayout` com quebra.

### Encontradas no Android (18/12/2026)

- **A rolagem da página toma o arrasto dos controles.** O MAUI não avisa a rolagem nativa que um `PanGestureRecognizer` ou um `GraphicsView` quer o gesto. Use `controls:GestureScrollView` na rolagem da página (já está no Preview e no Lado a lado do Detalhe). Num controle novo que arrasta, declare `Drag.SetAxis(view, DragAxis.Horizontal|Vertical|Both)` (`Lib/Theming/Drag.cs`). Sem declaração, quem tem `PanGestureRecognizer` conta como `Both`, e bibliotecas são reconhecidas pelo nome do tipo (veja `GestureScrollView.AxisOf`).
- **Gesto no pai e toque no filho:** no Android, um filho com `TapGestureRecognizer` fica com o toque, e o arrasto do pai nunca começa em cima dele (no Windows o evento sobe). Ponha o toque no mesmo elemento do arrasto e descubra o item pela posição (veja `WheelPicker.OnTapped`).
- **Teclado:** a janela usa `WindowSoftInputModeAdjust.Resize` (`App.xaml.cs`), e as páginas com campo reservam a área do teclado com `SafeAreaEdges="Container, Container, Container, All"`. A barra inferior some com o teclado aberto (`SoftKeyboard`, avisado pela `MainActivity`). Página nova com campo precisa do `SafeAreaEdges`.
- **Fonte grande do sistema:** a caixa do `MauiIcon` cresce com a fonte mesmo com `IconAutoScaling = false`. Em lugar de altura fixa, fixe também o `HeightRequest` do ícone. Teste com `adb shell settings put system font_scale 2.0` (e `1.0` no fim).
- **Degradê no `GraphicsView`:** depois de um `canvas.SetFillPaint(...)`, o `FillColor` não desliga o degradê no Android, e o que vem depois sai pintado com ele. Ponha os degradês entre `SaveState()` e `RestoreState()` (veja `HsvColorPicker`). O `StrokeColor` do `ICanvas` também não pode ser lido: passe a cor adiante.
- **Celular deitado:** a largura cai na faixa média, mas a altura fica em uns 400 px. O Detalhe se ajusta pela altura (`ApplyHeight`, abaixo de 520 px), inclusive o respiro da moldura do Apresentar, que não está no XAML. Preview com altura própria precisa caber nessa faixa: limite pela `Window.Height` (veja `CameraToolkitPreview.OnFrameSizeChanged`). Para girar: `adb shell settings put system accelerometer_rotation 0` e `user_rotation 1` (`0` volta em pé).

### Encontradas nos players (21/12/2026)

- **MediaElement** (`CommunityToolkit.Maui.MediaElement` 11, o último com .NET 10): registrado com `UseMauiCommunityToolkitMediaElement(false, ...)` no `MauiProgram`, sem o serviço em primeiro plano do Android.
  - **No Android, use `TextureView`** (`SetDefaultAndroidViewType`). O `SurfaceView` padrão fica atrás da janela: dentro de moldura arredondada só aparecia o fundo.
  - Mídia do app fica em `App/Resources/Raw` (`MauiAsset` com `LogicalName`) e entra como `embed://arquivo` ou `MediaSource.FromResource`. Crédito do clipe: Big Buck Bunny © Blender Foundation, CC BY 3.0.
  - No `Unloaded`, chame `Pause`, não `Stop`: o `Stop` volta ao início. O `SoundOff.WhenAway` já faz isso.
- **Página modal no Android:** ela fica numa janela própria (um diálogo), e a página de baixo é descarregada (`Unloaded`) enquanto a modal está aberta.
  - A página de baixo recebe `OnDisappearing` antes de a modal entrar na `ModalStack`. Abra modais com `Modal.PushAsync` (`Lib/Theming/Modal.cs`) e confira `Modal.IsOpen` (o Detalhe saía do Apresentar e desmontava o preview).
  - Para esconder as barras do sistema numa modal, use `Immersive.Set` (`Lib/Theming/Immersive.cs`), que acha a janela do diálogo. Girar a tela traz as barras de volta: esconda de novo no `SizeChanged`.
  - O `OnAppearing` da modal chega antes de o diálogo existir: o `Immersive` espera por ele. Teste tela cheia também fora do modo Apresentar, que já esconde as barras e disfarça esse erro.
- **YouTube e Vimeo:** só no player oficial embutido (`youtube-nocookie.com/embed`, `player.vimeo.com`), num `HtmlWebViewSource` com `BaseUrl` https e `referrerpolicy` no iframe. Sem isso, o YouTube mostra o erro 153. Do link compartilhado, fica só o ID (o `?si=` é rastreio).
- **Toque duplo pelo `adb`:** dois `input tap` seguidos chegam espaçados demais. Dispare em paralelo: `adb shell "input tap X Y & sleep 0.12; input tap X Y"`.

### Encontradas em 22/12/2026

- **Campo de texto é `VaultTextField`,** não `Border` com `BorderlessEntry` montado à mão: sem `VerticalOptions="Center"`, o texto fica colado no alto no Android, e faltam o foco e o botão de limpar.
- **App que cai ao abrir com `Resources$NotFoundException` depois de religar o emulador:** ele voltou de um snapshot com um APK antigo, e o build só mandou as DLLs. Reinstale o APK inteiro: `adb install -r` do `*-Signed.apk` em `src/ComponentVault.App/bin/Debug/net10.0-android/android-x64`.
- **"ComponentVault isn't responding" no Debug** logo depois de ligar o emulador: apareceu na primeira abertura a frio e não voltou depois de reabrir o app. A causa não foi confirmada; se voltar com o app já aquecido, investigue.
- **`uiautomator dump` não funciona no app:** ele espera a tela parar, e o fundo animado não para. Confira por captura.
- **Pinça:** um controle com `PinchGestureRecognizer` precisa de `Drag.KeepPinch(view)` (`Lib/Theming/Drag.cs`). Sem isso, no Android, a rolagem em volta toma o gesto e a página rola em vez de ampliar.
- **Pinça simulada:** o `sendevent` é negado, mas o console do emulador aceita: `adb emu event send EV_ABS:ABS_MT_SLOT:0 EV_ABS:ABS_MT_TRACKING_ID:101 EV_ABS:ABS_MT_POSITION_X:... EV_ABS:ABS_MT_POSITION_Y:... EV_ABS:ABS_MT_PRESSURE:1024 EV_SYN:0:0`, um `SLOT` por dedo, posições de 0 a 32767. Sem `PRESSURE`, o toque é ignorado, e os dedos precisam terminar a mais de uns 450 px um do outro.
- **`ScrollView` com `Orientation="Both"` toma o arrasto para os lados** no Android, mesmo sem ter o que rolar: um `SwipeGestureRecognizer` dentro dela não dispara. Troque para `Vertical` quando não houver ampliação (veja `PdfReaderPage.LayoutSheets`).
- **`ScrollView` horizontal numa linha `Auto`** ocupa a altura toda: fixe o `HeightRequest`.
- **Botão num `FlexLayout` perdia até 1 px de largura** e jogava a última palavra, ou letra, para uma segunda linha, que não aparece ("Abrir outro PDF" virou "Abrir outro"; "Grande", "Grand"). O `RoomyButtonHandler` dá essa folga a todo botão no Android. Dois botões lado a lado continuam num `Grid` com colunas `*,*`.
- **Toque simples e duplo na mesma view:** o simples dispara também no duplo. Espere uns 260 ms antes de agir (veja `PdfReaderPage.OnTap`).
- **PDF no Android:** o `PdfRenderer` abre uma página por vez (o `PdfPages` faz fila). Busca, texto, links e senha só a partir do Android 15 (API 35). Ele ignora link interno gravado como `/Dest`, que é o que o SkiaSharp gera; só vê `/A << /S /GoTo ... >>`.
- **Aviso CA1416 dentro de lambda:** o analisador ignora a checagem de versão e o atributo na lambda. Ponha o código num método próprio com `[SupportedOSPlatform("android35.0")]`.
- **XAML no Debug só falha ao abrir a tela** (propriedade que não existe, por exemplo). Abra toda variante nova pelo menos uma vez.
- **Animação que passa sozinha** (autoplay): confira `ReducedMotion.IsOn`, pare no `Unloaded` e dê sempre um botão de pausar. O `StoryProgress` já faz as duas primeiras.

- **`LineHeight` do `Label` é ignorado no Android quando há `FormattedText`:** defina `LineHeight` em cada `Span` e deixe o do `Label` em `1` (o `TextPiece.TakeLineHeight` faz isso). Com os dois definidos, trocar o texto de um `Label` que já está na tela soma as duas entrelinhas. Uma linha vazia precisa de um trecho com um espaço, senão sai mais baixa que as outras.
- **`LineBreakMode="NoWrap"` no Android deixa o `Label` com uma linha só,** mesmo com quebras no texto. Dentro de uma rolagem horizontal, não use nada.
- **`BackgroundColor` de `Span` pega a altura toda da linha** no Android, entrelinha incluída. Para código no meio do texto, use cor de letra.
- **Cores só de uma página** (os papéis do leitor de documentos): ponha as chaves em `page.Resources`; o `DynamicResource` dentro dela acompanha. Em código, leia com `ThemeColors.ResolveFrom(elemento, chave, reserva)`, e não com `Resolve`, que só enxerga o tema.
- **Leitores de arquivo** (`Lib/Showcase/Documents`: Markdown, Word, CSV, cores do código) não usam MAUI e entram no projeto de testes por `Compile Include` com link. Mantenha assim: um `using Microsoft.Maui` neles quebra o build dos testes.
- **Texto com trechos: monte o `FormattedText` antes de pôr o `Label` na tela.** Trocar o de um `Label` já visível custa bem mais.
- **Debug no emulador:** só o `-t:Install` leva o código novo. O `build` sem ele deixa o `*-Signed.apk` antigo na pasta.
- **Lista de cartões pesados:** o `BindableLayout` monta tudo de uma vez e trava a tela. Use `controls:ProgressiveStack` (`App/Controls`), que monta um por vez.
- **Duas propriedades que redesenham o mesmo controle** dobram o tempo de abrir: era o caso de `Tokens` e `FallbackText` no `CodeView`.

### Encontradas na câmera (23/12/2026)

- **`CameraView`** (`CommunityToolkit.Maui.Camera` 7, o último com .NET 10): liga a câmera assim que entra na tela e não pede permissão. Crie o controle só depois da permissão, num `DataTemplate` ou no código, e ao sair chame `StopCameraPreview` e `Handler.DisconnectHandler()`. Confira se desligou com `adb shell dumpsys media.camera` ("Active Camera Clients").
- **Enquadramento:** o padrão deixa faixas em volta e, no Android, usa `SurfaceView`, que ignora canto arredondado. O `FillCameraFrame` (`VaultHostingExtensions`) troca para `TextureView` e preenche a moldura.
- **A foto vem deitada,** com uma anotação de como virar, e a selfie não vem espelhada. O `PhotoLab.DevelopAsync` desvira, corta no que estava na moldura e espelha. O evento `MediaCaptured` chega fora da thread da tela.
- **O vídeo sempre tem som:** sem `RECORD_AUDIO`, a gravação falha.
- **A orientação da foto vem do sensor,** não da tela. No emulador, gire com `adb emu rotate`; o `user_rotation` gira só a tela, e a foto sai em pé.
- **Câmera traseira do emulador** (cena virtual): sem flash nem zoom. Para testar os dois, troque para a da frente.
- **Webcam no Windows:** demorou de 1,7 a 6,5 s para ligar. Depois de meio segundo, a `CameraPage` mostra "Ligando a câmera…". Ela não informa os tamanhos de captura (lista vazia).
- **Foto grande numa coluna `*`** alargava a coluna e empurrava os botões para fora no Windows: na revisão, as larguras são calculadas (veja `CameraPage.Review.cs`, `Arrange`).
- **Comando assíncrono que demora** (`[RelayCommand]`): enquanto roda, o botão fica desabilitado. Se um novo toque deve valer, use `AllowConcurrentExecutions = true` (veja `CopySnippetAsync`).

### Encontradas no leitor de código (23/12/2026)

- **Quadros ao vivo no Android:** o `CameraView` não os entrega. O `CameraDevice.AttachAsync` pendura um `ImageAnalysis` da CameraX na mesma câmera. O Toolkit solta tudo ao abrir ou trocar de câmera, então o `CodeWatcher` confere e religa a cada 400 ms. No Windows não há quadros: ele tira fotos em sequência.
- **ZXing.Net:**
  - `TryHarder` vira a imagem por conta própria: leva o dobro do tempo e devolve a posição das barras em pé. A classe `Still` avisa que a imagem não pode ser virada, e o `CodeReader` vira quando quer.
  - `DecodeMultiple` recorta a imagem de novo em volta de cada código e levava até 7 s por quadro. O `CodeReader` acha um, cobre de branco e procura o próximo.
  - Data Matrix e Aztec só são achados perto do meio da imagem: é preciso recortar em volta deles (`Patches`).
  - O QR de 21 × 21 visto de lado não é lido, porque não tem o quarto ponto de referência: veja `TiltedQr`.
  - Ao vivo, uma tentativa por quadro (`ReadLive`); a que acerta se repete até falhar.
- **`CodeReader`, `CodeContent`, `CodeDigits`, `CodeWriter`, `ScanGate` e `CodeSamples` não usam MAUI** e entram nos testes por `Compile Include` com link.
- **Testar a câmera com um código, no emulador:** `adb emu virtualscene-image wall C:/caminho/codigo.png` põe a imagem na parede da cena, e `adb emu automation play <SDK>/emulator/resources/macros/Walk_to_image_room` anda até ela. Sem caminho, o primeiro comando volta à imagem padrão.
- **`MauiIcon` criado sem `Icon`** não carrega a fonte, e o ícone posto depois sai como um X. Dê um ícone inicial.
- **Véu cinza sobre o app inteiro:** com teclado físico (ou leitor de mesa, que se comporta como um), o foco cai numa das molduras que o Shell põe em volta da página, e o Android pinta o realce de foco sobre a tela toda. O `AppShell` desliga o realce em todas elas a cada navegação, e o `FoldWith`, nas rolagens. Para testar: `am force-stop`, abrir o app e mandar `input text a` durante a abertura.
- **`ClipBounds` fixo no tamanho da view** corta o conteúdo quando a janela cresce (tela dividida, dobrável). O `EdgeClip` recorta só em cima e deixa o resto sem fim.
- **O tamanho de um layout chega antes do tamanho dos filhos:** o escudo de toques do `CollapsingHeader` ficava com a altura do cabeçalho aberto e engolia os toques logo abaixo das abas. Quem mede uma parte precisa ouvir o `SizeChanged` dela.

### Encontradas no formulário (23/12/2026)

- **Quem faz o quê:** a ViewModel (`ObservableValidator`) confere sempre; o `forms:ErrorFor.Property` liga um campo ao erro de uma propriedade e decide quando mostrar (ao sair do campo, por padrão, e o erro some assim que é corrigido). As regras são funções que devolvem a frase do problema ou nulo (`FormRules`, `CardRules`), e os atributos do `ObservableValidator` só as chamam.
- **Campo novo de formulário** implementa `IFormField` (`Lib/Controls`): é o que o `ErrorFor`, o `Next` e o `Reveal` usam. No `VaultTextField` e no `FloatingField`, use `Error` para a mensagem, `Next` para a tecla Próximo e `Mask` para a máscara.
- **Máscara:** `TextMask` é C# puro (`0` número, `A` letra, `*` os dois) e já traz CPF, CNPJ com letras, CEP, data, telefone e cartão; `controls:Masked.Mask` a liga a qualquer `Entry`. O `MaskedBehavior` do Toolkit aplica a máscara depois da tecla, deixa passar letra num campo de números e não troca entre telefone fixo e celular.
- **Teclado e rolagem:**
  - `theming:Reveal.OnFocus="True"` no contêiner do formulário rola o mínimo para o campo caber inteiro, com a mensagem de erro. A rolagem do Android mostra só a linha do texto. `Reveal.Until` inclui o que vem embaixo do campo, como a força da senha.
  - Só um cuida da rolagem: com um campo desses em foco, a `GestureScrollView` nativa não age (`Reveal.IsFollowing`). Nos outros campos, ela leva o campo ao terço de cima da área que sobrou.
  - O cabeçalho que recolhe fica por cima da rolagem e informa quanto cobre (`Reveal.Cover`). Sem descontar isso, o campo parava atrás dele com o teclado aberto.
- **Celular deitado com o teclado aberto** deixa uns 170 px de tela. O `SoftKeyboard.CrowdsScreen` avisa, e a `NavDock` e o cabeçalho do Detalhe saem até o teclado fechar.
- **Editor em tela cheia do Android:** deitado, o sistema troca a tela por um editor dele, sem rótulo, erro nem máscara. O `BorderlessEntry` desliga isso (`NoFullscreen` e `NoExtractUi`). A marca só pega depois que o MAUI aplica as propriedades: no `AppendToMapping`, o mapeamento do próprio `Entry` entra depois e a substitui, e o `OnHandlerChanged` chega cedo demais (use `Dispatcher.Dispatch`). Os campos crus e os das bibliotecas continuam com o editor do sistema.
- **Letra grande:** `theming:LargeText.Stack="True"` num `Grid` põe os campos lado a lado um embaixo do outro a partir de 1,3. Para um título e o seu valor, diminua o espaço com `LargeText.StackSpacing="2"`. Para o que não pode crescer sem limite, use `LargeText.Scale`.
- **`FormRules`, `CardRules`, `FormRuleAttributes`, `SignUpForm`, `FormSamples` e `TextMask` não usam MAUI** e entram nos testes por `Compile Include` com link. O projeto de testes referencia o `CommunityToolkit.Mvvm` direto: os geradores de código não passam por `ProjectReference`.
- **`[NotifyDataErrorInfo]` confere só a própria propriedade.** Numa regra que olha dois campos, confira o outro no `On<Nome>Changed` com `ValidateProperty`. O `ObservableValidator` nasce sem erros: chame `ValidateAllProperties` antes de confiar em `HasErrors`.
- **`field` é palavra reservada dentro de propriedade no C# 14:** usar como nome de parâmetro de lambda ali não compila (CS9273).
- **`ValidationBehavior` do Toolkit:**
  - O `IsValid` começa verdadeiro. Para um botão que espera por ele, use `Flags="ValidateOnAttaching,ValidateOnValueChanged"`.
  - O `ForceValidateCommand` só executa com `CommandParameter="{x:Static threading:CancellationToken.None}"`.
  - No `VariableMultiValueConverter`, a condição "todas" se chama `All`. Um valor que não existe só falha ao abrir a tela.
- **UraniumUI:**
  - O `AutoFormView` ignora `[Required]` e `[Range]` sem um `ValidationFactory` nas opções (`UraniumForms.Configure`), e o botão dele pega o estilo de classe `FilledButton`.
  - Os campos nascem com cores do Material que o app não tem: texto cinza no Claro, caixa de seleção invisível no Escuro. O `SelectionView` escolhe a cor do texto sem olhar a transparência do fundo.
  - A cor do erro vem das chaves `Error` e `ErrorDark` (`Colors.xaml`); na caixa de seleção, de `ValidationColor`.
  - **Campo com foco numa página que sai pode derrubar o app** ("Unable to convert ComponentDetailPage to Android.Views.View"): ele procura a página já desmontada. O Detalhe solta e bloqueia o foco no `OnDisappearing` (`AcceptFocus`). Página nova com campo da UraniumUI precisa do mesmo.
- **Rótulo da Syncfusion em foco** usa a chave `SfTextInputLayoutFocusedHintTextColor`, nas três paletas. Sem ela, sai no lilás do Material 3.
- **Texto posto pelo código num `Entry` sem foco** mostra o fim quando não cabe (Android). O `VaultTextField` volta o cursor para o começo.
- **Testar o teclado no emulador:**
  - Com `hw.keyboard = yes`, o Gboard mostra só uma barra flutuante, e nada é coberto. Para conferir o que o teclado esconde, use um emulador com `hw.keyboard = no`.
  - O `input text` do `adb` manda tudo em milissegundos: o `MaskedBehavior` com letras perde um caractere, o que não ocorre no ritmo de quem digita.
  - `input keyevent 66` faz o papel da tecla Próximo. Com `61` (Tab), a Syncfusion põe o foco fora do campo.

### Encontradas nos estados de tela (23/12/2026)

- **Quem faz o quê:** o `ScreenLoader<T>` decide o estado da tela, e o `states:ShowWhen` mostra um filho por estado (`ShowWhen.State` no layout, `ShowWhen.Is` em cada filho). Tela nova que busca dados usa os dois.
  - Resposta em menos de 0,3 s não mostra esqueleto; o esqueleto que apareceu fica pelo menos 0,5 s; depois de 4 s, a tela avisa e deixa cancelar (`LoadTimes`).
  - Com conteúdo na tela, atualizar não muda o estado: quem avisa são `IsRefreshing` e `RefreshFailed`.
  - Vazio, filtro sem resultado, erro do servidor e sem rede são estados separados, cada um com o próprio texto e a própria saída.
- **`ScreenLoader`, `AutoRetry`, `PagedList`, `ScreenSamples`, `NugetSearch` e `StateFigures` não usam MAUI** e entram nos testes por `Compile Include` com link.
- **`Measure(infinito)` num `Label` que está na tela** deixa o texto do Android montado numa linha só, e ele sai cortado na próxima vez que é redesenhado (apareceu ao trocar o tema). Chame `InvalidateMeasure()` depois (veja `AutoSkeleton.Lines`).
- **Rótulo que nasce vazio, centralizado e escondido por `IsVisible`** não aparecia no Windows quando ganhava texto. Faça-o ocupar a área, com o texto centralizado, e esconda com `Opacity` (veja `RetryRing`).
- **`StateContainer` do Toolkit:**
  - Trocar o `CurrentState` durante uma animação lança `StateContainerException`: ligue o `CanStateChange` ao `CanExecute` dos botões.
  - Todos os `StateViews` são criados junto com a tela. O que é pesado vai num `LazyView`.
- **Letra grande em opções de largura igual:** o `SegmentedControl` limita o tamanho conforme o número de opções; sem isso, a palavra se partia no meio.
- **Sem rede, o `HttpClient` do Android lança `WebException`,** e não `HttpRequestException` como no Windows. Quem separa "sem conexão" de "o servidor falhou" precisa olhar os dois (`ScreenLoader.NeverArrived`). Um servidor de mentira não mostra isso: teste com a rede desligada.
- **`NugetSearch`** é o único exemplo que fala com uma API de verdade. Os testes usam respostas gravadas e nunca vão à internet.
- **Testar sem rede no emulador:** `adb shell svc wifi disable` e `adb shell svc data disable` (`enable` nos dois no fim).
- **Cada chamada do `adb` leva mais de 1 s nesta máquina.** Para uma sequência de toques e capturas, ponha tudo num só `adb shell "..."` e traga as imagens com um `adb pull` no fim.

### Encontradas na abertura do app (24/12/2026)

- **Medir a abertura no emulador:** a mesma versão levou de 2,2 a 7,6 s no mesmo dia, porque a velocidade do processador da máquina oscila mais de duas vezes. Um número solto, ou de outro dia, não prova nada.
  - Compare versões **alternadas na mesma sessão** e olhe a razão de cada par. Para instalar duas lado a lado, compile uma com `-p:ApplicationId=tech.azincourt.componentvault.novo`.
  - Depois de instalar, deixe o app aberto uns 10 s antes de medir: o Android guarda os shaders compilados só depois de alguns segundos, e sem eles a abertura leva uns 0,25 s a mais.
  - Logo depois de ligar o emulador, o Google Play se atualiza e chega a dobrar os tempos. Espere a carga baixar ou desligue a rede (`adb shell svc wifi disable` e `svc data disable`).
  - Para ver o primeiro quadro por dentro: `adb shell atrace -b 32768 -t 6 view gfx am`.
- **O que pesa na abertura:** registrar as bibliotecas no `MauiProgram` custa uns 60 ms ao todo. O caro é montar e desenhar a primeira tela: cada `Border` com canto arredondado vira uma camada na GPU, mesmo fora da área visível.
  - O que fica abaixo da dobra na Home vai num `controls:DeferredView` (`App/Controls`), que monta o conteúdo depois do primeiro quadro.
  - A `NavDock` monta só a forma que a largura pede, e o seletor de temas do celular quando é aberto.
  - O `VaultThemeManager.Apply` não refaz os recursos quando a paleta pedida já está no ar.

### Encontradas no toque e nos layouts (24/12/2026)

- **Regras em C# puro:** `TouchReader`, `TouchMath` e `LayoutPlans` não usam MAUI e entram nos testes por `Compile Include` com link. Os layouts próprios só medem os filhos e aplicam o plano.
- **Toque longo:** o MAUI não tem. Use `touches:LongPress.Held` (com `Tapped` no mesmo elemento): cancela quando o dedo anda, e a página continua rolando por cima da lista.
- **`IDispatcherTimer` no Android:** chamar `Start` dentro do próprio `Tick` não faz nada. Para esperas que mudam a cada volta, deixe `IsRepeating` ligado e troque o `Interval` (veja `HoldStepper`).
- **Giro em 3D no Android** (`RotationX`/`RotationY`): de perto, a borda passa do espaço do elemento e é cortada. Aumente a distância com `SetCameraDistance` na view nativa (veja `TiltCard`) ou reduza a escala junto.
- **Elemento com tamanho zero num layout próprio** ainda desenha o contorno como um ponto no Android. Quem o plano deixa de fora fica com `Opacity` 0 (veja `GlidingLayout`).
- **`TouchBehavior` do Toolkit:**
  - Não está na árvore da tela: `DynamicResource` e o `BindingContext` da página não chegam até ele. Cores e comandos entram pelo código.
  - No Windows, não vê o clique num `Button`: use o `Command` do botão.
- **`SfEffectsView`:** a lib clareia a cor da seleção. Passe a cor cheia em `SelectionBackground`; com um tom claro, a seleção some.
- **`StatefulContentView` da UraniumUI:** no Android, soltar depois do toque longo chama também o `TappedCommand`.
- **`GridLayout` da UraniumUI:** mudar o `ColumnCount` refaz só as colunas. Os itens ficam onde entraram e se empilham: refaça `Grid.Row` e `Grid.Column`.
- **`DockLayout`:** trocar a borda com `SetDockPosition` não refaz o layout sozinho. Chame `((IView)dock).InvalidateMeasure()`.
- **`SegmentedControl` com 4 opções** usa a folga lateral pequena, senão "Esquerda" se partia.

### Encontradas na fala para texto (24/12/2026)

- **Quem faz o quê:** a `VoiceEar` cuida da escuta do começo ao fim (permissão, prazos, erros, um microfone por vez) e não sabe quem entende a fala; os motores (`ToolkitEngine`, `SystemEngine`, `SampleEngine`) implementam `ISpeechEngine`. Tela nova usa `VoiceEars.For(this, () => motor)`, que também para de ouvir quando a tela sai ou o app vai para segundo plano.
- **`SpokenWords`, `Dictation`, `SpokenOrders`, `SpokenSearch`, `EarTrouble`, `VoiceEar` e `WavFile` não usam MAUI** e entram nos testes por `Compile Include` com link.
- **`SpeechToText` do Toolkit:**
  - Se ninguém fala, ele pode ficar ouvindo sem fim, sem avisar (visto no emulador). A `VoiceEar` encerra depois de 7 s.
  - O texto final ainda chega depois do `StopListenAsync`, ou não chega: a `VoiceEar` espera 2 s e fica com o que ouviu.
  - No Android, cada aviso traz a frase inteira; no Windows, só o pedaço novo, e o texto final junta os pedaços sem espaço.
  - Não informa o volume nem os outros palpites. O `SystemEngine` dá os palpites nos dois sistemas e o volume só no Android: o Windows avisa apenas que percebeu voz.
  - Há um só para o app inteiro: quem assina os eventos precisa se desligar no fim (o `ToolkitEngine` faz isso no `DisposeAsync`), senão ouve a escuta seguinte.
- **No Windows, só o idioma de fala instalado funciona:** os outros lançam `COMException` 0x800455BC ao criar o reconhecedor. O `EarTroubles.From` transforma em aviso.
- **Manifesto do Android:** sem o `<queries>` de `android.speech.RecognitionService`, o app não enxerga o serviço de fala do Android 11 em diante.
- **O reconhecedor escreve do jeito dele:** "às oito da noite" chega como "às 8:00 da noite". Regra nova que lê a frase aceita os dois.
- **Ação dentro de um campo:** `VaultTextField.Trailing` põe um botão à direita, depois do de limpar.
- **Testar voz no emulador:**
  - Um WAV resolve: a voz do Windows gera a fala (`System.Speech`, 16 kHz, mono), `adb push` leva para `/sdcard/Download`, e "Transcrever uma gravação" passa pelo reconhecedor de verdade.
  - Não abra o emulador com `-grpc <porta>` para injetar áudio: a porta fica aberta para a rede inteira, sem senha, e o emulador caiu.
  - "Só no aparelho" pede para baixar o idioma (uns 45 MB) na primeira vez; quem pergunta é o Android.
- **Fora do catálogo:** o app não precisa do `Messenger` do MVVM Toolkit; nas telas do próprio app entra só o que resolve algo.

### Encontradas no menu lateral (28/12/2026)

- **Quem faz o quê:** o `SideMenu` tira tudo o que se mexe (painel, escurecido, itens, ícone) de um só número, `open`, de 0 a 1. O arrasto e a animação chamam o mesmo `Place`, e quem quer acompanhar assina `Moved`. O `MenuPlan` decide a forma (gaveta, faixa ou fixo), e o `MenuTree`, o que aparece na lista.
- **`DrawerMath`, `LiquidEdge`, `VelocityMeter`, `MenuPlan` e `MenuTree` não usam MAUI** e entram nos testes por `Compile Include` com link.
- **Arrastar em cima de botões e itens:** herde de `DragSurface`. No Android ela vê o toque antes dos filhos (handler próprio, registrado no `UseVaultDesignSystem`), toma o gesto quando o dedo anda para o lado e deixa passar o toque e a rolagem.
- **`InputTransparent` antes de `Opacity`:** no Android, mudar `InputTransparent` troca a view por baixo e perde a opacidade posta antes no mesmo passo. Com animação o quadro seguinte corrige; com "remover animações", o escurecido ficava preto sólido. Valeu também para o `SnapSheet`.
- **Borda da tela no Android:** na navegação por gestos, arrastar dali é "voltar", e a gaveta do `FlyoutPage` não abre. O app pode reservar até 200 de altura por borda com `SetSystemGestureExclusionRects`, depois do layout da view nativa (veja `StyledFlyoutPage.KeepEdge`). O `SideMenu` em tela cheia aceita o arrasto a partir de qualquer ponto da metade esquerda.
- **`FlyoutPage`:**
  - É uma página inteira: abre com `Modal.PushAsync` e funciona por cima do Shell. O voltar fecha primeiro o menu.
  - No celular, `Split` nunca vale. Lado a lado, pôr `IsPresented` em falso lança uma exceção: confira `ShouldShowSplitMode`.
  - No Android, `BarBackgroundColor` não pinta atrás da hora: ali fica o `AppBarLayout`, na cor primária do tema (veja `PaintTop`).
- **Ícones da barra de status numa página modal** nascem brancos, porque a modal tem janela própria. Chame `Immersive.MatchBars()` no `OnAppearing` de toda modal que deixa as barras à vista.
- **De ponta a ponta:** `Grid` desvia das barras do sistema por padrão. Para o fundo ir até a borda, ponha `SafeAreaEdges` em `None` em cada `Grid` do caminho; o de dentro, com o conteúdo, é que desvia.
- **`SfNavigationDrawer`:** não converta um índice em `Transition`: a ordem do enum não é "por cima, empurra, revela". Use os nomes.
- **Rolagem dentro de um menu num card:** use `MenuScroll`. Ela só segura a rolagem da página quando a lista não cabe e o menu está à vista.
- **`ClipBounds` some a cada layout no Android:** o `LayoutViewGroup` do MAUI o zera sempre que é medido de novo, mesmo sem mudar de tamanho (sair do Apresentar, por exemplo). Quem recorta um `Grid` ou uma pilha na view nativa refaz o recorte depois do layout: `EdgeClip.AfterLayout`.
- **"Isn't responding" no Debug ao abrir o Lado a lado:** a primeira montagem trava a tela por 2,5 a 4,3 s (medido no emulador), e tocar nesse meio-tempo pode passar do limite de 5 s do Android. Num roteiro de testes, espere uns 7 s antes do próximo toque.

### Encontradas no mini player (28/12/2026)

- **Quem faz o quê:** a `PlayQueue` sabe a ordem das faixas; a `PlayerSheet`, o lugar de cada peça e o que cada gesto quer dizer; o `NowPlaying` desenha; o `TrackPlayer` liga os três ao `MediaElement`. Um `MediaElement` só, que troca de `Source`: por isso o som não para quando a tela muda.
- **`PlayQueue`, `PlayIntent` e `PlayerSheet` não usam MAUI** e entram nos testes por `Compile Include` com link.
- **`DragSurface` arrasta nas duas direções:** passe `DragAxis.Both` no construtor. O que tem arrasto próprio dentro dela (a forma de onda) fica de fora no `Takes`, pela posição.
- **Toque na própria `DragSurface`:** ponha o `TapGestureRecognizer` num filho, e não nela. No Android, o gesto do MAUI consome o evento antes do `OnTouchEvent`, e o arrasto não começaria.
- **Peça que muda de tamanho junto com o gesto** (a capa): uma view só, com `Scale` e `Translation` a partir do canto (`AnchorX` e `AnchorY` em 0). Não refaz o layout.
- **`MediaElement`:**
  - `MetadataTitle` e `MetadataArtist` vêm antes da `Source`. No Windows eles chegam aos controles de mídia do sistema.
  - Tecla de mídia e fone pausam por fora: o botão precisa ouvir o `CurrentState` (`PlayIntent`), mas sem piscar enquanto a faixa carrega.
  - No Android, o som **continua** quando se sai do app, sem nenhum botão à vista para parar, porque o serviço em primeiro plano está desligado. Toda tela com `MediaElement` chama `SoundOff.WhenAway` (`Lib/Theming/SoundOff.cs`), inclusive as de tela cheia: a página modal tem o próprio player. A revisão da câmera é a exceção: pausa no `OnAppStopped` e retoma na volta.
  - A pausa chega de 1,3 a 1,7 s depois de sair, junto com o `Window.Stopped`. Ao testar, espere uns 2,5 s.
  - O YouTube embutido se cala sozinho fora do app.
  - O clipe do catálogo não tem som: para testar, use um vídeo do aparelho e veja o estado com `adb shell dumpsys audio`.
- **Faixas do player:** `faixa_chuva_fina.wav` e `faixa_ultimo_trem.wav` foram sintetizadas por código para o catálogo, sem direitos de terceiros.

### Encontradas na marca d'água do PDF (28/12/2026)

- **PDFsharp travado na 6.2.4** (`[6.2.4]` no `Directory.Packages.props`): é a última estável MIT. Da 6.5 em diante a licença é AGPL, com um pacote de licença junto, e não entra no projeto. Ele traz o `System.Security.Cryptography.Pkcs` 8.0.1, com falha conhecida: por isso a versão dele também fica fixada aqui.
- **Quem faz o quê:** o `PdfMarkPlan` calcula onde a marca vai, em pixels na tela e em pontos no arquivo; o `PdfStamp` grava no PDF; o `PdfExport` escolhe entre manter o texto e virar imagem. `PdfMarkPlan` e `PdfStamp` não usam MAUI e entram nos testes por `Compile Include` com link.
- **A marca é contorno de letra, e não texto:** o `SKFont.GetTextPath` vira comandos de desenho do PDF. Assim ela não aparece na busca, na cópia nem na leitura em voz alta, e o PDFsharp não precisa de fonte (no Android ele exige um `IFontResolver`).
- **Página girada, recortada ou que não começa no zero:** a conta parte do que se vê (`/CropBox` dentro da `/MediaBox`, e `/Rotate`). O que a página já tinha fica entre `q` e `Q`, para a escala dela não chegar à marca.
- **PDF que já foi marcado:** cada marca tem o próprio nome nos recursos da página (`MarcaDagua`, `MarcaDagua2`...). Com um nome só, a segunda tomava o lugar da primeira e aparecia duas vezes.
- **PDF com senha ou com restrições não se deixa editar:** a cópia sai em imagem, e a tela diz o motivo. Antes de entregar a cópia com texto, o `PdfExport` a abre no leitor do sistema.
- **A troca entre as duas cópias aparece para quem usa:** com o texto, a marca pode ser retirada num editor de PDF; em imagem, não.
- **Conferir um PDF fora do app:** o `Windows.Data.Pdf` desenha a página pelo PowerShell 5.1, sem instalar nada.
- **No Windows, o `PdfDocument` do sistema segura o arquivo aberto até ser recolhido,** mesmo depois do `Dispose` do `PdfPages`. Nunca grave por cima de um PDF que o app abriu: o `PdfExport` põe cada cópia na própria pasta. O erro ("seção mapeada pelo usuário") só aparece na segunda vez.

### Encontradas nos favoritos e vistos (28/12/2026)

- **Quem faz o quê:** a `ComponentShelf` (Core) guarda favoritos e vistos em memória, avisa pelo `Changed` e grava depois; o `SqliteShelfStore` lê e grava; o `AppDatabase` é a única conexão com o SQLite, que se pede com `ConnectAsync()`. Dado novo para guardar entra assim, sem abrir outra conexão.
- **Mudou uma tabela, novo passo no fim de `DatabaseSteps`,** em SQL escrito ali: tabela nova, coluna nova, dado que troca de forma. O número de passos dados fica no `PRAGMA user_version`. Depois de um Release, os passos antigos não mudam mais. O `DatabaseTests` falha se uma classe tiver coluna que nenhum passo criou.
- **O que se faz antes de a leitura terminar vale mais que o salvo,** e cada gravação leva o estado de agora: toques seguidos na estrela terminam no último. A gravação espera a leitura: antes dela, a memória não sabe tudo o que está na linha e apagaria o resto.
- **O banco abre com `FullMutex` e WAL** (`AppDatabase`): é o que o sqlite-net recomenda para uma conexão só, e gravar não segura quem lê. Na abertura do app, o tema é lido primeiro, porque muda o que se vê; os favoritos, só depois da primeira tela.
- **Só ViewModel que vive o app inteiro assina o `Changed`** (Catálogo e Início). A do Detalhe é criada a cada visita: assinada, nunca seria solta. Ela lê a estante ao abrir.
- **A lista não muda embaixo da animação de volta:** o Hero pousa na linha tocada, e reordenar antes a tiraria do lugar. O Início e o Catálogo só se atualizam depois de `Hero.ReturnLength`.
- **No filtro de favoritos, tirar a estrela não tira a linha na hora:** ela sai na próxima vez que a página aparece ou o filtro muda. Assim dá para desfazer um toque errado.
- **Controle que se repete em cada linha de uma lista** precisa ser leve. A primeira estrela era um `Button`, um `Path` e mais invólucros: o pior quadro da rolagem dobrou, de 43 para 97 ms. Agora é uma `GraphicsView` só, com o `TapGestureRecognizer` nela mesma, que fica com o toque sem abrir a linha. No Windows há um `Button` transparente por cima, para o teclado e o foco.
- **Lista curta que muda de ordem** (`ProgressiveStack`): quem continua na lista mantém a própria view. O `BindableLayout` refaz todas.
- **Medir no emulador:** instalar um APK dispara a compilação do Android em segundo plano. Espere uns 20 s, desligue a rede (a Google Play se atualiza sozinha) e não rode duas medições ao mesmo tempo. Se tudo ficar lento, reinicie o emulador.
- **Comando assíncrono num botão que não deve apagar** (`AllowConcurrentExecutions = true`): no Windows, o botão que se desabilita perde o foco para o próximo campo, e a busca acendia sozinha.
- **`Shape.Fill` nulo no Android** não redesenha: a cor antiga fica. Use um pincel transparente.
- **As capturas por link também contam como visto** (`COMPONENTVAULT_START` no Windows, `--es start` no Android). No Windows, copie antes o `%LOCALAPPDATA%\User Name\tech.azincourt.componentvault\Data\componentvault.db3*` (com o app fechado, e os arquivos `-wal` e `-shm` junto) e devolva no fim.

### Encontradas no contraste do Vidro (28/12/2026)

- **O fundo é calculado, não medido na tela:** o `AmbientScene` tem o caminho das manchas em C# puro, usado pelo app e pelo teste. O `ThemeLight` (nos testes) percorre o ciclo inteiro, as 8 categorias e o dedo em 12 pontos, no celular e na janela larga, e acha a cor mais clara que pode aparecer atrás de um texto. Mexeu na luz, no movimento ou na paleta, rode o `ThemeContrastTests`: ele diz qual texto falhou, sobre qual fundo e por quanto.
- **Superfície nova em que se escreve** entra em `s_places`; fundo de estado, em `s_states`.
- **Os três temas passam de 4,5:1 em todo texto** (29/12/2026): direto no fundo, nos cards, nos fundos de estado e nas cores do código. No Claro e no Escuro, o texto secundário e o terciário ficaram mais fortes, e a luz laranja, mais fraca; no Escuro, o vermelho subiu para compensar.
- **`[math]::Max($m, 0.17)` no PowerShell** com `$m` inteiro devolve 0: declare `[double]$m`.

### Encontradas no fundo que reage e no botão copiar (28/12/2026)

- **Quem faz o quê:** a janela avisa onde está o dedo ou o mouse (`AmbientPointer`: a `MainActivity` no Android, `Attach` no Windows); o `AmbientPull` calcula quanto cada mancha pende, e o `AmbientTones`, que cor ela tem em cada categoria (os dois em C# puro, nos testes por `Compile Include` com link); o `AmbientBackground` lê tudo no quadro que já ia desenhar, sem evento e sem quadro a mais.
- **Mouse e toque da janela inteira, no Windows:** use o `InputPointerSource` da `ContentIsland`. O `PointerMoved` do elemento raiz só chega quando há algo desenhado sob o ponteiro: nas áreas vazias, nada. Quando o Windows toma o dedo para rolar, não vem `PointerReleased`: trate também `PointerCaptureLost` e `PointerRoutedAway`.
- **Cores por categoria:** `Tone` no `AmbientBackground`. São sempre os três pincéis da paleta, trocados de mancha. Não crie cor nova para uma categoria: o contraste do texto foi pensado para essas.
- **Até onde a luz vai:** com 26% do lado menor, as manchas se juntavam embaixo do dedo e clareavam o fundo atrás do texto. Ficou em 17%.
- **Botão que responde no lugar:** `controls:CopyButton` com `IsCopied` ligado ao modelo. São duas faces sobrepostas: trocar o texto do botão mudaria a largura e empurraria o que está ao lado. O clarão no trecho é o `controls:Flash.When`.
- **Aviso no pé da página, no celular:** precisa de margem para passar da barra de baixo (uns 104 px). O de cópia ficava atrás dela, e ninguém via.
- **Toque simulado no Windows sem mexer no mouse:** `InjectTouchInput`, montado inteiro em C# (o PowerShell não altera campo de estrutura aninhada). O `UP` precisa sair do mesmo ponto do último movimento, senão falha com erro 87 e o dedo fica preso na tela. Confira antes se o ponto é mesmo da janela do app (`WindowFromPoint`).

### Encontradas na barra que se recolhe (28/12/2026)

- **Quem faz o quê:** o `DockFold` decide (C# puro, nos testes por `Compile Include` com link); o `NavDock.Folding.cs` desenha, tudo a partir de um número só, `_folded`, de 0 a 1; o `ScrollRoom` lê da rolagem nativa quanto há de página para cima e para baixo.
- **Quando abre:** ao subir 12 px, ao tocar na cápsula, ao chegar à página ou voltar a ela, ao trocar de aba, e no começo e no fim da página, onde ela não cobre nada. Só recolhe se ainda faltarem uns 120 px até o fim, senão piscaria em páginas curtas.
- **Quando não se recolhe:** com o seletor de temas aberto e com o leitor de tela ligado (`Accessible.IsReaderOn`), porque ali rolar é percorrer a página item por item.
- **Só escala e opacidade:** a linha da barra é `Auto`. Mudar o tamanho dela, ou usar `IsVisible`, refaria o layout da página no meio da rolagem.
- **`Shadow` e animação não combinam no Android:** qualquer mudança dentro de quem tem `Shadow` (um filho que some ou desliza) refaz a sombra inteira, sem a GPU, e custou uns 30 ms por quadro, medido com o `atrace`. Ponha a sombra num fundo vazio, atrás do conteúdo, e anime os dois por fora (`NavDock.Floating`).
- **Toque numa peça encolhida:** a escala encolhe também a área de toque. A barra recolhida fica do tamanho da cápsula, e o toque ao lado chega à página sem `InputTransparent`. A cápsula, quando a barra está aberta, espera fora da tela.
- **Lista que encurta com um filtro:** a barra precisa abrir, porque não há mais o que rolar. O aviso de rolagem que chega nessa hora pode vir com `VerticalDelta` 0: não o descarte.
- **Leitor de tela no emulador:** `adb shell settings put secure enabled_accessibility_services com.google.android.marvin.talkback/com.google.android.marvin.talkback.TalkBackService` e `accessibility_enabled 1`. Ele pede para mandar notificações, e essa janela toma o foco: feche com o voltar. Para rolar com ele ligado, `adb shell input mouse scroll X Y --axis VSCROLL,-4`. No fim, apague a primeira opção e volte a segunda para 0.

### Encontradas no documento longo (29/12/2026)

- **Quem faz o quê:** o `DocRenderer` desenha os blocos; o `DocumentView` mostra um texto curto dentro de uma tela, montado de uma vez; o `DocumentList` (um `CollectionView`) mostra o arquivo inteiro e só monta o que aparece. Código e registro continuam no `CodeBlock`, em partes.
- **Busca, sumário e voz olham os blocos** (`DocText.Pieces`, `Headings`), e não a tela. A ordem dos trechos precisa ser a mesma em que o `DocRenderer` desenha: bloco novo entra nos dois.
- **O que a pessoa muda fica no `DocRenderer`** (tarefa marcada, código aberto): a linha que sai da tela é descartada.
- **Linha reusada aproveita os controles:** há um molde por tipo de bloco (`Templates`), e o `TryReuse` só troca o texto. Recriar o `Label` a cada linha atrasava 23% dos quadros numa rolagem bem rápida; reusando, 14 a 17% (e 3% no ritmo de leitura). O que ainda pesa é tabela, código e tarefa, desenhados do zero.
- **O Android descarta linhas da lista** e a view do MAUI continua existindo: ler qualquer coisa da nativa derruba o app (`ObjectDisposedException`). Confira com `NativeList.IsAlive`.
- **Mudar `Padding` dentro do `SizeChanged`** não aparece no Android até o próximo layout: adie com `Dispatcher.Dispatch`.
- **Comparar texto com `IgnoreNonSpace` é lento no Android** (segundos num livro). Use `DocText.Find`, que tira o acento de cada letra e compara direto.
- **Medir na tela, pelo `adb`:** o `dumpsys gfxinfo` não conta o giro. Compare capturas seguidas, com `accelerometer_rotation` em 0. Arquivo de teste some da lista de recentes do seletor se as capturas forem para o `/sdcard`: use `/data/local/tmp`.

### Encontradas na List, no FlexLayout e nos gatilhos (29/12/2026)

- **Linha que se escolhe:** estilo `SelectableRow` na raiz do template, com `theming:RowSelection.Mark` apontando para o elemento que aparece quando escolhida (`Lib/Theming/RowSelection.cs`), e `theming:RowSelection.HidesNative="True"` na `CollectionView`. Sem este último, o Windows desenha por cima a barra azul e uma segunda caixa de marcar.
- **Sem `PointerOver` no estilo de linha escolhida:** ele divide o grupo de estados com o `Selected`, e a saída do mouse devolveria a linha ao `Normal`.
- **Aviso de lista vazia fica fora da `CollectionView`,** num `Grid`, ligado à ViewModel. No Android, sem altura fixa, a lista vazia encolhe até zero e leva o `EmptyView` junto. No Windows, o de uma lista agrupada só aparecia às vezes, e o Catálogo ficava em branco.
- **`ScrollTo` só mira itens:** com `Start`, o cabeçalho do grupo fica escondido logo acima.
- **Exemplo de `FlexLayout`:** os blocos precisam de alturas diferentes. Com alturas iguais, `AlignItems` e `AlignSelf` mudam e nada se mexe.
- **`FlexLayout` que quebra, com `AlignItems=Stretch`:** só funciona com `AlignContent=Stretch`. Com qualquer outro valor, o MAUI dá tamanho zero aos itens, e eles somem. O exemplo do nível Base trava o seletor nesse caso.
- **`Grow`, `Shrink`, `Order` e `AlignSelf` mudados pelo código** não refazem o `FlexLayout`. Chame `((IView)flex).InvalidateMeasure()`.
- **`MultiTrigger` só compara igualdade:** não sabe dizer "tem texto". Sem código, um `DataTrigger` mostra um aviso no campo vazio, e a condição olha se o aviso sumiu (veja o `FormBasePreview`).
- **Antes de tirar itens escolhidos,** limpe a seleção com `UpdateSelectedItems([])`.
- **Testar o reordenar pelo `adb`:** `input motionevent DOWN`, uns 0,9 s de espera, vários `MOVE` e `UP`.

### Encontradas na animação Lottie (29/12/2026)

- **Quem faz o quê:** o `LottieView` toca e desenha; o `LottieClock` diz em que segundo está; o `LottieFile` lê o `.json` ou o `.lottie` e os trechos com nome; o `LottieTint` põe as cores do tema no JSON; o `LottieReader` é o único que entrega o JSON ao Skottie. `LottieClock` e `LottieFile` não usam MAUI e entram nos testes por `Compile Include` com link.
- **`Animation.Parse` e `TryParse` derrubam o app no Android** (SkiaSharp 3.119.4, falha nativa que o `try` não pega). No Windows funcionam. Leia por `SKData`, com o `LottieReader`.
- **A versão do `SkiaSharp.Skottie` acompanha a do `SkiaSharp`,** que chega pelas outras bibliotecas: suba as duas juntas.
- **SkiaSharp.Extended:** a documentação já fala em .NET 10, mas a versão do NuGet (3.0.0) é .NET 9 e não compilou no Windows. Por isso o controle é nosso.
- **Arquivo novo:** fica em `App/Resources/Raw`, com o nome `lottie_*.json`. Para seguir o tema, dê ao preenchimento ou ao traço o nome `tema:Chave`; o `LottieTests` confere se a chave existe.
- **Fim de trecho:** o último quadro de um trecho já é o primeiro do seguinte. O `LottieFile` para um triz antes.
- **App que some sem aviso no Android** (volta para a tela inicial) é queda nativa: `adb logcat -d -b events | grep am_crash` e as linhas `F DEBUG` do log dizem onde.

### Encontradas na tela Sobre (29/12/2026)

- **Biblioteca, letra ou mídia nova precisa de crédito** no `CreditList` (`Core/Services/Credits/Credits.cs`), com o nome do pacote em `Packages`. O `CreditsTests` falha se um pacote do projeto ficar de fora, e também se sobrar um que saiu.
- **Confira a licença na fonte,** na etiqueta da versão usada: o README dizia que a UraniumUI era MIT, e ela é Apache-2.0. O PDFsharp mudou de licença entre versões.
- **O texto da licença** fica em `Core/Resources/Licenses`, um por modelo, com `{copyright}` no lugar dos autores. As quebras de 72 colunas do original foram juntadas por parágrafo, porque partiam cada linha em duas no celular.
- **Rolagem da página no Windows:** ela recebe o foco primeiro e ganhava um contorno branco. O `FoldWith` desliga o contorno só nela.
- **Tempo dos quadros pelo `dumpsys gfxinfo <pacote> framestats`:** no Android 16 as colunas mudaram de posição. Leia o cabeçalho e ache `IntendedVsync` e `FrameCompleted` pelo nome.
- **Endereço externo** abre pelo `ILinkService`, que devolve falso quando não há navegador: mostre o endereço na tela.

### Encontradas na privacidade (29/12/2026)

- **Dado novo, permissão nova ou acesso novo à internet** pede revisão de `docs/politica-de-privacidade.md` e `docs/play-seguranca-dos-dados.md` na mesma mudança.
- **O Debug do Android ganha a permissão `INTERNET` sozinho; o Release, não.** Confira as permissões no APK de Release com `aapt2 dump permissions`. O manifesto já a declara: sem ela, os vídeos por link não carregavam no Release.
- **`INSTALL_FAILED_INSUFFICIENT_STORAGE` no emulador:** `adb shell pm trim-caches 4G` limpa só os caches. Confira o "Success" do `adb install`: se falhar, o app aberto é o antigo.

### Encontradas na revisão visual (30/12/2026)

- **O nível Base precisa sair cru no Android.** Os controles nativos pegam a cor de destaque do tema do app, que é a da marca. O `colors.xml` guarda a cor de fábrica (azul), o `BrandColors` (`styles.xml`, posto na `MainActivity`) põe a da marca por cima, e o `controls:NativeLook` devolve a de fábrica ao que está dentro dele: o `PreviewHost` embrulha todo preview `.base`. O botão e a caixa de marcar leem direto do `colors.xml`, porque o MAUI embrulha o contexto deles de novo.
- **`LineHeight` quer dizer uma coisa em cada sistema:** no Windows, múltiplo do tamanho da letra; no Android, da altura natural da linha (1,26 na Plus Jakarta). O `LineSpacing` faz o Android seguir o Windows. Num `Span`, use `LineSpacing.ForSpan`.
- **A Plus Jakarta Sans tem o espaço alargado** de 0,17 para 0,25 da letra: as palavras quase se colavam. A licença permite, e o crédito avisa. Ao trocar o arquivo, refaça; o `LookTests` falha e diz como.
- **Degradê muito transparente forma anéis:** cada canal de cor pula de nível num raio diferente. As manchas do fundo são imagens com ruído fino (`AmbientGrain`, feitas uma vez por tema e reaproveitadas), postas direto na view nativa (`AmbientLight`).
- **Seta sobre uma faixa que rola:** o conteúdo some antes dela (`EdgeFade`). Não estreite a rolagem para abrir espaço, porque o toque treme.
- **O componente abre no Base** (decisão do dono): a pessoa começa no controle cru e vai vendo cada nível melhorar. Não troque para o Custom.
- **Ordem do Início** (decisão do dono): abertura, o bloco dos níveis, vistos por último, favoritos e recentes. O bloco dos níveis explica o app, e por isso vem antes do que é de cada pessoa.
- **Filtros do Catálogo por categoria,** e não por nível: todo componente tem o Custom e quase todos têm o Base, então a lista mal mudava.
- **Tamanho de letra e raio vêm do `Tokens.xaml`:** 48, 34, 26, 19, 16, 15 (botão e aba), 14 e 13; raios 6 (selo), 10 (controle e bloco pequeno), 14 (campo, painel e aviso) e 20 (card, palco e folha), e metade da altura em botão e pílula. Os exemplos seguem a mesma escala desde 31/12/2026, menos o nível Base, que é cru.
- **Alvo de 44 no celular,** mesmo quando o desenho é menor: o toque fica num `Grid` de 44 em volta (filtros do Catálogo, pontos do Apresentar). Os botões pequenos têm 36 só no Windows.
- **Um marcador só nas listas de texto:** `controls:BulletLabel`.
- **Opção escolhida num trilho `SurfaceAlt`:** use `SegmentPill`. Com `Surface`, ela sumia no Vidro.
- **Apresentar em tela grande:** a moldura inteira é ampliada por `Scale`, até 1,8 vez, e só ao trocar de nível ou de tela. Se crescesse junto com o conteúdo, mudaria de tamanho debaixo do dedo. O arrasto continua certo dentro dela.
- **Exemplo mais alto que a tela, no Apresentar:** a moldura rola por dentro (`OverflowPanel`). O conteúdo vai até a borda dela, esmaece ali, e uma seta diz que há mais. O respiro é margem do `PreviewHost`, e não `Padding` da moldura: com ele por fora, a última linha saía cortada ao meio e parecia defeito (visto pelo dono em 30/12/2026). Ele já nasce no XAML: posto só no code-behind, o exemplo aparecia por um instante colado na borda.
- **Faixa horizontal que não cabe** esmaece na ponta sozinha, no Android (`StripFade`, para toda `ScrollView` horizontal). Fila de itens precisa estar numa `ScrollView`: a dos Stories não estava, e o quinto era inalcançável no celular.
- **`LinearGradient` com duas cores em `int`** escolhe a versão de cor longa, que só existe do Android 10 em diante (aviso CA1416). Passe as cores numa lista.
- **`Fit.MaxWidth` mede quem contém o elemento.** Numa célula de `Grid`, isso é a linha toda, e o cartão do Formulário passava por cima dos campos: ponha um `Grid` em volta.
- **Cores da Syncfusion:** são mais de 600 chaves, uma por estado de cada controle, tiradas de poucas famílias do Material 3. O `SyncfusionColors` traduz cada família para a nossa paleta ao trocar de tema. Para mudar uma só, ponha a chave dela nas três paletas ou, para um controle, nos `Resources` dele. Os gráficos ficam de fora. O fundo branco do `SfCircularProgressBar` sai com `BackgroundColor="Transparent"`.
- **Ícones:** ficam no Fluent (`MauiIcons`). A fonte inteira tem 1,7 MB, num APK de quase 50, e o próprio pacote é um exemplo do catálogo, então trocar por uma fonte só com os usados pouparia pouco. O Fontello serve para um ícone que o Fluent não tenha: confira a licença da coleção e ponha o crédito.
- **Conferir as 210 versões no emulador:** uns 9 s por foto no Debug, perto de 40 min com o Escuro. Rode em segundo plano, com o APK inteiro instalado (`adb install -r`), porque o emulador religado pode voltar com o antigo.
- **Ícone de satélite na barra de status do emulador:** é falta de rede. Ligue o wifi e os dados antes do modo de demonstração.
- **Ícone de botão segue a cor do texto** (`ButtonIconColor`): a cor escrita no `ImageSource` é lida uma vez só, e ao trocar de tema com a tela aberta o ícone sumia. Não mude a cor do ícone durante a carga: ela pede outra, uma cancela a outra, e o botão fica sem ícone.
- **`DynamicResource` dentro de `{mi:Fluent IconColor=...}` nunca é resolvido:** o ícone sai branco ou preto, a cor padrão da biblioteca. Num `Button` não se nota, porque o `ButtonIconColor` põe a do texto. Em outro controle, como o `SfButton`, use `StaticResource`: o exemplo de biblioteca é montado de novo a cada troca de tema.
- **Ícone em exemplo** entra onde ajuda a reconhecer a ação (excluir, compartilhar, tirar foto), e não em todo botão. No Fluent, `Navigation20` é o de menu (três linhas), e o de rota é o `Directions20`. Confira o prefixo do XAML: em alguns arquivos `mi` é o `MauiIcons.Core`, e o erro só aparece ao abrir a tela.
- **Botões da janela no Windows** ficavam azuis sem foco: o `TitleBarOverlay` os pinta com a tinta da paleta.
- **Emulador com a tela congelada:** se o relógio da barra parar, as capturas repetem o último quadro. Reinicie. Um "isn't responding" antigo também fica por cima de tudo: `adb shell am broadcast -a android.intent.action.CLOSE_SYSTEM_DIALOGS`.
- **Emulador sem janela** (`-no-window`): ligue com `-gpu host`, senão as capturas saem em branco. Numa rodada longa, `adb shell svc power stayon true` (e `false` no fim), porque a tela apagada sai preta.
- **Foto no meio do movimento não é defeito:** no Debug, o primeiro desenho depois de girar a tela dura segundos, e a faixa dos níveis ainda rola depois do `ready`. Já foram anotados dois defeitos que não existiam assim. Antes de anotar, tire várias fotos em sequência ou espere uns 4 s.

### Encontradas no painel lateral (30/12/2026)

- **Foco que ninguém pediu:** quando a página troca e o que tinha o foco some, o Windows o entrega ao primeiro controle da janela, que é do painel, e a busca acendia sozinha. O `SidePanel` recusa no `GettingFocus` o foco sem direção (`Direction == None`) que não veio do mouse, do Ctrl F nem do menu de uma categoria. O `InputDevice` não serve para distinguir: repete o último aparelho usado.
- **`RefusesInitialFocus` do `VaultTextField`** recusa qualquer foco no primeiro segundo. Quem pede pelo código usa `FocusInput()`, que tem passagem.
- **O Shell não aceita uma navegação no meio de outra.** No painel dá para clicar mais rápido que a troca de página: o `ShellNavigationService` guarda só o último pedido.
- **O Shell entrega de novo o link da página quando uma modal fecha:** por isso a troca feita pelo painel não passa pelo `OnNavigatedTo`, que ignora o link repetido.
- **Lista com `BindableLayout`** monta tudo de uma vez: a categoria fechada entrega uma lista vazia (`VisibleItems`), e não itens escondidos.
- **Linha clicável no Windows:** um `Button` por baixo e o desenho por cima, com `InputTransparent` (`PanelRow`). Um `TapGestureRecognizer` sozinho não recebe o Tab nem o Enter; hoje o `Accessible` dá os dois a ele.
- **`TitleBar` do MAUI:** o que vai no `LeadingContent` recebe cliques sozinho, sem `PassthroughElements`.
- **`#if WINDOWS` no que usa a janela nativa:** o App compila também para Android. O build do Windows não acusa o que falta lá.

### Encontradas no mouse e no menu do Windows (31/12/2026)

- **A UraniumUI põe um handler próprio em todo `Button` do app,** e ele quebrava a navegação ao fechar uma página com o mouse em cima de um botão (Alt ←). O `UseVaultDesignSystem` devolve o do MAUI. Ao atualizar a biblioteca, confira se ainda vale.
- **`CollectionView` no meio da página:** use `controls:CenteredColumn`. Com a margem calculada no `SizeChanged`, a lista se media duas vezes a cada mudança de largura.
- **Foco no `SfButton`:** a cor de foco dele ficava depois do clique e parecia "ligado". O `SyncfusionColors` tira essas chaves.
- **Cor do `Switch` em página fora da tela:** se o tema muda enquanto ela está por baixo de outra, o Windows devolve o interruptor com as cores do sistema. O `KeepSwitchColors` (`VaultHostingExtensions`) as põe de novo na volta. Botão e campo não sofrem disso (conferido); com outro controle nativo colorido numa página que fica por baixo, confira.
- **Campo que escreve em si mesmo ao perder o foco:** ao sair da página com o cursor nele, o MAUI solta o controle nativo e só depois avisa que o foco acabou. Mudar o `Entry` nessa hora dava erro, e a página não saía da tela. O `QuietEntryHandler` ignora a mudança, em todos os campos. O `Editor` não tem esse ajuste: se um deles passar a escrever ao perder o foco, faça igual.
- **Testar sem atrapalhar o dono:** com o app dele aberto pelo Visual Studio, copie o projeto para outra pasta, sem `bin` nem `obj`, e compile com `-p:ApplicationId=tech.azincourt.componentvault.teste`: o banco e as preferências ficam separados. Na cópia, nunca abra `present=true`: vai para tela cheia no monitor dele.
- **Mouse simulado:** `WM_MOUSEMOVE` por `PostMessage` não chega ao WinUI. Para fotografar um destaque, chame-o pelo código. A mãozinha só se confere com um mouse de verdade.
- **O link de testes** aceita `menu`, que abre e fecha o painel, e escreve o erro no `.pronto` quando a tela não abre.

### Encontradas no teste com mouse de verdade (01/01/2027)

Os 19 pontos que faltavam no Windows foram conferidos, com o computador liberado pelo dono.

- **O que a moldura esconde ainda recebe o clique, no Windows:** o recorte do `Border` é só de desenho. No menu lateral recolhido em ícones, o resto do menu, invisível, ficava com o clique dos botões do conteúdo. O `Clip` nativo (`UIElement.Clip`) vale também para o mouse (veja `SideMenu.KeepClicks`). Acionando o toque por dentro, o defeito não aparece: só com um clique de verdade.
- **Destaque maior que o desenho:** quando a área clicável é mais larga que o que se vê, o destaque do mouse passa da borda. Dê à área a mesma margem do desenho, e o raio dele em `PointerCue.Radius` (veja a barra do `NowPlaying`).
- **Número dobrado no campo da Syncfusion** ("112200" no lugar de "120") é só da tecla simulada por `PostMessage`. Com o `SendInput`, sai certo.
- **Mouse e teclado de verdade por código:** `SendInput`, com a janela na frente e o computador livre. Antes de clicar, confira com `WindowFromPoint` que o ponto é do app, e pare se o mouse não estiver onde o roteiro o deixou: é a pessoa usando.
- **Conferir sem o mouse o que não é gesto:** numa cópia do projeto, o `App.DevLink.cs` pode receber comandos que acionam os botões e os toques por dentro, com a janela atrás de todas. O estilo `WS_EX_NOACTIVATE`, posto no `OnWindowCreated`, impede a janela de tomar a frente ao abrir.
- **Link de testes logo depois de fechar o menu de uma categoria** (painel só com ícones, Esc e, em menos de 1 s, o link): o app caiu duas vezes, com `COMException` 0x80004005, sem pilha. Com 3 s de espera, não caiu. Trocando de tela com cliques e atalhos, em umas dez tentativas, também não. A causa não foi encontrada.

### Encontradas na memória do Android (01/01/2027)

No Release, depois de 163 telas abertas em seguida, o app ocupava 905 MB e continuava subindo; agora fica em torno de 500 MB a partir da centésima. Quase nada estava preso: era lixo que o .NET não recolhia. Abrir uma tela leva o mesmo tempo de antes.

- **Quem recolhe é o `MemoryCare`** (`Platforms/Android`): cada tela vive metade no .NET e metade no Android, e a coleta automática só enxerga a metade pequena. Ele pede a coleta quando há umas 4.000 referências novas e ninguém toca na tela há 0,9 s. Ela segura a tela por uns 0,15 a 0,2 s, a cada quatro telas.
- **`ScrollToAsync` numa rolagem que ainda não foi desenhada** prendia a página para sempre se a pessoa saísse em menos de 4 s. É defeito do MAUI 10.0.130: o `LayoutWaiter` se pendura na janela e não consegue sair. O `PendingScroll` o substitui em toda rolagem do app.
- **Toda view da Syncfusion ficava registrada no serviço de acessibilidade do Android,** e o `SfPopup` levava a página junto. O `SyncfusionRelease` deixa o registro valer só enquanto a view está na tela. O leitor de tela continua lendo os controles dela, ligado antes ou depois de a tela abrir.
- **Ao atualizar o MAUI ou a Syncfusion,** veja se os dois ajustes ainda são necessários.
- **`View.Post` numa view que nunca chega à tela** não roda e fica guardado para sempre numa lista do .NET para Android. Use o `Dispatcher`.
- **Achar o que fica preso:** `--es leak '<variantes ou rotas>' --es times 2` no link de testes (`LeakHunt.cs`, que explica as opções). Ele abre cada exemplo, sai, coleta e diz o que continua vivo e quem segura (`LeakPath.cs`). `--es times 0` imita o uso de verdade, sem forçar a coleta.
  - Teste a rota de verdade (`component?id=...`), e não só o exemplo solto: os dois vazamentos só apareciam nela.
  - "Sem caminho pelo .NET" quer dizer que quem segura está no Android: `am dumpheap`, `hprof-conv`, e procure a partir das raízes que não são JNI.
  - Para medir no Release, compile com `-p:MemoryProbe=true`.
- **Emulador só para medir:** ligado com `-read-only`, ele não grava nada no seu, e dá para abrir dois ao mesmo tempo (`-port 5556`). Para comparar duas versões, rode uma em cada um, juntas.

### Encontradas no leitor de tela (30/12/2026)

- **Quem faz o quê:** o MAUI só sabe dizer nome, dica e título. O `Accessible` (`Lib/Theming`) diz o resto, no Android e no Windows: papel, estado, valor, ações e o que está por cima. As palavras saem do `AccessibleText`, em C# puro, nos testes por `Compile Include` com link.
- **Tudo que tem um toque já é botão,** sem declarar nada. Só diga quando for outra coisa:

  | No código | Quando |
  |---|---|
  | `Accessible.Role` | `Tab`, `Choice` (uma entre várias), `Check`, `Toggle`, `Slider`, `Image`, `Link` |
  | `Accessible.IsOn`, `IsOpen`, `State` | ligado, escolhido ou marcado; aberto ou fechado; ou uma frase curta ("página atual") |
  | `Accessible.SetRange` | o que se arrasta para ajustar: diz o valor e aceita passos |
  | `Accessible.SetActions` | o que é gesto (deslizar, segurar, link no meio do texto): entra no menu de ações |
  | `Accessible.SetActivate` | controle que trata o toque sem um `TapGestureRecognizer` |
  | `Accessible.IsLayer` | diálogo, menu ou folha por cima do resto; o fundo que fecha leva `IsWayOut` |
  | `Accessible.IsGroup` | no Windows, opções que o Tab visita uma vez só, com as setas por dentro |
  | `Accessible.IsFirst` | cabeçalho que flutua sobre a rolagem, no Windows: declare-o antes dela, com `ZIndex="{OnPlatform WinUI=0, Default=1}"` |
  | `Accessible.ReadAfter` | ordem de leitura entre elementos soltos, como o leque de um botão flutuante |
  | `Accessible.NameField` | campo de texto: rótulo e erro lidos juntos |
  | `Accessible.AnnounceWhenStill` | contar o que mudou quando a pessoa para de digitar |
  | `Accessible.Hide` | enfeite |

- **Trocar de página:** todas moram na mesma janela, e o TalkBack não percebia a troca. O `AppShell` chama `Accessible.Leave` ao sair e `Accessible.Arrive` ao chegar: o foco vai para o título (`HeadingLevel` 1) ou, na volta, para onde a pessoa estava. Página nova precisa de um título com `PageTitle` ou `Display`. Dentro da página, quem abre por cima sem ser um `IsLayer` usa `StepInto` e `StepOut` (veja o `SideMenu`).
- **O nome diz só o quê.** O estado vai no `IsOn`, e não no nome ("Lanterna acesa" virando "apagada" soa como outro botão), e "toque para" não entra: com o leitor, ativar é toque duplo, e ele mesmo avisa. Os testes conferem o nome dos controles, o dos toques no XAML e essa regra.
- **Toque que só serve de escudo** (segurar o toque para não passar ao fundo) precisa de `AutomationProperties.IsInAccessibleTree="False"`, senão vira um botão sem nome.
- **O MAUI esconde e não devolve no Android:** `ExcludedWithChildren` de volta a falso deixava a tela muda para sempre. O `Accessible.Register` conserta.
- **Sombra e `InputTransparent` põem uma segunda view por fora,** e era ela que recebia o foco, sem nome. O `TidyContainer` a esconde.
- **`GraphicsView` surdo no Android:** ele fica com o aviso de "dedo por cima" e não o repassa, e o TalkBack só achava um controle desenhado deslizando, nunca pelo toque. O `HeardGraphicsView` conserta para todos.
- **Fundo invisível também segura o dedo:** o escuro de um menu fechado, mesmo com `InputTransparent`, tapava o que estava embaixo. Com o leitor ligado, ele sai com `IsVisible`.
- **Uma view pode ter mais de um `TapGestureRecognizer`:** a linha do Catálogo tem um só para a animação. Quem ativa pelo leitor ou pelo Enter precisa acionar todos (`Accessible.Tap`).
- **Tab no Windows segue a ordem dos filhos,** e o `ZIndex` do MAUI troca essa ordem: o cabeçalho do Detalhe vinha depois do conteúdo. O `TabIndex` não resolve, porque não vale para painéis.
- **Lista no Windows:** quem recebe o Tab é a moldura nativa da linha, e o Enter não fazia nada. Ela agora responde pela linha (`GiveToList`), desde que a linha seja a raiz do template, ou filha direta dela.
- **O que some sozinho** (botões do vídeo, barra que se recolhe) espera quando `Accessible.IsReaderOn`.
- **Botões da Syncfusion** dizem "ButtonDouble tap to activate", em inglês: o texto está dentro da biblioteca, e não há como trocar.
- **Ler a árvore sem o TalkBack:** `adb shell uiautomator dump --compressed` mostra o que o leitor encontra. Só funciona com as três escalas de animação do sistema em 0, porque ele espera a tela parar. Com `wm size 1080x6400` cabe a página inteira. Ele não mostra a ordem de leitura: essa, só com o TalkBack.
- **Ordem de leitura:** o TalkBack lê primeiro o que começa mais alto na tela e, no empate, o maior. Uma rolagem que passa por trás do cabeçalho leva 1 de margem em cima, senão o conteúdo é lido antes do título. O `ReadAfter` numa rolagem inteira não serve: ela entra no meio do cabeçalho.
- **Nunca troque o delegate de acessibilidade de uma rolagem ou lista nativa:** ele diz que ela rola. Sem ele, o TalkBack lia a página inteira como um texto só. O `Accessible` só põe o dele em quem tem algo a dizer (`Speaks`).
- **Barra ou cabeçalho por cima da rolagem:** para o TalkBack, o item atrás deles está à vista. Com o leitor ligado, a página termina onde a barra começa (`NavDock.StandClear`), e a `GestureAwareScrollView` desconta o cabeçalho.
- **Testar o teclado no Windows sem tomar a frente:** `WM_SETFOCUS` e depois `WM_KEYDOWN`/`WM_KEYUP` por `PostMessage` na janela filha `InputSiteWindowClass`, e a captura por `PrintWindow`. O dono usa o computador durante os testes. Não aperte Apresentar assim: o app vai para tela cheia no monitor dele.
- **Usar o TalkBack no emulador:**
  - O que ele fala aparece na tela com "Display speech output", em TalkBack, Advanced settings, Developer settings (`am start -n com.google.android.marvin.talkback/com.android.talkback.TalkBackPreferencesActivity`, com ele desligado).
  - O `input swipe` do `adb` passa por fora dele e chega direto ao app. Use o `uinput -`, que cria uma tela de toque de verdade: `register` com `ABS_MT_POSITION_X/Y`, `TRACKING_ID` e `BTN_TOUCH`, e o gesto em oito passos de 12 ms. Espere uns 2 s antes do primeiro toque, senão ele se perde.
  - Se só as DLLs mudaram, o `-t:Install` não reinicia o app: `am force-stop` antes de conferir, ou se testa o código antigo.

### Gerais


- **No MAUI, um `Brush` só pode ter um pai.** Pincel de paleta compartilhado entre várias views some na segunda tela. Clone o pincel por instância.
- **`BoxView` ignora `Background` em degradê.** Use `Grid` ou `Border`.
- **Na Lib, o XamlC em Release não resolve os namespaces `http://` das libs.** Use `clr-namespace:...;assembly=...`. No Sharpnado, o assembly se chama `Maui.Tabs`.
- **Atualização de tema a partir de thread de fundo:** use `Application.Current.Dispatcher.Dispatch`. O `MainThread.BeginInvokeOnMainThread` falha na abertura do Windows com "Unable to find main thread".
- **Abas do Shell escondidas (`TabBarIsVisible=False`) não trocam de conteúdo no Windows:** o Shell muda de rota, mas a tela fica na aba anterior. Por isso não há `TabBar`, só páginas empilhadas.
- **`SizeChanged` de um layout dispara antes de os filhos serem posicionados.** Para ler `X`/`Width` dos filhos, adie com `Dispatcher.Dispatch`. Para pílula ou sublinhado que desliza até o item selecionado, use `Lib/Controls/SlidingIndicator.cs`, que já trata isso (usado na barra, nas abas, no seletor de nível e nos chips Custom).
- **Pílula que nasce no canto:** diga o alvo ao `SlidingIndicator` (`JumpTo`) já na montagem, antes do primeiro layout, e ele se põe no lugar antes do primeiro desenho. Se o alvo só chega no `Measured`, a tela aparece por um instante com a pílula sobre o item errado: era o que se via na barra ao girar o celular.
- **Numa rota com várias páginas (`catalog/component`), o Shell insere as de baixo na pilha só depois que a de cima carrega.** O `CurrentState` também pode estar atrasado no `Loaded`. Confira de novo no `Shell.Navigated` (veja `NavDock.UpdateSectionFromStack`).
- **`FlexLayout` não conta `Margin` dos filhos ao medir** e corta os itens embaixo. Dê o espaço com um `Grid Padding="0,0,8,8"` em volta de cada item. Percentual em `FlexLayout.Basis` não funciona no Windows: calcule a largura no code-behind, ou use o `MasonryLayout` (veja a aba Lado a lado).
- **Medido em uma linha e desenhado em duas:** quando o conteúdo cabe por um triz, o Android arredonda a largura entre medir e desenhar. No `FlexLayout`, a segunda linha cobre o que vem embaixo; num `Label`, ela some. Para uma fila que quebra, use o `FlowLayout`, que desenha com a mesma conta da medida. Num rótulo, use uma frase que não fique no limite da largura.
- **Larguras responsivas, nunca fixas.**
  - **`MaximumWidthRequest` engana:** com `HorizontalOptions="Fill"` ele centraliza o elemento; com `"Start"` o elemento encolhe até o conteúdo.
  - **`WidthRequest` fixo estoura** em telas e cards estreitos. O mesmo preview aparece no card da aba Lado a lado, que é mais estreito.
  - **Previews ocupam a largura toda do card**, como os Base. Não limite a largura do bloco raiz nem dos blocos de dentro: um bloco estreito deixa um vazio só à direita, e centralizado ele fica flutuando no meio. O dono achou as duas formas estranhas.
  - **Use `theming:Fit.MaxWidth="N"`** (`Lib/Theming/Fit.cs`) só para o que é pequeno por natureza (campo de data, campo de tags, tile). O elemento ocupa o espaço até N, encolhe quando falta espaço e fica à esquerda.
  - **Exemplo do tamanho de um celular** (uma folha, um cartão, uma roda) ganha ao lado um guia de estados: `GuidedExample` e `StateGuide` (`Lib/Showcase/StateGuide.cs`, escolha do dono em 31/12/2026). Ele preenche o vazio à direita e dá ao mouse o que no celular se faz com gesto.
    - Ele só entra quando sobram 240 px ao lado do exemplo. A conta é com a largura dele, e não com a da janela: na aba Lado a lado e no celular em pé ele não aparece, e as linhas nem são montadas.
    - Cada linha leva o exemplo até um estado (`Picked`), e quem acende a linha é o exemplo (`Selected`), também quando a pessoa arrasta ou toca nele. O controle precisa avisar que mudou.
    - O guia fica fora dos marcadores de snippet. A legenda que diz o mesmo que ele vai no `Replaces` e some enquanto ele está à vista.
  - **Itens soltos estreitos** (um tile, um card pequeno) viram grade com colunas `*` (`OnWidth`), em vez de largura fixa.
  - **Para itens lado a lado**, use um Grid com colunas `*` e `OnIdiom` (uma coluna no celular), e não larguras fixas.
- **No Release, o XamlC descarta todo recurso embutido que termina em `.xaml`.** Os fontes dos snippets entram por um alvo no `ComponentVault.Lib.csproj`, com o sufixo `.src`, que o `EmbeddedSnippetSource` tira. Os testes leem do disco e não pegam esse caso: confira a aba Código num build Release.
- **Controles nativos do Windows dentro dos campos do design system:**
  - O `Strip` (em `VaultHostingExtensions`) zera o espaço interno e deixa transparente.
  - O `TimePicker` precisa de cerca de 242 px de largura; espremido, corta os dígitos.
  - O `CalendarDatePicker` lança `COMException` com algumas chaves de cor, por isso cada chave fica num try/catch, e o ícone nativo some pelo nome no template.
  - No `Picker`, o `Title` vira cabeçalho no Windows e é trocado pelo texto de exemplo.
- **O estilo `Body` tem `LineHeight` 1,45:** numa linha única ao lado de um valor ou ícone, ele desce alguns pixels. Use `LineHeight="1"` e `VerticalOptions="Center"`.
- **Voltar do Shell duplicado:** nas páginas empilhadas, use `Shell.BackButtonBehavior IsVisible="False"`. O voltar é o da `NavDock`.
- **Shell:** resolva o `AppShell` em `CreateWindow`, não no construtor do `App`, porque os recursos do `App.xaml` ainda não existem lá. Use `Title=""` nas páginas para não duplicar o título na barra.
- **Barra de título do Windows por cima da página:** o MAUI reserva a altura da `TitleBar` com uma margem no `ContentGrid` do Shell (o que fica dentro do `ContentRoot`; há outro `ContentGrid`, no painel lateral). O `App/Controls/TitleBarOverlay.cs` zera essa margem a cada passada de layout, deixa a barra transparente e com o título por cima. Página nova precisa de duas coisas:
  - `Padding="{DynamicResource TitleBarInset}"` no Grid raiz;
  - `Margin="{DynamicResource TitleBarBleed}"` no `AmbientBackground`.

  Em tela cheia (modo Apresentar), `TitleBarOverlay.SetVisible(false)` zera os dois. A transição Hero desconta o padding do Grid raiz ao posicionar as cópias.
- **`CollectionView` com `MaximumWidthRequest` corta itens no Windows.** A margem é calculada no `SizeChanged` da página (veja `CatalogPage.xaml.cs`).
- **`CharacterSpacing` muito negativo cola as palavras** na Plus Jakarta. O limite seguro é -0.4.
- **Windows + UI Automation/Narrador derruba o app em páginas com `ScrollView`.** É bug do framework (ver README). Por isso, não automatize cliques via UIA.
- **UraniumUI nos temas escuros:** o cabeçalho padrão do `TabView` usa cores do Material que somem no Escuro e no Vidro. Use `TabHeaderItemTemplate` com `x:DataType="material:TabItem"` (`Title`, `IsSelected` e `Command`). No `AutoCompleteTextField`, o ícone fica desalinhado do texto; prefira sem ícone.
- **Campo da UraniumUI:** use o estilo `UraniumField` (`Resources/Theme/UraniumFields.xaml`, junto aos `Resources` do exemplo) e o `TextColor` no próprio campo. Sem isso, a dica sai pequena, num cinza que some no escuro.
- **Plugin.Maui.Calendar:** `Culture` é `CultureInfo` (defina no código). Um estilo próprio nas setas (`PreviousMonthArrowButtonStyle`) substitui o da lib inteiro, inclusive o texto da seta: inclua um `Setter` de `Text`. Dias com evento usam `EventIndicatorTextColor`, não `DeselectedDayTextColor`.
- **Microcharts:** registre com `UseMicrocharts()`. Ele desenha com SkiaSharp e não enxerga as fontes do MAUI: passe `VaultHostingExtensions.Typeface` e as cores como `SKColor`, e refaça o gráfico no `ThemeColors.PaletteChanged`.
- **Syncfusion Toolkit** (`Syncfusion.Maui.Toolkit`, MIT, registrado com `ConfigureSyncfusionToolkit()`):
  - No XAML da Lib, use `clr-namespace:Syncfusion.Maui.Toolkit.<Área>;assembly=Syncfusion.Maui.Toolkit`.
  - Várias propriedades documentadas são internas (`HoveredBackground`, `FocusedStroke` e `SeparatorColor` do OTP) ou fogem da convenção (`SelectedSegmentTextColor`). Algumas o XamlC barra; outras só quebram ao abrir a tela ("Attempt to access field ...Property failed"). Antes de usar uma propriedade, confira por reflexão se o setter é público.
  - Cores de foco, seleção e hover vêm das chaves globais `Primary*` (`PrimaryBackground`, `PrimaryBorderFocused`...), sobrescritas no `Colors.xaml` com o Cayenne. Sem isso, a lib sai no roxo do Material 3.
  - No `SfChip`, `IsSelected` não é definível no XAML: selecione pelo grupo (`SelectedItem`) no código.
  - O `SfChipGroup` só passa o estilo (`ChipCornerRadius`, `ItemHeight`, letra, X de remover) aos chips que ele mesmo cria, pelo `ItemsSource`. Escritos um a um em `Items`, eles ficam de fábrica, sem aviso. `ChipPadding` é a margem entre eles. Para poder remover, a lista precisa ser uma `ObservableCollection`: um `x:Array` tem tamanho fixo. Depois do primeiro toque, o grupo passa a usar as chaves `SfChipGroupNormal*` do tema, que vencem as cores escritas nele: elas estão no `s_states` do `SyncfusionColors`. Ao conferir um controle da Syncfusion, toque nele antes da foto.
  - **Tema da lib:** o `VaultThemeManager` põe um `SyncfusionThemeResourceDictionary` no início dos recursos, `MaterialLight` no Claro e `MaterialDark` no Escuro e no Vidro. Sem isso, a lib usa sempre o claro e o texto some nos temas escuros (o calendário ficava ilegível).
  - Tipos que o XAML não converte: `SfButton.DashArray` é `float[]` (defina no código) e `SfButton.Content` é um `DataTemplate`. O `Stroke` do `SfTextInputLayout` é uma cor, não um pincel.
  - Estados que a chave de tema não alcança (erro do `SfTextInputLayout`) vão pelas propriedades do controle: `ErrorLabelStyle` e `HintLabelStyle` são `Element` e aceitam `DynamicResource`.
  - No `SfCalendar`, `MonthView.HeaderView.TextFormat="ddd"` mostra os dias da semana com três letras.
  - Num formulário, o `SfNumericEntry` e o `SfNumericUpDown` vão dentro do `SfTextInputLayout`, que lhes dá o contorno, o rótulo e a ajuda dos outros campos. Soltos, no Windows, saem com o contorno do sistema.
  - O `SfSegmentedControl` usa largura fixa por segmento e se centraliza. Para ocupar a linha, use `VisibleSegmentsCount` igual ao número de itens; mudar o `SegmentWidth` pelo código não pega.
  - Ele traz um WebView2 que pede o `WinRT.Runtime` 2.3.1. Por isso o `Directory.Build.props` fixa o `WindowsSdkPackageVersion` em 10.0.19041.86; sem isso, o build avisa (MSB3277).
  - Origem no catálogo: `ComponentOrigin.Syncfusion`, nível `Library`, `PackageId = "Syncfusion.Maui.Toolkit"`.

## Skills do projeto

Ficam em `.claude/skills`, só texto, cada uma com a licença do autor. **As regras deste arquivo valem mais que as delas.**

| Skill | Quando usar |
|---|---|
| `grill-me` | O dono pede: perguntas para fechar um plano antes de fazer. Usa a `grilling`. |
| `impeccable` | Revisão visual (crítica, contraste, tipografia, acabamento). |
| `apple-design`, `gestures` | Movimento e gesto: arrasto que segue o dedo, mola, inércia, resistência na borda. De Emil Kowalski, escritas para a web; no app valem como ideia, não como código. |
| `maui-accessibility` | Leitor de tela e ordem de foco. |
| `maui-localization` | Tradução com `.resx`. |
| `humanizer` | Textos em inglês, depois de traduzidos. Ela não serve para português. |

- **`better-portuguese`** revisa textos em português do Brasil. O autor (`rafaelquintanilha/skills`) não publicou licença, então ela não pode ir para este repositório, que é público. Fica em `.claude/skills/better-portuguese`, mas no `.gitignore`: em outra máquina, copie de novo.
- **Impeccable, só os guias** (decisão do dono em 29/12/2026): a skill original baixa um programa de 28 MB, e o plugin ainda liga ganchos que rodam a cada edição. Não instale nenhum dos dois. O nosso `SKILL.md` tem um aviso no começo; ao atualizar a skill, refaça a alteração.
- **Skill nova:** leia tudo antes de copiar, confira a licença e procure script ou gancho.

## Verificação visual

Os dois roteiros prontos ficam em `tools`, e cada um explica o uso no começo do arquivo:

- `fotografar-windows.ps1`: abre o app ao fundo, percorre as telas pedidas e salva uma foto de cada, sem tomar a frente. Recusa o Apresentar.
- `fotografar-android.sh`: roda dentro do aparelho e espera cada tela terminar de abrir.

### Android

No Debug, a `MainActivity` aceita um link direto sem reiniciar o app (`Platforms/Android/MainActivity.DevLink.cs`):

```powershell
adb shell "am start -n tech.azincourt.componentvault/crc64887582f37421d2a6.MainActivity --es theme Dark --es start 'component?id=switch&present=true'"
```

- `start` é uma rota do Shell; vazio volta para a Home, e `.` fica na tela atual (para trocar só o tema).
- Quando a tela termina de abrir, o app escreve no log `ready <rota> gref=... heap=...`, e a troca de tema escreve quanto tempo levou: `adb logcat -s CVDEV`. Espere essa linha antes de capturar; o Debug é lento e captura adiantada pega a tela anterior.
- O `debug.mono.env` (o jeito de passar `COMPONENTVAULT_START` no Android) só funciona no Debug e corta valores com mais de uns 50 caracteres, derrubando o app na abertura. Prefira o link acima.
- Para ver um componente inteiro numa captura, aumente a altura da tela: `adb shell wm size 1080x3700` (e `wm size reset` no fim).
- Preview que falha mostra a mensagem no lugar dele; no Debug, a pilha completa vai para o log (`[ComponentVault] Preview`).

### Windows

Para capturar uma tela sem interagir, abra o exe com estas variáveis:

- `COMPONENTVAULT_START`: uma rota do Shell (`catalog`, `component?id=switch`, `catalog/component?id=switch`; `&variant=switch.styled` escolhe o nível e `&present=true` abre no modo Apresentar);
- `COMPONENTVAULT_THEME`: `Light`, `Dark` ou `Glass`.

Para muitas telas, abra o app uma vez só, no Debug, com `COMPONENTVAULT_LINK` apontando para um arquivo de texto. Cada `tema|rota` gravado nele troca a tela sem trazer a janela para a frente, e a mesma linha aparece em `<arquivo>.pronto` quando ela terminou de abrir (`Platforms/Windows/App.DevLink.cs`).

Depois capture a janela (ex.: `PrintWindow`). As exceções não tratadas vão para `%LOCALAPPDATA%\Component Gallery\crash.log`. `&tab=compare|docs|code` abre o Detalhe direto numa aba.

Para uma revisão geral, capture todas as variantes no modo Apresentar e as páginas, uma por vez. Apague as capturas antigas antes: se o app cair numa tela, a imagem antiga fica no lugar e parece que nada mudou. E se uma tela derrubar o app, o processo travado contamina as capturas seguintes.

## Próximos passos

Siga o [ROADMAP.md](ROADMAP.md). O destino é um Release no GitHub, e **nada pago entra** (conta de loja, certificado, servidor). A Play Store fica por último, só para o portfólio, e o iOS saiu da lista. A ordem é dele (31/12/2026): primeiro o que dá para fazer sem ele, depois o que depende dele e, com isso resolvido, o Release. Item novo entra na seção certa. O ROADMAP só tem itens pendentes: ao terminar um, remova-o de lá e leve para este arquivo o que for armadilha ou decisão.

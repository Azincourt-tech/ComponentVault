# Roadmap

O que ainda falta no ComponentVault, em ordem de prioridade. Situação em 23/12/2026: 47 componentes e 170 variantes, 3 temas, rodando no Windows e no Android (emulador), builds Release dos dois sem avisos e 110 testes passando.

**Prioridade atual (decisão do dono em 17/12/2026): o mobile.** Corrigir e otimizar o Android em aspecto geral antes de voltar aos outros itens deste roadmap.

## Feito em 26/11/2026

- **Barra flutuante (`NavDock`)** no lugar das abas e do botão "Tema" do Shell. Fica no topo no desktop e embaixo no celular, e reúne voltar, Início, Catálogo e o seletor direto dos 3 temas. A pílula desliza entre as seções, inclusive ao trocar de página, e a barra entra com animação na abertura do app.
- **Navegação empilhada.** A Home é a única raiz, e o Catálogo e o Detalhe são empilhados sobre ela. Abas escondidas do Shell não trocam de conteúdo no Windows.
- **Barra de título do Windows** com as cores da paleta. Corrige o título ilegível no tema Claro.
- **Seletor de tema sempre sincronizado:** marca o tema visível, inclusive em "Sistema" e com `COMPONENTVAULT_THEME`.
- **Filtros do catálogo e seletor de nível** em cápsula, com feedback de toque, no mesmo desenho da barra.

## Feito em 27/11/2026: revisão geral, responsivo e nova identidade

- **Revisão de alinhamento e espaçamento** de todas as variantes e páginas, por captura:
  - cerca de 30 correções, como itens cortados em `FlexLayout`, blocos centralizados por engano, campos estreitos e ícones fora do centro;
  - Lado a lado e Docs na mesma coluna do cabeçalho;
  - Catálogo alinhado com a busca.
- **Bug grave do Release:** a aba Código dizia "não encontrado" para todo snippet em XAML. O XamlC descartava os arquivos embutidos.
- **App responsivo pela largura:**
  - faixas compacta, média e expandida (`Adaptive`, `OnWidth`), no lugar de `OnIdiom`;
  - larguras "até N" (`Fit.MaxWidth`) em vez de fixas;
  - conferido em 390×844, 768×1024 e 1280×800.
- **Navegação no celular:** barra inferior em largura total (Início, Catálogo, Tema). O Tema transforma a barra no seletor de temas, e o voltar do Detalhe fica no topo.
- **Nova identidade:**
  - paleta "Fiery Red Sunset", com o Cayenne `#E85D04` como destaque, longe do azul nativo, para o Estilizado se separar do Base; o ícone e o splash usam o degradê da paleta;
  - Claro "Pérola" e Escuro com cards metalizados e luz de pôr do sol; Escuro e Vidro sobre o Ink Black `#03071E`;
  - uma cor por nível (Base aço, Estilizado Cayenne, Custom verde-água, Biblioteca Amber Flame);
  - fundo de galáxia animado: manchas de luz que fluem como líquido e estrelas que piscam, mais forte no Vidro.

## Feito em 17/12/2026: primeira rodada no Android

Primeira execução no Android (emulador Pixel 7, API 36). As 128 variantes abriram e trocaram de tema sem cair nem travar.

- **Travamento ao trocar o tema:** com a aba Código montada (mesmo escondida), a troca levava 40 s e o Android oferecia fechar o app. Agora leva menos de 1 s. A aba Código e o modo Apresentar só montam o conteúdo quando aparecem.
- **Fundo animado:** as manchas tinham bordas retas no Android. No celular ele desenha metade dos quadros e das estrelas, e para quando a página fica coberta ou o app vai para segundo plano. Em Release: CPU com a Home parada caiu de 27% para 15% de um núcleo, e a abertura de 3,7–5,3 s para 3,0–3,3 s.
- **Sistema:** ícones da barra de status legíveis no tema Claro e fim do clarão branco entre uma tela e outra.
- **Disposição no celular:**
  - seletor de nível e filtros do Catálogo com seta e esmaecimento quando há mais opções (`OverflowScroller`), rolando até o nível escolhido;
  - Apresentar na linha do voltar, liberando espaço no Detalhe;
  - conteúdo rolando por baixo da barra inferior, com esmaecimento (`DockScrim`);
  - modo Apresentar com rolagem para componentes altos e título que não sai da tela;
  - Home com uma linha por nível no exemplo do Switch.
- **Componentes:** Segmented do Syncfusion não montava no Android (lista de itens no XAML); ícone cortado no Picker Estilizado; texto cortado no Sharpnado; linhas cortadas em Button, Chips, Popup e Progress do Syncfusion; legendas minúsculas no Microcharts; primeiro card do Carousel desalinhado; fundo cinza no Accordion; textos que falavam em "clique" no celular.
- **Bibliotecas e tema:** Syncfusion, UraniumUI e Sharpnado não acompanhavam a troca de tema ao vivo (texto escuro sobre fundo escuro). Os previews de biblioteca são montados de novo quando a paleta muda.
- **Datas em português** mesmo com o aparelho em outro idioma.
- **Desenvolvimento:** link direto no Android sem reiniciar o app, com aviso de tela pronta no log (ver AGENTS).

## Feito em 18/12/2026: segunda rodada no Android

- **Gestos com o dedo dentro da página:** a rolagem do Detalhe tomava os arrastos verticais. A roda do Picker não girava, a folha inferior não subia e a faixa de dias virava um toque. Agora a rolagem (`GestureScrollView`) deixa o gesto com o controle sob o dedo, conforme a direção que ele declara (`Drag.Axis`). A roda tinha outra causa: cada número tinha o próprio toque e ficava com ele. Testados no emulador: roda, as três folhas inferiores, faixa de dias, slider de faixa, `SwipeRow`, `SwipeView`, pilha de cartões, segurar para confirmar, cartão que vira, busca que expande, popups e carrossel.
- **Modo Apresentar:** deslizar para os lados sobre o componente troca o nível, inclusive com o componente mais alto que a tela. O que arrasta para os lados (slider, carrossel, linha que desliza) continua com o gesto.
- **Teclado:** a janela encolhe em vez de subir inteira, a barra inferior some enquanto o teclado está aberto e o campo focado vai para o terço de cima, com a dica e a força da senha visíveis.
- **Fonte grande do sistema:** em 130%, as abas do Detalhe rolam com seta. Em 200%, os nomes da barra inferior não são mais cortados.
- **Celular deitado:** em tela baixa, o Detalhe esconde o resumo e põe níveis e abas na mesma linha. O componente passou de uns 30 px para cerca de 40% da altura. No Apresentar, a dica de teclado sai.
- **Abertura** (21/12/2026): de 3,0–3,1 s para 2,2 s no Release (AOT completo e fonte dos gráficos fora da abertura).

## Feito em 21/12/2026: tema Vidro, tela cheia e movimento

- **Varredura do tema Vidro** nas 128 variantes, na aba Código e nos popups, no emulador. Nenhuma caiu. Corrigido:
  - pilhas de cartões (CardStack e `SfCardLayout`) e folhas inferiores translúcidas, com o texto e o mapa de trás aparecendo pela frente. Entrou a chave `SurfaceOpaque` nas três paletas;
  - calendário do Syncfusion e abas da UraniumUI com pouco contraste;
  - ações do FAB Custom e barra inferior deixando ver o conteúdo de trás.
- **Popup do Syncfusion:** o vão entre a mensagem e os botões sumiu (mensagem num `ContentTemplate`).
- **Tela cheia imersiva no Android** durante o modo Apresentar: as barras do sistema somem e voltam deslizando da borda.
- **Reduzir movimento:** com "remover animações" no Android ou os efeitos de animação desligados no Windows, o fundo fica parado e as entradas, a cascata, a barra e o voo entre páginas mostram o estado final direto (`ReducedMotion`).
- **Vibração curta** no Android quando a roda encaixa numa opção, a linha que desliza passa do limite e o segurar chega ao fim (`Haptics`).
- **Três componentes novos**, conferidos no emulador nos três temas, com toque, arrasto e o modo Apresentar:
  - **Assinatura:** Custom (`SignaturePad`, traço em curvas que afina com a velocidade, desfazer por traço) e Toolkit `DrawingView` (várias linhas, cor da tinta e exportação em PNG transparente);
  - **Timeline:** Base (Labels), Estilizado (acompanhamento de pedido com tokens) e Custom (`TrackingTimeline`, trilho desenhado com progresso animado e pulso na etapa atual);
  - **Seletor de cor:** Base (três Sliders), Estilizado (amostras da paleta e hexadecimal com validação) e Custom (`HsvColorPicker`, quadrado de saturação e brilho, faixa de matiz e contraste do texto pelo WCAG).
- **Mais três componentes novos**, conferidos do mesmo jeito:
  - **Paginação:** Base (Anterior e Próximo), Estilizado (paginador numerado com reticências, menos números no celular e o intervalo em texto) e Custom (`WormIndicator`, ponto que estica e recolhe acompanhando o dedo no carrossel);
  - **Tooltip e menu:** Base (`ToolTipProperties` e `ContextFlyout`), Estilizado (balão num ⓘ e menu ⋯ ancorados numa camada, com `Anchor.BoundsIn`) e Custom (`SpotlightTour`, tour que escurece a tela e recorta o elemento da vez);
  - **Tabela:** Base (Grid com Labels), Estilizado (ordenação no cabeçalho, linhas alternadas, uma coluna a menos no celular) e Custom (`DataTable<T>`, primeira coluna fixa e as outras rolando para os lados, com seta e esmaecimento na borda).
- **Mídia, primeira parte** (as fotos são cenas geradas por código, sem licença de terceiros, em `App/Resources/Images`):
  - **Imagem:** Base (os três `Aspect`), Estilizado (16:9 pela largura, bloco pulsando enquanto carrega, legenda sobre degradê) e Custom (`ZoomImage`, pinça, arrasto e toque duplo);
  - **Galeria:** Base (`CollectionView` em grade), Estilizado (mosaico com `+2`) e Custom (`LightboxPage`, tela cheia modal com deslizar entre fotos e arrastar para fechar);
  - **Envio de arquivos:** Base (`FilePicker`), Estilizado (área tracejada e lista com barra de envio) e Custom (`UploadQueue`, anel de progresso, pausa, nova tentativa e arquivos soltos no Windows).
- **Players de vídeo e áudio** (`CommunityToolkit.Maui.MediaElement` 11; clipe Big Buck Bunny, CC BY 3.0, e uma faixa sintetizada, em `App/Resources/Raw`):
  - **Vídeo:** Base (controles do sistema), Estilizado (`VideoControls`: ±10 s por botão e por toque duplo nas laterais, velocidade, repetir, encaixar ou preencher, som, volume na janela larga, carregando, erro, tela ligada e tela cheia deitada e sem barras, que devolve a posição) e Custom (do app, do aparelho com envio e reprodução em seguida, e link: `.mp4`/`.m3u8` direto, YouTube e Vimeo no player oficial embutido, sem o rastreio do link);
  - **Áudio:** Base (controles do sistema), Estilizado (capa, posição, ±10 s, velocidade e repetir) e Custom (`WaveformView`, forma de onda lida do próprio arquivo, tocar ou arrastar para pular, velocidade).

## Feito em 22/12/2026: carrossel de mídia

- **Carrossel de mídia**, conferido no emulador, com os gestos um a um e "reduzir movimento" ligado:
  - Base (`CarouselView` com foto e texto), Estilizado (passa sozinho a cada 5 s, um traço de progresso por slide, pausa ao tocar) e Custom (`StoryView`: toque nos lados, deslizar, segurar para pausar e ver a foto sem o texto, zoom lento no ritmo do traço).
- **Player de vídeo:** testados no emulador o envio de um vídeo do aparelho, o link direto e o Vimeo. O campo de link passou a ser o `VaultTextField` (o texto ficava colado no alto), aceita endereço sem `https://` e marca o erro. Trocar de origem durante o envio cancela o envio.

## Feito em 22/12/2026: visualizador de PDF

- **Visualizador de PDF,** sem biblioteca: o `PdfPages` usa o `PdfRenderer` do Android e o `Windows.Data.Pdf`. O PDF de exemplo (`guia_de_trilhas.pdf`) e o recibo com senha foram gerados por código.
  - **Base:** o `Launcher` entrega o arquivo ao leitor do aparelho.
  - **Estilizado:** uma página por vez, os três papéis lado a lado (branco, sépia e noturno), compartilhar e imprimir.
  - **Custom:** `PdfReaderPage` em tela cheia, com três jeitos de ler (rolagem contínua, uma página por vez e leitura obrigatória, em ordem e sem pular), miniaturas, marcadores, ir para a página, PDF do aparelho e PDF com senha. A marca d'água (diagonal ou repetida) tem prévia na hora e cópia para baixar.
  - **No Android 15 ou mais novo:** busca com destaque, links, copiar e ouvir a página. O Windows só desenha as páginas.
- **Pinça com dois dedos,** testada pelo console do emulador: a rolagem em volta tomava o gesto, e agora o `Drag.KeepPinch` o segura. Vale para o leitor e para o `ZoomImage` da Imagem.
- **Falta conferir:** a leitura em voz alta (som), a impressão numa impressora de verdade e, no Windows, os cliques e o "salvar como" à mão.

## Feito em 23/12/2026: visualizador de documentos

- **Visualizador de documentos,** com os quatro níveis. Os sete arquivos de exemplo são fictícios e ficam em `App/Resources/Raw`.
  - **Base:** `Label` com o texto do arquivo, e o `Launcher` para o Word.
  - **Estilizado:** o `Label` levado ao limite: tamanho, entrelinha, letra e alinhamento ao vivo, vários estilos no mesmo parágrafo, HTML e "ler mais".
  - **Custom:** `DocumentReaderPage` em tela cheia. Descobre o tipo do arquivo e mostra Markdown e Word formatados, código com cores, JSON em árvore, CSV em tabela que ordena e registro com filtro; o PDF vai para o `PdfReaderPage`. Tem busca sem diferenciar acentos, sumário, tamanho, letra, entrelinha e quatro papéis, leitura em voz alta, ver o original, copiar, compartilhar, baixar e volta ao ponto em que a leitura parou. O preview mostra cada peça à parte, inclusive a comparação entre duas versões de um texto.
  - **Biblioteca:** Markdig em HTML numa WebView, com as cores do tema.
  - Os leitores de Markdown, Word, CSV e código são C# puro e têm testes. Arquivo danificado, JSON com erro e tipo desconhecido têm aviso próprio.
  - **Arquivos grandes:** aparecem em partes (200 linhas de código ou 100 blocos por vez). A busca conta os resultados no texto inteiro, fora da tela, e só monta até o resultado pedido. Testado com um registro de 9 mil linhas e um Markdown de 400 partes.
- **Aba Código sem travar:** com 19 trechos longos, ela congelava o app por mais de 30 s no Debug. Agora cada trecho longo abre com 24 linhas e um "Ver tudo", e os cartões são montados um por vez (`ProgressiveStack`). Vale para todos os componentes.
- **Falta conferir:** o som da leitura em voz alta e, no Windows, os cliques e o "salvar como" à mão.
- **Documento muito longo:** o leitor não recicla os blocos que saem da tela. Com mais de mil montados, girar o aparelho engasga uns 4 s no Release (emulador), e a busca de um termo do fim leva uns 15 s. O próximo passo seria uma lista virtualizada (`CollectionView`).

## Feito em 23/12/2026: câmera e cabeçalho do Detalhe

- **Câmera,** com os quatro níveis.
  - **Base:** foto e vídeo pela câmera do sistema (`MediaPicker`).
  - **Estilizado:** foto do perfil, galeria de anúncio com até seis fotos e foto reduzida para envio.
  - **Custom:** `CameraPage` em tela cheia, com seis usos prontos: foto ou vídeo, documento já cortado, foto do perfil, várias de uma vez, vistoria com carimbo e vídeo curto. Tem zoom, foco no toque, claridade, flash, temporizador, grade com nível, três proporções e revisão com filtros e giro.
  - **Biblioteca:** o `CameraView` do Toolkit.
  - Conferido no emulador (Debug, e a foto também no Release) e com a webcam no Windows (Debug): ligar, foto, vídeo e revisão. O Release do Windows só foi compilado.
  - **Falta conferir:** num aparelho de verdade, o flash, a lanterna e o som do vídeo; e o modo Apresentar da câmera. Na primeira rodada com a webcam, a tela da câmera não apareceu por cima da página. Não se repetiu nas seguintes, e a causa não foi encontrada.
- **Cabeçalho que se recolhe ao rolar,** em todos os componentes e nas quatro abas (`App/Controls/CollapsingHeader.cs`). No celular em pé, a parte fixa caiu de 41% para 26% da tela. O voltar fica, com o nome do componente ao lado.
- **Fechar uma tela cheia não desfaz mais o nível e a aba:** o Shell entrega os parâmetros do link de novo, e a página recomeçava.
- **Copiar da aba Código:** o botão ficava parado por 2 s depois de cada cópia.
- **Recentes da Home:** o "Novo" cobria a contagem de níveis nos nomes longos.

## 1. Verificação pendente

### Mobile (prioridade)

- [ ] **Aparelho físico.** O emulador usa uma GPU traduzida, e o tempo de quadro (~23 ms) não mudou com as otimizações. Medir fluidez e bateria num Android de verdade, de preferência modesto. Conferir também os gestos com o dedo de verdade: no emulador eles foram simulados (`adb shell input swipe`).
- [x] ~~Gestos com o dedo~~ (18/12/2026, no emulador).
- [x] ~~Abertura em 3 s~~ (21/12/2026): medida por etapa no Release. As bibliotecas somam uns 30 ms. Pesavam a fonte do SkiaSharp (165 ms, agora carregada em segundo plano) e o JIT do app e das bibliotecas na montagem da Home. Com AOT completo no Release do Android, a abertura caiu de 3,0–3,1 s para 2,2 s no emulador, com APK de 38 MB (antes 27). O que sobra é a montagem da Home e do Shell (~1,1 s): o próximo passo seria adiar o que fica abaixo da dobra.
- [x] ~~Fonte grande do sistema e celular deitado~~ (18/12/2026). Deitado, o Detalhe deixou de ser apertado ao rolar, com o cabeçalho que se recolhe (23/12/2026).
- [ ] **Abertura voltou a passar de 3 s** no Release (emulador, 23/12/2026): mediana de 3,7 s com a câmera e 3,4 s no commit anterior (`b510020`), dez aberturas de cada, com muita variação. A câmera não explica a diferença para os 2,2 s de 21/12. Medir num aparelho de verdade ou com o emulador recém-criado; se continuar, comparar com a versão de 21/12.
- [x] ~~Teclado sobre os campos~~ (18/12/2026).
- [x] ~~Modo Apresentar: deslizar sobre componente alto~~ (18/12/2026).
- [x] ~~Popup do Syncfusion com vão~~ (21/12/2026).

### Geral

- [x] ~~Barra inferior com clique~~ (17/12/2026, no emulador): troca de seção e o seletor de temas.
- [x] ~~Fundo animado no Android~~ (17/12/2026): metade dos quadros e das estrelas no celular, e pausa fora da tela. Falta medir a bateria num aparelho físico.
- [x] ~~**Faixa da barra de título no Windows**~~: feito em 28/11/2026. A barra ficou transparente e a página passa por baixo dela (`TitleBarOverlay`), então o fundo animado vai até o topo da janela. Conferido por captura nos três temas, no celular e no modo Apresentar. Falta arrastar a janela pela barra à mão.
- [x] ~~Revisar os níveis Estilizado lado a lado com o Base~~ (27/11/2026): campos preenchidos (`FieldFrame` + `FieldFrames.Apply`), ícones e força da senha no Entry, ícone que acompanha a escolha no Picker, barra de formatação no Editor, ícones e valor em pílula no Slider, envio já em andamento no Progress, grade de cards clicáveis no Card. Os previews ocupam a largura toda do card.

O que foi escrito, mas ainda não rodou de ponta a ponta.

- [x] ~~Android em execução~~ (17/12/2026): fontes, os 3 temas, o `AmbientBackground` e os campos sem borda conferidos no emulador.
- [x] ~~Componentes de biblioteca nos 3 temas~~ (varredura por captura em 27/11/2026: UraniumUI, Sharpnado, LiveCharts, Toolkit, MauiIcons, Carousel e Glass; correções testadas pelo dono no Windows). Achados e corrigidos:
  - LiveCharts com fundo preto sólido no Escuro e no Vidro, fonte do sistema nos eixos, total errado (1.284 em vez de 1.176), rosca com fatias em preto e branco e card dentro de card. O preview foi refeito: painel único, fundo transparente, mês atual em destaque, meta tracejada, rosca em tons de azul com o total no meio e legenda em XAML. A fonte do app vale para todos os gráficos (`HasTextSettings` em `UseVaultDesignSystem`).
  - Campos da UraniumUI (Entry, Picker e DatePicker) encolhidos ao tamanho do texto de exemplo: agora 440 px no desktop e largura total no celular.
- [x] ~~UraniumUI `TimePickerField` vazio com o título no alto~~: o exemplo ganhou um horário inicial (14:30), e o par agora mostra os dois estados (data vazia, horário preenchido). As caixas cinzas que o TimePicker nativo desenhava no Windows dentro do campo foram removidas (mesma limpeza dos campos sem borda). Os campos de data e horário ficaram com 280 px no desktop, o tamanho do conteúdo, em vez dos 440 px dos campos de texto.
- [x] ~~SwipeView e Popup com interação real~~ (18 e 21/12/2026, no emulador Android).
- [ ] **Gestos dos Custom novos no Windows:** no Android foram conferidos em 18/12/2026. Falta o arrasto com mouse (`PanGestureRecognizer`) no Windows, à mão.
- [ ] **Interação real no Windows.** As capturas automatizadas só abrem rotas. Clicar à mão e conferir:
  - [ ] o seletor "Aparência"
  - [ ] o botão Tema
  - [ ] a troca de nível com a transição
  - [ ] a aba Lado a lado
  - [ ] o copiar código
  - [ ] a busca e os filtros
- [x] ~~Barra flutuante com cliques reais~~ (testada pelo dono no Windows em 26/11/2026).
- [x] ~~Barra flutuante no celular~~ (17/12/2026): largura e margem sobre a barra de gestos conferidas no emulador.
- [x] ~~Foco automático na busca~~ ao abrir o Catálogo: o campo recusa o foco que a plataforma dá sozinha no primeiro segundo (`VaultTextField.RefusesInitialFocus`).
- [x] ~~Tema Vidro em todas as telas~~ (21/12/2026, varredura das 128 variantes no emulador).
- [ ] **Estrelas através do vidro:** no tema Vidro, as estrelas do fundo aparecem através dos botões e cards translúcidos, como um ponto solto ao lado do texto. Avaliar apagá-las atrás das superfícies.

## 2. Bugs conhecidos

- [x] ~~Título da janela ilegível no tema Claro~~ (barra de título com as cores da paleta).
- [x] ~~Seletor de tema fora de sincronia com `COMPONENTVAULT_THEME`~~ (`IThemeService.Preview`).
- [x] ~~Catálogo às vezes abre rolado~~: não se repetiu em dezenas de aberturas desde a navegação empilhada (a página é nova a cada abertura).
- [x] ~~Código morto do botão Tema antigo~~ (removido da Home, do Catálogo e do seletor de aparência).
- [ ] **ScrollView + UI Automation derruba o app no Windows** (bug do framework, descrito no README). Testar de novo a cada versão do MAUI e do Windows App SDK.

## 3. Componentes: completar os níveis

Componentes que ainda têm um nível só:

| Componente | Tem | Falta avaliar |
|---|---|---|
| ~~Alert~~ | Base, Estilizado, Custom | Feito em 27/11/2026: Base (Border e Label crus) e Custom (pilha de avisos, `AlertStack`). Sem Biblioteca: não há lib gratuita de aviso em linha, e o Snackbar do Toolkit é um toast (já está no Toast). Testado pelo dono no Windows. |
| ~~Chips~~ | Base, Estilizado, Custom | Feito em 27/11/2026: Base (`RadioButton` e `CheckBox` crus) e Custom (`ChoiceChipGroup` com pílula deslizante e `FilterChip` com check animado). O `SlidingIndicator` foi para a Lib e é usado pelo app e pelo preview. Falta testar com clique. |
| ~~Empty state~~ | Base, Estilizado, Custom | Feito em 27/11/2026: Base (`CollectionView` com `EmptyView` em texto) e Custom (`SearchIllustration` em Microsoft.Maui.Graphics, com cartões flutuando e lupa passeando, mais sugestões de busca em chips). Testado pelo dono no Windows. |
| ~~Glass~~ | Base, Estilizado, Custom | Feito em 27/11/2026: Base (`Border` translúcido sem cena, um cinza lavado) e Estilizado (cards do design system só com tokens: sólidos no Claro e no Escuro, vidro no tema Vidro). Conferido por captura nos 3 temas. |
| ~~Código OTP~~ | Base, Custom, Biblioteca | Feito em 28/11/2026: Base com um `Entry` por dígito e avanço de foco, mostrando o que falha (colar, apagar, leitor de tela). |
| ~~Rating~~ | Base, Custom, Biblioteca | Feito em 28/11/2026: Base com cinco `Button` de estrela em texto e Biblioteca com o `RatingView` do CommunityToolkit.Maui (já no projeto), com estrela, coração e média só para leitura. |
| ~~Skeleton~~ | Custom, Biblioteca | Feito em 27/11/2026: Biblioteca com o `SfShimmer` do Syncfusion Toolkit (modelo pronto e esqueleto do item real). |

### Uma aba por biblioteca e um Custom onde couber

Pedido do dono em 27/11/2026: se mais de uma lib tem o componente, cada uma ganha a sua aba no seletor de nível, para mostrar todas as possibilidades. E todo componente que dá para desenhar à mão ganha o nível Custom.

**Regras para entrar uma lib:** 100% livre (MIT, Apache e afins, sem cadastro, chave nem limite de faturamento) e com build para .NET 10 no Windows e no Android. Conferido no NuGet em 27/11/2026:

| Lib | Licença | .NET 10 | Situação |
|---|---|---|---|
| Syncfusion.Maui.Toolkit 1.0.12 | MIT | sim | **Entra.** É o toolkit open source, diferente da linha paga (que pede chave). Origem "Syncfusion" no catálogo. |
| Plugin.Maui.Calendar 3.3.0 | MIT | sim | **Entra** (calendário). |
| Microcharts.Maui 2.0.0.3 | MIT | sim (TFM `net10.0`) | **Entra** (gráficos). Conferir no Windows. |
| CommunityToolkit.Maui.MediaElement 11.0.0 | MIT | sim | **No projeto** (players). A 12 já é .NET 11. |
| CommunityToolkit.Maui.Camera 7.0.0 | MIT | sim | **No projeto** (câmera). A 8 já é .NET 11. |
| UraniumUI, CommunityToolkit.Maui, Sharpnado.Tabs, LiveCharts, MauiIcons | MIT | sim | Já no projeto. |
| Mopups, Maui.DataGrid, Plugin.Maui.Audio, SkiaSharp.Extended, Sharpnado.CollectionView, The49.BottomSheet | MIT | não | **Fora:** param no .NET 7, 8 ou 9. |
| HorusStudio MaterialDesignControls | MIT | sem Windows | Fora. |
| Plugin.Maui.SegmentedControl | MIT | só a 3.0 (.NET 11) tem Windows | Fora por enquanto. |
| Syncfusion (linha paga), DevExpress, Telerik | comercial ou com cadastro | | Fora: o dono escolheu só libs 100% livres. |

**Matriz** (✓ já existe, **+** a fazer):

| Componente | Base | Estilizado | Custom | Bibliotecas |
|---|---|---|---|---|
| Avatar | ✓ | ✓ | ✓ anel de stories e status | ✓ Toolkit |
| Button | ✓ | ✓ | ✓ segurar para confirmar | ✓ UraniumUI, ✓ Syncfusion `SfButton` |
| Card | ✓ | ✓ | ✓ card que vira | ✓ Syncfusion `SfCardView` |
| Carousel | ✓ | ✓ | ✓ pilha de cartões | ✓ Syncfusion `SfCarousel` |
| Chart | | ✓ | ✓ | ✓ LiveCharts, ✓ Syncfusion `SfCartesianChart`, ✓ Microcharts |
| CheckBox | ✓ | ✓ | ✓ check desenhado | ✓ UraniumUI |
| Chips | ✓ | ✓ | ✓ | ✓ Syncfusion `SfChipGroup` |
| DatePicker | ✓ | ✓ | ✓ faixa de dias | ✓ UraniumUI, ✓ Syncfusion `SfCalendar`, ✓ Plugin.Maui.Calendar |
| Editor | ✓ | ✓ | ✓ Markdown com prévia | |
| Expander | ✓ | ✓ | ✓ seção com altura animada | ✓ Toolkit `Expander`, ✓ Syncfusion `SfExpander`, ✓ Syncfusion `SfAccordion` |
| Entry | ✓ | ✓ | ✓ rótulo flutuante | ✓ UraniumUI, ✓ Syncfusion `SfTextInputLayout` |
| Icons | ✓ | ✓ | ✓ ícone animado | ✓ MauiIcons |
| List | ✓ | ✓ | ✓ linhas com deslizar desenhado | ✓ Syncfusion `SfPullToRefresh` |
| Código OTP | ✓ | | ✓ | ✓ Syncfusion `SfOtpInput` |
| Picker | ✓ | ✓ | ✓ roda (wheel) | ✓ UraniumUI, ✓ Syncfusion `SfPicker` |
| Popup | ✓ | ✓ | ✓ folha inferior | ✓ Toolkit, ✓ Syncfusion `SfPopup` |
| Progress | ✓ | ✓ | ✓ | ✓ Syncfusion linear e circular |
| Radio | ✓ | ✓ | ✓ opções desenhadas | ✓ UraniumUI |
| Rating | ✓ | | ✓ | ✓ Toolkit `RatingView` |
| SearchBar | ✓ | ✓ | ✓ busca com sugestões | ✓ UraniumUI `AutoCompleteTextField` |
| Segmented | | ✓ | ✓ | ✓ Sharpnado, ✓ Syncfusion `SfSegmentedControl` |
| Skeleton | | | ✓ | ✓ Syncfusion `SfShimmer` |
| Stepper | ✓ | ✓ | ✓ contador que rola | ✓ Syncfusion `SfNumericUpDown` |
| Tabs | | ✓ | ✓ | ✓ Sharpnado, ✓ Syncfusion `SfTabView`, ✓ UraniumUI `TabView` |
| Toast | | ✓ | ✓ | ✓ Toolkit |
| Assinatura | | | ✓ `SignaturePad` | ✓ Toolkit `DrawingView` |
| Timeline | ✓ | ✓ | ✓ `TrackingTimeline` | |
| Seletor de cor | ✓ | ✓ | ✓ `HsvColorPicker` | |
| Paginação | ✓ | ✓ | ✓ `WormIndicator` | |
| Tooltip e menu | ✓ | ✓ | ✓ `SpotlightTour` | |
| Tabela | ✓ | ✓ | ✓ `DataTable<T>` | |
| Imagem | ✓ | ✓ | ✓ `ZoomImage` | |
| Galeria | ✓ | ✓ | ✓ `LightboxPage` | |
| Envio de arquivos | ✓ | ✓ | ✓ `UploadQueue` | |
| Player de vídeo | ✓ | ✓ | ✓ três origens | |
| Player de áudio | ✓ | ✓ | ✓ `WaveformView` | |
| Câmera | ✓ | ✓ | ✓ `CameraPage` | ✓ Toolkit `CameraView` |

Lacunas que ficam de propósito: Chart, Segmented, Skeleton, Tabs, Toast e Assinatura não têm Base porque o MAUI não tem esses controles (o Estilizado já mostra a montagem com controles nativos). O Skeleton não tem Estilizado porque o Custom já é feito só com `Border` e pulso de opacidade. Rating e OTP não têm Estilizado: o Base mostra o limite, e o Custom resolve.

Componentes novos que o Syncfusion Toolkit também cobre: Navigation drawer (`SfNavigationDrawer`) e Pull to refresh. Bottom sheet e Expander já viraram componentes próprios.

**Atenção:** com quatro ou mais abas, o seletor de nível precisa caber na faixa compacta (rolar na horizontal ou quebrar em duas linhas).

## 4. Componentes novos

Candidatos, priorizando os que mais aparecem nos apps de referência (Mobbin, ScreensDesign) e as libs gratuitas do awesome-dotnet-maui:

- [x] ~~**Bottom sheet**~~: feito em 28/11/2026 com os quatro níveis: Base (`Border` com `IsVisible`), Estilizado (tokens, fundo escurecido e animação), Custom (`SnapSheet` com três paradas arrastáveis, como nos apps de mapa) e Biblioteca (`SfBottomSheet`). Falta testar o arrasto à mão.
- [x] ~~**Expander / Accordion**~~: feito em 28/11/2026 como o componente Expander: Base (`Button` e `IsVisible`), Estilizado (seções de configurações com resumo e seta), Custom (`Collapsible` com altura animada e `AccordionStack` com um aberto por vez) e as bibliotecas Toolkit `Expander`, `SfExpander` e `SfAccordion`. As abas Toolkit Expander e Syncfusion Accordion saíram do Card e vieram para cá. Falta testar a abertura à mão.
- [x] ~~**FAB e menu de ações**~~: feito em 28/11/2026 com Base (`Button` redondo e lista de ações nativa), Estilizado (FAB estendido que encolhe ao rolar) e Custom (`SpeedDial` com as ações em leque). Sem Biblioteca: nenhuma lib livre com .NET 10 traz FAB. Falta testar o toque e a rolagem à mão.
- [x] ~~Assinatura / desenho~~ (21/12/2026): Custom e Toolkit `DrawingView`.
- [x] ~~Calendário~~: coberto pelo DatePicker, que já tem o intervalo no `SfCalendar` e no Custom (`DateRangeStrip`) e a agenda no Plugin.Maui.Calendar.
- [x] ~~DataGrid / tabela~~ (21/12/2026): Base, Estilizado e Custom com coluna fixa.
- [x] ~~Range slider~~: já existe como o Custom do Slider (`RangeSlider`).
- [ ] **Animação Lottie / vetorial**: o SkiaSharp.Extended parou no .NET 9; reavaliar quando sair versão para .NET 10.
- [x] ~~Paginação e indicador de páginas~~ (21/12/2026): Base, Estilizado e Custom.
- [x] ~~Timeline / linha do tempo~~ (21/12/2026): Base, Estilizado e Custom.
- [x] ~~Tooltip e menu de contexto~~ (21/12/2026): Base, Estilizado e Custom (tour guiado).
- [x] ~~Seletor de cor~~ (21/12/2026): Base, Estilizado e Custom.

### CommunityToolkit: o que falta mostrar

Levantamento de 23/12/2026. O app usa o básico do MVVM Toolkit (propriedades e comandos gerados) e, do Toolkit do MAUI, as views prontas. Falta mostrar, nesta ordem:

- [ ] **Formulário completo**: máscara de CPF e telefone (`MaskedBehavior`), validação ao digitar (`ObservableValidator`, `NotifyDataErrorInfo` e os `ValidationBehavior`), botão que só habilita quando tudo está certo (`CanExecute` e `NotifyCanExecuteChangedFor`) e envio com cancelar (`IncludeCancelCommand`).
- [ ] **Estados de tela** (`StateContainer`): carregando, vazio, erro e pronto.
- [ ] **Toque e layouts**: `TouchBehavior`, `DockLayout` e `UniformItemsLayout`.
- [ ] **Fala para texto** (`SpeechToText`), como campo de busca por voz.

Nas telas do próprio app entra só o que resolve algo: o catálogo não precisa de `Messenger`, por exemplo. O Snackbar fica de fora porque no Windows vira notificação do sistema (ADR-007).

### Mídia e documentos

- [x] ~~Player de vídeo~~ (21/12/2026). Fica de fora o que o `MediaElement` não tem: legendas, miniatura ao arrastar e picture-in-picture.
- [x] ~~Player de áudio~~ (21/12/2026). O mini player fixo (`Tocando agora`) fica para depois.
- [x] ~~Visualizador de PDF~~ (22/12/2026). Ficam de fora: seleção de trechos com o dedo, formulários e anotações. A cópia com marca d'água vira imagem; para manter o texto selecionável seria preciso uma lib que edite PDF (avaliar PDFsharp, MIT).
- [x] ~~Visualizador de documentos~~ (23/12/2026). Ficam de fora: Excel (`.xlsx`), o `.doc` antigo, seleção de trechos com o dedo, fórmulas e diagramas.
- [x] ~~Imagem~~ (21/12/2026). Pinça com dois dedos testada em 22/12/2026.
- [x] ~~Galeria e lightbox~~ (21/12/2026).
- [x] ~~Carrossel de mídia~~ (22/12/2026): Base, Estilizado e Custom (stories).
- [x] ~~Seleção e envio de arquivos~~ (21/12/2026). Falta soltar arquivos de verdade no Windows, à mão (não dá para automatizar sem UI Automation).
- [x] ~~Câmera~~ (23/12/2026). Ficam de fora: pausa na gravação, câmera lenta, RAW, botão de volume como disparador e detecção das bordas do documento.
- [ ] **Leitor de código** (QR e barras): avaliar ZXing.Net.Maui (gratuito) ou ler os quadros da própria imagem ao vivo da `CameraPage`, que já resolve permissão, foco e guia.

## 5. Design e movimento (direção "ousada")

- [x] ~~Barra de navegação flutuante de vidro~~ (`NavDock`).
- [x] ~~Abas do detalhe com indicador deslizante~~ (`SlidingIndicator`, o mesmo da barra flutuante).
- [x] ~~Seletor de nível do detalhe com a pílula deslizante~~ (testado pelo dono no Windows; `SlidingIndicator`, que agora também acompanha itens criados depois, como os de um `BindableLayout`).
- [ ] **Barra que se recolhe ao rolar** para baixo e volta ao rolar para cima. Só faz sentido no celular, então fica para quando o Android rodar.
- [x] ~~Transição entre páginas~~: o ícone e o título da linha tocada (Catálogo ou recentes da Home) voam até o cabeçalho do Detalhe, que ganhou o ícone do componente, e o resto entra em cascata (`App/Controls/Hero.cs`). Testado pelo dono no Windows.
- [x] ~~Transição de volta~~: ao voltar do Detalhe, o ícone e o título descem do cabeçalho até a linha de onde saíram, no Catálogo ou nos recentes da Home. Voam como cópias por cima da página, porque a lista recorta o que passa fora dela. Na barra, tocar na seção de onde o Detalhe veio volta uma página. Testado pelo dono no Windows.
- [x] ~~Entrada em cascata~~ dos itens e grupos do catálogo, ao abrir a página e ao trocar o filtro (`App/Controls/Cascade.cs`). De propósito, não anima ao rolar, ao digitar na busca nem ao voltar do Detalhe. Testado pelo dono no Windows.
- [x] ~~Modo Apresentar~~: componente centralizado sobre o fundo, com nome, nível e "2 de 3" no topo e um controle flutuante embaixo (anterior, pontos dos níveis, próximo, sair). No Windows abre em tela cheia, ← e → trocam o nível e Esc sai. Deslizar para os lados fora do componente também troca. O voltar do Android sai da apresentação. Link direto com `present=true`. Teclado e cliques testados pelo dono no Windows; gesto e voltar do Android dependem do Android.
- [x] ~~Tela cheia imersiva no Android~~ (21/12/2026).
- [ ] **Microinterações:** a vibração curta entrou em 21/12/2026 (roda, linha que desliza, segurar para confirmar). Falta o realce do botão copiar.
- [ ] **Fundo ambiente que reage**: as manchas puxam levemente para o ponteiro ou o toque, ou mudam de tom conforme a categoria.
- [x] ~~Respeitar "reduzir movimento"~~ (21/12/2026, `ReducedMotion`).
- [x] ~~Ícone do app e splash com a identidade nova~~ (27/11/2026): degradê Amber Flame, Cayenne e Oxblood.

## 6. Produto (PRD)

- [ ] **Favoritos e histórico** dos componentes vistos (SQLite já está no projeto).
- [ ] **Exportar snippet** como arquivo ou compartilhar (`Share`).
- [ ] **Localização** com `.resx` (pt-BR e en-US), conforme o PRD.
- [ ] **Busca por propriedade** (ex.: "CornerRadius") usando os Docs.
- [ ] **Tela "Sobre"** com as libs usadas e as licenças.

## 7. Qualidade e entrega

- [ ] **Acessibilidade**: `SemanticProperties` nos controles Custom, contraste do Vidro (texto sobre manchas claras) e ordem de foco.
- [ ] **Testes de UI** (Appium) para os fluxos principais, quando o bug de UIA do Windows for corrigido.
- [ ] **CI**: o workflow atual compila e testa. Adicionar os artefatos Windows e Android (APK) e o build com `TreatWarningsAsErrors`.
- [ ] **Desempenho**: medir a abertura do catálogo e o custo da deriva do fundo em aparelho Android modesto.
- [ ] **PR da `develop` para a `main`**: os commits já estão na `develop` (identidade pessoal, mensagens em pt-BR); a `main` só tem o commit inicial, então o README novo ainda não aparece na página do repositório.
- [ ] **Capturas no README** quando os componentes estiverem completos: Home nos 3 temas, Detalhe com Lado a lado, Catálogo no Vidro e o celular (390 px). Guardar em `docs/images` e atualizar os selos de contagem (componentes e variantes).

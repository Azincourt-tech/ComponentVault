# Roadmap

O que ainda falta no ComponentVault, em ordem de prioridade. Só entram itens pendentes: o que ficou pronto sai daqui e continua no histórico do Git.

**Prioridade atual (decisão do dono em 17/12/2026): o mobile.** Corrigir e otimizar o Android em aspecto geral antes de voltar aos outros itens.

## 1. Verificação pendente

### Mobile (prioridade)

- [ ] **Aparelho físico,** de preferência modesto. Até aqui, tudo rodou só no emulador, que usa uma GPU traduzida. Conferir:
  - [ ] fluidez (no emulador, ~23 ms por quadro), bateria e o custo do fundo animado
  - [ ] gestos com o dedo de verdade (no emulador foram simulados)
  - [ ] câmera: flash, lanterna e som do vídeo
  - [ ] leitor de código com papel de verdade: boleto impresso, lanterna, zoom e tempo de leitura
  - [ ] som da leitura em voz alta nos leitores de PDF e de documentos
  - [ ] impressão do PDF numa impressora de verdade
- [ ] **Abertura acima de 3 s** no Release (emulador, 23/12/2026): mediana de 3,7 s com a câmera e 3,4 s no commit anterior (`b510020`), dez aberturas de cada, com muita variação. Em 21/12 eram 2,2 s, e a câmera não explica a diferença.
  - Medir num aparelho de verdade ou com o emulador recém-criado. Se continuar, comparar com a versão de 21/12.
  - Para ganhar tempo: adiar a montagem do que fica abaixo da dobra na Home (Home e Shell somavam ~1,1 s).
- [ ] **Modo Apresentar da câmera.**
- [ ] **Documento muito longo:** o leitor não recicla os blocos que saem da tela. Com mais de mil montados, girar o aparelho engasga uns 4 s no Release (emulador), e a busca de um termo do fim leva uns 15 s. O próximo passo seria uma lista virtualizada (`CollectionView`).

### Windows, à mão

As capturas automatizadas só abrem rotas, e a UI Automation derruba o app (veja Bugs conhecidos). Falta clicar e conferir:

- [ ] a aba Lado a lado, o copiar código, a busca e os filtros
- [ ] arrastar a janela pela barra de título
- [ ] arrasto com o mouse nos controles Custom (`PanGestureRecognizer`) e nas folhas inferiores
- [ ] abrir e fechar o Expander, o FAB (toque e rolagem) e os Chips
- [ ] soltar arquivos no Envio de arquivos
- [ ] leitores de PDF e de documentos: cliques e "salvar como"
- [ ] gráficos do Microcharts
- [ ] câmera na versão Release, que só foi compilada
- [ ] leitor de código: ler um código de verdade com a webcam (os quadros chegam, mas nenhum código foi posto na frente dela)
- [ ] **Tela da câmera que não apareceu** por cima da página numa rodada com a webcam (23/12/2026). Não se repetiu, e a causa não foi encontrada.

### Visual

- [ ] **Estrelas através do vidro:** no tema Vidro, as estrelas do fundo aparecem através dos botões e cards translúcidos, como um ponto solto ao lado do texto. Avaliar apagá-las atrás das superfícies.

## 2. Bugs conhecidos

- [ ] **ScrollView + UI Automation derruba o app no Windows** (bug do framework, descrito no README). Testar de novo a cada versão do MAUI e do Windows App SDK.

## 3. Componentes novos

As regras para entrar uma biblioteca estão no [AGENTS.md](AGENTS.md).

- [ ] **Menu lateral** (navigation drawer): o Syncfusion Toolkit tem o `SfNavigationDrawer`.
- [ ] **Animação Lottie / vetorial**: o SkiaSharp.Extended parou no .NET 9; reavaliar quando sair versão para .NET 10.

### CommunityToolkit: o que falta mostrar

Levantamento de 23/12/2026. O app usa o básico do MVVM Toolkit (propriedades e comandos gerados) e, do Toolkit do MAUI, as views prontas. Falta mostrar, nesta ordem:

- [ ] **Formulário completo**: máscara de CPF e telefone (`MaskedBehavior`), validação ao digitar (`ObservableValidator`, `NotifyDataErrorInfo` e os `ValidationBehavior`), botão que só habilita quando tudo está certo (`CanExecute` e `NotifyCanExecuteChangedFor`) e envio com cancelar (`IncludeCancelCommand`).
- [ ] **Estados de tela** (`StateContainer`): carregando, vazio, erro e pronto.
- [ ] **Toque e layouts**: `TouchBehavior`, `DockLayout` e `UniformItemsLayout`.
- [ ] **Fala para texto** (`SpeechToText`), como campo de busca por voz.

Nas telas do próprio app entra só o que resolve algo: o catálogo não precisa de `Messenger`, por exemplo. O Snackbar fica de fora porque no Windows vira notificação do sistema (ADR-007).

### Mídia e documentos

- [ ] **Mini player fixo** (`Tocando agora`) no player de áudio.
- [ ] **Marca d'água com texto selecionável:** hoje a cópia do PDF vira imagem. Seria preciso uma lib que edite PDF (avaliar PDFsharp, MIT).

## 4. Design e movimento (direção "ousada")

- [ ] **Barra que se recolhe ao rolar** para baixo e volta ao rolar para cima, no celular.
- [ ] **Microinterações:** falta o realce do botão copiar.
- [ ] **Fundo ambiente que reage**: as manchas puxam levemente para o ponteiro ou o toque, ou mudam de tom conforme a categoria.

## 5. Produto (PRD)

- [ ] **Favoritos e histórico** dos componentes vistos (SQLite já está no projeto).
- [ ] **Exportar snippet** como arquivo ou compartilhar (`Share`).
- [ ] **Localização** com `.resx` (pt-BR e en-US), conforme o PRD.
- [ ] **Busca por propriedade** (ex.: "CornerRadius") usando os Docs.
- [ ] **Tela "Sobre"** com as libs usadas e as licenças.

## 6. Qualidade e entrega

- [ ] **Acessibilidade**: `SemanticProperties` nos controles Custom, contraste do Vidro (texto sobre manchas claras) e ordem de foco.
- [ ] **Testes de UI** (Appium) para os fluxos principais, quando o bug de UIA do Windows for corrigido.
- [ ] **CI**: o workflow atual compila e testa. Adicionar os artefatos Windows e Android (APK) e o build com `TreatWarningsAsErrors`.
- [ ] **Desempenho**: medir a abertura do catálogo em aparelho Android modesto.
- [ ] **PR da `develop` para a `main`**: os commits já estão na `develop` (identidade pessoal, mensagens em pt-BR); a `main` só tem o commit inicial, então o README novo ainda não aparece na página do repositório.
- [ ] **Capturas no README** quando os componentes estiverem completos: Home nos 3 temas, Detalhe com Lado a lado, Catálogo no Vidro e o celular (390 px). Guardar em `docs/images` e atualizar os selos de contagem (componentes e variantes).

## 7. Publicação na Play Store (mais para o final)

Pedido do dono em 23/12/2026. **O prazo depende do tipo de conta:** conta pessoal criada depois de 13/11/2023 precisa de um teste fechado com 12 pessoas por 14 dias seguidos antes de liberar a produção. Vale criar a conta e chamar os testadores antes de o resto ficar pronto.

- [ ] **Conta no Play Console** (feita pelo dono): pessoal ou de organização, com verificação de identidade.
- [ ] **Chave de assinatura** guardada fora do repositório, com cópia de segurança, e a Assinatura de apps do Google Play ligada.
- [ ] **Pacote AAB** no Release, assinado. Conferir as arquiteturas (arm64 e x64), o tamanho e a API alvo (a loja exige a 36).
- [ ] **Versão:** hoje é `0.1.0`, código `1`. O código precisa subir a cada envio.
- [ ] **Permissões:** revisar câmera, microfone e armazenamento no manifesto, e tirar o que não for usado.
- [ ] **Política de privacidade** numa página pública, e o formulário de segurança dos dados.
- [ ] **Página da loja:** nome, descrições, ícone de 512 px, imagem de destaque e capturas do celular.
- [ ] **Licenças e marcas:** créditos das bibliotecas e do Big Buck Bunny dentro do app (tela "Sobre", na seção 5).
- [ ] **Teste interno, teste fechado e produção**, nesta ordem.

## 8. iOS (mais para o final)

Teste de 23/12/2026, numa cópia fora do repositório: a Lib e o App compilam para `net10.0-ios` no Windows, sem erro nem aviso, só com o `AppDelegate` e o `Info.plist` a mais. Isso prova que o C# e as bibliotecas servem, não que o app abre: para rodar, assinar e publicar é preciso um Mac com Xcode (ou um serviço que alugue um).

- [ ] **Ligar o alvo `net10.0-ios`** na Lib e no App, com `Platforms/iOS` e, no `Info.plist`, os textos de câmera, microfone e fotos (sem eles o iOS fecha o app). Decidir se ele entra em todo build ou só quando pedido, para não deixar o do dia a dia mais lento.
- [ ] **O que no iOS não funciona ou fica mais simples,** porque só tem código próprio de Android e Windows:
  - [ ] visualizador de PDF (PDFKit) e impressão
  - [ ] quadros ao vivo do leitor de código, foco e exposição da câmera
  - [ ] voo entre páginas (`Hero`) e recorte do cabeçalho (`EdgeClip`)
  - [ ] campos sem borda (`Strip`) e fonte dos gráficos
  - [ ] rolagem contra arrasto (`GestureScrollView`), tela cheia, "reduzir movimento" e salvar na galeria
- [ ] **Compilar no CI** com um executor macOS, para o iOS não quebrar sem ninguém ver.
- [ ] **Testar no simulador e num iPhone.**

# Roadmap

O que ainda falta no Component Gallery, em ordem de prioridade. Só entram itens pendentes: o que ficou pronto sai daqui e continua no histórico do Git.

**Prioridade atual (decisão do dono em 17/12/2026): o mobile.** Corrigir e otimizar o Android em aspecto geral antes de voltar aos outros itens.

## 1. Verificação pendente

### Mobile (prioridade)

- [ ] **Aparelho físico,** de preferência modesto. Até aqui, tudo rodou só no emulador, que usa uma GPU traduzida. Conferir:
  - [ ] fluidez (no emulador, ~23 ms por quadro), bateria e o custo do fundo animado
  - [ ] gestos com o dedo de verdade (no emulador foram simulados)
  - [ ] câmera: flash, lanterna e som do vídeo
  - [ ] leitor de código com papel de verdade: boleto impresso, lanterna, zoom e tempo de leitura
  - [ ] som da leitura em voz alta nos leitores de PDF e de documentos
  - [ ] fala para texto com a voz ao vivo: volume na esfera, palpites e ditado seguido (no emulador, só gravação e frases de exemplo)
  - [ ] impressão do PDF numa impressora de verdade
  - [ ] tempo de abertura no Release: o do emulador muda com a velocidade da máquina e só serve para comparar versões

### Windows, à mão

As capturas automatizadas só abrem rotas, e a UI Automation derruba o app (veja Bugs conhecidos). Falta clicar e conferir:

- [ ] a aba Lado a lado, o copiar código, a busca e os filtros
- [ ] a barra que se recolhe com a roda do mouse (janela estreita) e a luz do fundo seguindo o mouse
- [ ] arrastar a janela pela barra de título
- [ ] arrasto com o mouse nos controles Custom (`PanGestureRecognizer`) e nas folhas inferiores
- [ ] List: escolher uma e várias linhas, arquivar e desfazer, reordenar com o mouse, rolagem infinita e atalhos dos grupos (só o visual foi conferido)
- [ ] Layouts, nível Base: escolher um bloco com o mouse e mudar as propriedades do FlexLayout (só o visual foi conferido)
- [ ] Form, nível Base: preencher os campos e ver o botão do MultiTrigger liberar (só o visual foi conferido)
- [ ] Animação Lottie: arrastar a cena com o mouse, os botões e abrir um arquivo do computador (só o visual foi conferido)
- [ ] tela Sobre: abrir pelo menu, ler uma licença, voltar e abrir o site (só o visual foi conferido)
- [ ] abrir e fechar o Expander, o FAB (toque e rolagem) e os Chips
- [ ] soltar arquivos no Envio de arquivos
- [ ] leitores de PDF e de documentos: cliques e "salvar como"
- [ ] gráficos do Microcharts
- [ ] câmera na versão Release, que só foi compilada
- [ ] leitor de código: ler um código de verdade com a webcam (os quadros chegam, mas nenhum código foi posto na frente dela)
- [ ] fala para texto: tocar no microfone e falar (o reconhecedor em português está instalado, mas nenhuma fala passou por ele)
- [ ] menu lateral: arrastar com o mouse, escolher itens, fixar e soltar o menu em tela cheia (só as telas e os menus já abertos foram conferidos)
- [ ] mini player de áudio: puxar com o mouse para cima, para os lados e para baixo, arrastar a onda e pausar pela tecla de mídia
- [ ] **Tela da câmera que não apareceu** por cima da página numa rodada com a webcam (23/12/2026). Não se repetiu, e a causa não foi encontrada.

### Visual

- [ ] **Estrelas através do vidro:** no tema Vidro, as estrelas do fundo aparecem através dos botões e cards translúcidos, como um ponto solto ao lado do texto. Avaliar apagá-las atrás das superfícies.

## 2. Bugs conhecidos

- [ ] **ScrollView + UI Automation derruba o app no Windows** (bug do framework, descrito no README). Testar de novo a cada versão do MAUI e do Windows App SDK.

## 3. Componentes novos

As regras para entrar uma biblioteca estão no [AGENTS.md](AGENTS.md).

- [ ] **Lottie com o controle pronto** (SkiaSharp.Extended, `SKLottieView`): vira mais uma aba da Animação Lottie quando publicarem a versão com .NET 10, que já está no código deles. Em 29/12/2026, a última no NuGet (3.0.0) só tinha .NET 9 e não compilava no Windows.

## 4. Produto (PRD)

- [ ] **Exportar snippet** como arquivo ou compartilhar (`Share`).
- [ ] **Localização** com `.resx` (pt-BR e en-US), conforme o PRD.
- [ ] **Busca por propriedade** (ex.: "CornerRadius") usando os Docs.
- [ ] **Versão do banco:** hoje o `AppDatabase` só cria as tabelas. Guardar a versão em `PRAGMA user_version` e aplicar as mudanças em ordem, sem adotar o EF Core.
- [ ] **API de verdade:** ligar um exemplo de Estados de tela a uma API com `HttpClient`, no lugar dos dados simulados.
- [ ] **Sincronizar os favoritos entre aparelhos:** depende do item anterior e exige criar um servidor, com login.

## 5. Qualidade e entrega

- [ ] **Acessibilidade**: `SemanticProperties` nos controles Custom, contraste do texto terciário direto no fundo, no Claro e no Escuro (2,7 e 2,6:1 no pior ponto da luz; o mínimo do AA é 4,5:1, e o Vidro já está acima) e ordem de foco.
- [ ] **Testes de UI** (Appium) para os fluxos principais, quando o bug de UIA do Windows for corrigido.
- [ ] **CI**: o workflow atual compila e testa. Adicionar os artefatos Windows e Android (APK) e o build com `TreatWarningsAsErrors`.
- [ ] **Desempenho**: medir a abertura e a rolagem do catálogo em aparelho Android modesto. Com a estrela em cada linha, a rolagem bem rápida ainda atrasa mais quadros no emulador (17% contra 12% sem ela, média de três rodadas em 28/12/2026); o quadro típico ficou igual. O próximo passo seria medir a montagem de cada linha. Medir também a Animação Lottie: no emulador, em 29/12/2026, a cena tocando levou cerca de 36 ms por quadro, contra 19 ms parada.
- [ ] **PR da `develop` para a `main`**: os commits já estão na `develop` (identidade pessoal, mensagens em pt-BR); a `main` só tem o commit inicial, então o README novo ainda não aparece na página do repositório.
- [ ] **Capturas no README** quando os componentes estiverem completos: Home nos 3 temas, Detalhe com Lado a lado, Catálogo no Vidro e o celular (390 px). Guardar em `docs/images` e atualizar os selos de contagem (componentes e variantes).

## 6. Publicação na Play Store (mais para o final)

Pedido do dono em 23/12/2026. **O prazo depende do tipo de conta:** conta pessoal criada depois de 13/11/2023 precisa de um teste fechado com 12 pessoas por 14 dias seguidos antes de liberar a produção. Vale criar a conta e chamar os testadores antes de o resto ficar pronto.

- [ ] **Conta no Play Console** (feita pelo dono): pessoal ou de organização, com verificação de identidade.
- [ ] **Identificador do app** (`tech.azincourt.componentvault`): decidir antes do primeiro envio, porque depois não muda. O nome já é Component Gallery (decidido em 29/12/2026).
- [ ] **Descrição curta da loja** com "para .NET MAUI", que não entra no nome: a Microsoft pede nome de app sem as marcas dela. Juntar o aviso de que o app é independente.
- [ ] **Nome embaixo do ícone:** no emulador, "Component Gallery" aparece cortado ("Component ..."). Um rótulo de uns 10 caracteres, só para o ícone, resolveria (`Label` na `MainActivity`).
- [ ] **Chave de assinatura** guardada fora do repositório, com cópia de segurança, e a Assinatura de apps do Google Play ligada.
- [ ] **Pacote AAB** no Release, assinado. Conferir as arquiteturas (arm64 e x64), o tamanho e a API alvo (a loja exige a 36).
- [ ] **Versão:** hoje é `0.1.0`, código `1`. O código precisa subir a cada envio.
- [ ] **Permissões:** revisar câmera, microfone e armazenamento no manifesto, e tirar o que não for usado.
- [ ] **Política de privacidade:** o texto está em [docs/politica-de-privacidade.md](docs/politica-de-privacidade.md). Falta revisar, preencher contato e data, publicar numa página aberta e pôr o link na tela Sobre, que a loja também exige.
- [ ] **Formulário de segurança dos dados:** rascunho das respostas em [docs/play-seguranca-dos-dados.md](docs/play-seguranca-dos-dados.md).
- [ ] **Página da loja:** nome, descrições, ícone de 512 px, imagem de destaque e capturas do celular.
- [ ] **Licenças e marcas:** os créditos já estão na tela Sobre. Conferir se algo mudou desde 29/12/2026 e juntar o link da política de privacidade a ela.
- [ ] **Teste interno, teste fechado e produção**, nesta ordem.

## 7. iOS (mais para o final)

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

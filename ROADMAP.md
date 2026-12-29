# Roadmap

O que ainda falta no Component Gallery, em ordem de prioridade. Só entram itens pendentes: o que ficou pronto sai daqui e continua no histórico do Git.

**Decisão do dono em 29/12/2026:** o app é distribuído por Release no GitHub, e a pessoa baixa e instala por lá. Nada pago entra. A Play Store fica por último, só para o portfólio, e o iOS saiu da lista.

O que tem a marca `dono` depende do dono: uma escolha, uma senha, um aparelho ou uma conta. O resto dá para fazer sem ele.

## 1. Release no GitHub

- [ ] **Página do app** (landing page) no GitHub Pages, que é grátis em repositório público: o que é, capturas, os quatro níveis, botão de baixar que aponta para o último Release, como instalar no Android e no Windows, e o aviso de que o app não é da Microsoft.
- [ ] **Capturas,** usadas na página e no README: Home nos 3 temas, Detalhe com Lado a lado, Catálogo no Vidro e o celular. Guardar em `docs/images` e conferir os selos de contagem.
- [ ] **Atualização pelo próprio app** (pedido do dono em 29/12/2026): avisar que há versão nova, baixar e abrir a instalação. Convém entrar já no primeiro Release, porque quem instalar uma versão sem isso nunca será avisado.
  - [ ] Conferir o último Release na API do GitHub, no máximo uma vez por dia e sem atrasar a abertura. Sem internet, não dizer nada. Na tela Sobre: a versão instalada, "Procurar atualização" e um botão para desligar a conferência automática.
  - [ ] Mostrar o que mudou e o tamanho antes de baixar, com progresso e cancelar. Conferir o arquivo pelo `SHA256SUMS.txt` antes de abrir.
  - [ ] **Android:** pede a permissão `REQUEST_INSTALL_PACKAGES`, e a pessoa confirma a instalação numa tela do sistema. Só atualiza por cima se a chave de assinatura for a mesma.
  - [ ] **Windows:** o app não troca os próprios arquivos enquanto está aberto. Avaliar um auxiliar que troca a pasta e reabre; se não compensar, abrir a página do Release.
  - [ ] Rever os documentos de privacidade: o app passa a falar com o GitHub.
  - [ ] Deixar de fora de um pacote da Play Store, que não aceita app que se atualiza por conta própria.
- [ ] `dono` **Chave de assinatura:** criar, guardar fora do repositório com cópia de segurança, e pôr nos segredos do GitHub: `ANDROID_KEYSTORE_BASE64` (o arquivo em base64), `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` e `ANDROID_KEY_PASSWORD`. O CI do Release já lê esses nomes. Se ela se perder, ninguém consegue atualizar o app instalado.
- [ ] `dono` **Ligar o GitHub Pages** nas configurações do repositório.
- [ ] `dono` **PR da `develop` para a `main`**: a `main` só tem o commit inicial, então o README novo ainda não aparece na página do repositório.

**Instalar fora da loja, no Brasil:** a verificação de desenvolvedor do Android vale desde 30/09/2026 só para as lojas participantes, e ainda não para o APK baixado direto. Ela se amplia em 2027. Daí em diante, sem registro, a pessoa libera a instalação uma vez no aparelho, com um dia de espera. A conta limitada é grátis e serve até 50 aparelhos ([perguntas frequentes do Google](https://developer.android.com/developer-verification/guides/faq)).

## 2. Qualidade

### Revisão geral com as skills

Uma passada pelo app inteiro para cada uma, com um commit por revisão. As regras do `AGENTS.md` valem mais que as das skills.

- [ ] **Visual, com a `impeccable`:** Início, Catálogo, Detalhe (as quatro abas), Apresentar, Sobre e Licença, nos 3 temas, no celular e na janela larga. Olhar hierarquia, espaçamento, tipografia, contraste, estados e movimento. Listar os achados por gravidade e mostrar ao dono o que mudar a aparência antes de mexer.
- [ ] **Leitor de tela, com a `maui-accessibility`:** `SemanticProperties` nos controles Custom, títulos, avisos do que muda na tela e ordem de foco. Conferir com o TalkBack no emulador.
- [ ] **Textos em português, com a `better-portuguese`:** revisar o app inteiro, para ficarem naturais. Vem antes da tradução, senão o inglês herda os problemas. Nomes de API e trechos de código não mudam.

### Pontos já conhecidos

- [ ] **Contraste:** o texto terciário direto no fundo, no Claro e no Escuro, chega a 2,7 e 2,6:1 no pior ponto da luz. O mínimo do AA é 4,5:1, e o Vidro já está acima.
- [ ] **Estrelas através do vidro:** no tema Vidro, as estrelas do fundo aparecem através dos botões e cards translúcidos, como um ponto solto ao lado do texto. Avaliar apagá-las atrás das superfícies.
- [ ] **Desempenho, no emulador:** com a estrela em cada linha, a rolagem bem rápida do catálogo ainda atrasa mais quadros (17% contra 12% sem ela, média de três rodadas em 28/12/2026); o quadro típico ficou igual. O próximo passo seria medir a montagem de cada linha. A cena do Lottie tocando levou cerca de 36 ms por quadro em 29/12/2026, contra 19 ms parada.
- [ ] `dono` **Aparelho físico,** de preferência modesto. Até aqui, tudo rodou só no emulador, que usa uma GPU traduzida. Conferir:
  - [ ] fluidez (no emulador, ~23 ms por quadro), bateria e o custo do fundo animado
  - [ ] gestos com o dedo de verdade (no emulador foram simulados)
  - [ ] câmera: flash, lanterna e som do vídeo
  - [ ] leitor de código com papel de verdade: boleto impresso, lanterna, zoom e tempo de leitura
  - [ ] som da leitura em voz alta nos leitores de PDF e de documentos
  - [ ] fala para texto com a voz ao vivo: volume na esfera, palpites e ditado seguido (no emulador, só gravação e frases de exemplo)
  - [ ] impressão do PDF numa impressora de verdade
  - [ ] tempo de abertura no Release: o do emulador muda com a velocidade da máquina e só serve para comparar versões
  - [ ] rolagem do catálogo e Animação Lottie, para comparar com o emulador

### Windows, à mão

As capturas automatizadas só abrem rotas, e a UI Automation derruba o app (veja "Esperando terceiros"). Falta clicar e conferir. Boa parte dá para tentar sem o dono, com o computador livre; voz, webcam e tecla de mídia precisam dele.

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

## 3. Melhorias

- [ ] **Exportar snippet** como arquivo ou compartilhar (`Share`).
- [ ] **Busca por propriedade** (ex.: "CornerRadius") usando os Docs.
- [ ] **Versão do banco:** hoje o `AppDatabase` só cria as tabelas. Guardar a versão em `PRAGMA user_version` e aplicar as mudanças em ordem, sem adotar o EF Core. Precisa entrar antes da primeira mudança nas tabelas depois de um Release.
- [ ] **Localização** com `.resx` (pt-BR e en-US), conforme o PRD. Depois de traduzir, passar a `humanizer` nos textos em inglês.
- [ ] **API de verdade:** ligar um exemplo de Estados de tela a uma API com `HttpClient`, no lugar dos dados simulados. Só com uma API grátis e sem chave.

## 4. Esperando terceiros

- [ ] **ScrollView + UI Automation derruba o app no Windows** (bug do framework, descrito no README). Testar de novo a cada versão do MAUI e do Windows App SDK.
- [ ] **Testes de UI** (Appium) para os fluxos principais, quando o bug de UIA do Windows for corrigido.
- [ ] **Lottie com o controle pronto** (SkiaSharp.Extended, `SKLottieView`): vira mais uma aba da Animação Lottie quando publicarem a versão com .NET 10, que já está no código deles. Em 29/12/2026, a última no NuGet (3.0.0) só tinha .NET 9 e não compilava no Windows.

As regras para entrar uma biblioteca estão no [AGENTS.md](AGENTS.md).

## 5. Por último, talvez nunca

### Play Store, só para o portfólio

A conta no Play Console é paga (US$ 25). Conta pessoal criada depois de 13/11/2023 precisa de um teste fechado com 12 pessoas por 14 dias seguidos antes de liberar a produção.

- [ ] **Conta no Play Console** (feita pelo dono): pessoal ou de organização, com verificação de identidade.
- [ ] **Descrição curta da loja** com "para .NET MAUI", que não entra no nome: a Microsoft pede nome de app sem as marcas dela. Juntar o aviso de que o app é independente.
- [ ] **Pacote AAB** no Release, assinado. Conferir as arquiteturas (arm64 e x64), o tamanho e a API alvo (a loja exige a 36).
- [ ] **Política de privacidade:** o texto está em [docs/politica-de-privacidade.md](docs/politica-de-privacidade.md). Falta revisar, preencher contato e data (o dono põe o e-mail na hora de publicar), publicar numa página aberta e pôr o link na tela Sobre, que a loja também exige.
- [ ] **Formulário de segurança dos dados:** rascunho das respostas em [docs/play-seguranca-dos-dados.md](docs/play-seguranca-dos-dados.md).
- [ ] **Página da loja:** nome, descrições, ícone de 512 px, imagem de destaque e capturas do celular.
- [ ] **Teste interno, teste fechado e produção**, nesta ordem.

### Servidor

- [ ] **Sincronizar os favoritos entre aparelhos:** depende da "API de verdade" (seção 3) e exige criar um servidor, com login.

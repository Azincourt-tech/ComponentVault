# Roadmap

O que ainda falta no Component Gallery, em ordem de prioridade. Só entram itens pendentes: o que ficou pronto sai daqui e continua no histórico do Git.

**Ordem definida pelo dono em 31/12/2026:** primeiro o que dá para fazer sem ele, depois o que depende dele e, com isso resolvido, o Release.

**Distribuição, decidida em 29/12/2026:** o app sai por Release no GitHub, e a pessoa baixa e instala por lá. Nada pago entra. A Play Store fica por último, só para o portfólio, e o iOS saiu da lista.

## 1. Sem depender do dono

Na ordem em que vale a pena fazer: o que muda a aparência vem antes das imagens do site, para elas não serem feitas duas vezes.

### Achados da revisão geral

Revisão de 31/12/2026: as 210 variantes e as páginas do app, no Windows e no Android.

**Defeitos**

- [ ] **Interruptor "Estilizado" azul no Windows:** quando o tema muda com o Início fora da tela, ele volta com a cor do sistema. O MAUI perde o `OnColor` na troca do tema nativo; pôr a cor de novo no `PaletteChanged`.
- [ ] **Button da Syncfusion no Claro:** o ícone da área de "Contorno tracejado" sai branco e some, no Windows e no Android. A cor escrita no `ImageSource` é lida uma vez só (veja o `ButtonIconColor`).
- [ ] **Formulário da Syncfusion:** os campos de número saem com o contorno do sistema, reto e branco no Escuro, no meio dos nossos, arredondados.
- [ ] **PDF no Windows:** em "Buscar dentro do documento", a frase manda ter Android 15. No Windows, dizer só que o leitor do sistema não busca.
- [ ] **Layouts, Estilizado:** com seis colunas, "Guardadas" se parte em "Guardada" e "s".
- [ ] **Button da Syncfusion em janela estreita:** "Solte os arquivos aqui ou clique para escolher" sai cortado, sem reticências. O texto do `SfButton` não quebra linha: usar uma frase mais curta.
- [ ] **Fala para texto, Custom, no celular:** quando as frases sugeridas ocupam duas linhas, a segunda encosta no título "Reservar falando".
- [ ] **Assinatura, Custom, no celular:** "3 volumes entregues às 14:20" perde o "14:20".
- [ ] **Layouts, Custom, no celular:** o botão "Embaralhar" perde a última letra.
- [ ] **Seletor de nível, no celular:** o nível escolhido no fim da faixa às vezes para embaixo da seta (visto no Chips e no Carousel, em "Syncfusion Toolkit").
- [ ] **Envio de arquivos, Custom, no celular:** o tempo que falta quebra e deixa um "s" sozinho na linha de baixo. E "faltam 1 s" deve ser "falta 1 s".

**Consistência**

- [ ] **"5 versões":** a página do componente e os cards dizem "versões", e o resto do app e o site dizem "variantes".
- [ ] **Título do Início:** quebra em "Um componente, quatro / jeitos.". Quebrar depois da vírgula, como no site.
- [ ] **Chips da Syncfusion:** o texto diz "raio de pílula", mas os cantos saem quase retos.
- [ ] **Player de áudio, Base:** o texto fala de "um retângulo preto", e no Android, parado, ele é branco.
- [ ] **Vistos por último:** os cards cortam nomes comuns ("Segmented c…", "Syncfusion Too…"). Alargar um pouco ou deixar o nome em duas linhas.
- [ ] **Sharpnado, controle segmentado:** cantos retos e cor invertida (branco no Escuro, quase preto no Claro), diferente de todos os outros.
- [ ] **Campos da UraniumUI no Escuro:** a dica dentro do campo é pequena e tem pouco contraste.

**Aparência**

- [ ] **Exemplos estreitos no Windows:** FAB, Bottom sheet, Popup, Card, Carousel e Picker mostram uma peça do tamanho de um celular encostada à esquerda, com um vazio do lado direito. Aproveitar o espaço com um segundo estado do mesmo exemplo, ou com a explicação ao lado.
- [ ] **Paginação, Custom:** o cartão "Pôr do sol" é um bloco laranja liso. Usar uma das fotos do catálogo.

### Imagens do site

Pedido do dono em 30/12/2026: imagens melhores, no celular e no Windows, e uma gama maior para mostrar.

- [ ] **Capturas maiores:** hoje são 360x800 no celular e 1024x706 na janela, e ficam sem nitidez em tela de alta densidade e no notebook em tela cheia. Fazer com o dobro do tamanho, em WebP, e comparar o peso: as de agora somam 9,5 MB.
- [ ] **As variantes:** hoje só o nível Custom tem captura, 56 das 210. Capturar também Base, Estilizado e Biblioteca, no celular e na janela, e pôr no catálogo um jeito de trocar de nível. No notebook, as abas dos níveis já existem na imagem e hoje só mostram um aviso.
- [ ] **Tema Vidro:** os componentes só têm captura no Claro e no Escuro, e com a página no Vidro aparece a do Escuro.
- [ ] **Telas com texto antigo:** as três do Início no celular (`celular-*.jpg`), que aparecem na cena e ainda dizem "Do controle cru ao acabado", e as do Card e do Glass, que ainda mostram "vault".
- [ ] **Imagem de compartilhamento** (`og:image`): hoje é a janela do catálogo. Trocar por uma da cena, com a pilha ou o notebook.

Decidir antes como gerar tudo de uma vez: são 210 variantes, dois aparelhos e três temas, mais de mil imagens. O `COMPONENTVAULT_LINK` faz uma captura da janela a cada 3 s. Medir também quanto isso pesa no repositório.

### Windows, com o mouse

As capturas automatizadas só abrem rotas, e a UI Automation derruba o app (veja "Esperando terceiros"). Falta clicar e conferir, com o computador livre.

- [ ] a aba Lado a lado, o copiar código, a busca e os filtros
- [ ] a mãozinha e o destaque ao passar o mouse, em todas as páginas (o destaque foi conferido por código, e a mãozinha, só no programa: falta um mouse de verdade)
- [ ] abrir e fechar o menu do app com o mouse e arrastar a janela pelo alto dele
- [ ] menu lateral do app: o botão de voltar do mouse e as dicas ao parar em cima de cada ícone (teclado, clique, busca e larguras já foram conferidos)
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
- [ ] menu lateral (o componente): arrastar com o mouse, escolher itens, fixar e soltar o menu em tela cheia (só as telas e os menus já abertos foram conferidos)
- [ ] mini player de áudio: puxar com o mouse para cima, para os lados e para baixo, e arrastar a onda

### Desempenho

- [ ] **No emulador:** com a estrela em cada linha, a rolagem bem rápida do catálogo ainda atrasa mais quadros (17% contra 12% sem ela, média de três rodadas em 28/12/2026); o quadro típico ficou igual. O próximo passo seria medir a montagem de cada linha. A cena do Lottie tocando levou cerca de 36 ms por quadro em 29/12/2026, contra 19 ms parada.

- [ ] **Memória que não volta, no Android:** depois de umas 240 telas abertas em seguida, no Debug, o app estava com 528 MB e 42 mil referências, e cada tela levava mais de 15 s para abrir. As telas simples devolvem o que usam (Button Custom e Syncfusion, sete vezes cada). Achar quais exemplos ficam presos: abrir cada um várias vezes, com uma coleta no fim, e comparar as referências (linha `ready` do `CVDEV`).

### Melhorias

- [ ] **Localização** com `.resx` (pt-BR e en-US), conforme o PRD. Depois de traduzir, passar a `humanizer` nos textos em inglês.
- [ ] **Coleções:** listas que a pessoa cria com vários componentes, como "Para o meu projeto". Um componente pode estar em mais de uma.
  - **No banco,** seriam as primeiras tabelas ligadas entre si: a coleção e os itens dela, que guardam só o id do componente. O catálogo continua no código.
  - **Antes de começar,** saber se o dono quer o EF Core (seção 2), para não escrever as tabelas duas vezes.
  - **Dado novo:** revisar a política de privacidade e o formulário de segurança dos dados na mesma mudança.

## 2. Com o dono, antes do Release

### Escolhas

- [ ] **Botões da UraniumUI em verde:** é a cor de fábrica da biblioteca, sem relação com a paleta, e o texto claro sobre ela tem pouco contraste. Mostrar as duas opções, e o dono escolhe: a lib crua ou as cores do app, como já fazem os campos e os da Syncfusion. Se a escolha vier antes das imagens do site, as capturas dela não precisam ser refeitas.
- [ ] **EF Core com Migrations** no lugar do `sqlite-net`: o dono pensa em trocar, e as coleções dão um bom motivo. Medir antes a abertura e o tamanho no Release do Android, em branch separada e só quando ele pedir. Antes do primeiro Release sai mais barato, porque ninguém tem o banco instalado.

### Aparelho físico

De preferência modesto. Até aqui, tudo rodou só no emulador, que usa uma GPU traduzida.

- [ ] fluidez (no emulador, ~23 ms por quadro), bateria e o custo do fundo animado
- [ ] gestos com o dedo de verdade (no emulador foram simulados)
- [ ] câmera: flash, lanterna e som do vídeo
- [ ] leitor de código com papel de verdade: boleto impresso, lanterna, zoom e tempo de leitura
- [ ] som da leitura em voz alta nos leitores de PDF e de documentos
- [ ] fala para texto com a voz ao vivo: volume na esfera, palpites e ditado seguido (no emulador, só gravação e frases de exemplo)
- [ ] impressão do PDF numa impressora de verdade
- [ ] tempo de abertura no Release: o do emulador muda com a velocidade da máquina e só serve para comparar versões
- [ ] rolagem do catálogo e Animação Lottie, para comparar com o emulador

### Windows, com webcam, voz e teclado

- [ ] câmera na versão Release, que só foi compilada
- [ ] **Tela da câmera que não apareceu** por cima da página numa rodada com a webcam (23/12/2026). Não se repetiu, e a causa não foi encontrada.
- [ ] leitor de código: ler um código de verdade com a webcam (os quadros chegam, mas nenhum código foi posto na frente dela)
- [ ] fala para texto: tocar no microfone e falar (o reconhecedor em português está instalado, mas nenhuma fala passou por ele)
- [ ] mini player de áudio: pausar pela tecla de mídia

## 3. Release no GitHub

Depende do dono, nesta ordem. Com a chave pronta, a tag `v0.1.0` gera o rascunho do Release, que ele publica antes de ligar a página.

- [ ] **Chave de assinatura:** criar, guardar fora do repositório com cópia de segurança, e pôr nos segredos do GitHub: `ANDROID_KEYSTORE_BASE64` (o arquivo em base64), `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` e `ANDROID_KEY_PASSWORD`. O CI do Release já lê esses nomes. Se ela se perder, ninguém consegue atualizar o app instalado.
- [ ] **PR da `develop` para a `main`**: a `main` só tem o commit inicial, então o README novo ainda não aparece na página do repositório.
- [ ] **Ligar o GitHub Pages** (Settings, Pages, Source "GitHub Actions"), depois do PR para a `main` e do primeiro Release: a página é publicada da `main`, e os botões de baixar apontam para o Release.

**Instalar fora da loja, no Brasil:** a verificação de desenvolvedor do Android vale desde 30/09/2026 só para as lojas participantes, e ainda não para o APK baixado direto. Ela se amplia em 2027. Daí em diante, sem registro, a pessoa libera a instalação uma vez no aparelho, com um dia de espera. A conta limitada é grátis e serve até 50 aparelhos ([perguntas frequentes do Google](https://developer.android.com/developer-verification/guides/faq)).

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

- [ ] **Sincronizar os favoritos entre aparelhos:** pede uma API, um banco e login. O objetivo do dono (30/12/2026) é ver como funciona a integração do app com uma API, então ela não precisa ser em .NET.
  - **Onde:** Cloudflare, no plano gratuito. A API fica no Workers, em TypeScript, e o banco no D1, que usa o SQL do SQLite, como o app.
  - **Limites do gratuito,** conferidos em 30/12/2026: por dia, 100 mil chamadas, 5 milhões de linhas lidas e 100 mil gravadas; 500 MB por banco. Os limites por dia somam todos os projetos da conta. Passando deles, as chamadas dão erro até a meia-noite UTC, sem cobrança. Conferir de novo antes de começar ([Workers](https://developers.cloudflare.com/workers/platform/limits/), [D1](https://developers.cloudflare.com/d1/platform/limits/)).
  - **Login** pelo GitHub ou pelo Google, sem senha própria: no gratuito, cada chamada tem só 10 ms de processamento.
  - **No app,** o SQLite continua, e tudo segue funcionando sem internet. A tabela `shelf` precisa guardar quando a estrela foi tirada: hoje essa data não existe, e o outro aparelho devolveria o favorito.
  - **Antes de publicar,** revisar a política de privacidade e o formulário de segurança dos dados: os favoritos passam a sair do aparelho.

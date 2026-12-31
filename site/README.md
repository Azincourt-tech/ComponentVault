# Página do app

A página de divulgação do Component Gallery. É HTML, CSS e JavaScript puros: não há framework, biblioteca nem etapa de build. O que está nesta pasta é exatamente o que vai para o ar.

## Abrir no computador

Precisa só do Node. Na raiz do repositório:

```powershell
node tools/servir-site.mjs
```

A página fica em `http://localhost:4173`. Salvou um arquivo, é só recarregar.

Se você abrir o `index.html` direto, sem o servidor, verá a **versão parada**: o navegador não deixa o WebGL usar imagens do disco. É a mesma versão que aparece para quem não tem WebGL ou pediu menos movimento no sistema.

## Os arquivos

| Arquivo | O que faz |
|---|---|
| `index.html` | Todo o texto da página, a lista do catálogo e os botões de baixar |
| `estilo.css` | As cores dos três temas, no começo do arquivo, e todo o visual |
| `cena.js` | Desenha as placas em 3D, em WebGL2. Só desenha: não sabe nada da rolagem |
| `historia.js` | Decide onde cada placa está em cada ponto da rolagem e cuida do arrasto, dos cliques e das placas que se abrem |
| `amostras.js` | Os 16 exemplos que funcionam quando uma placa do "Lado a lado" se abre |
| `vitrine.js` | O catálogo: a lista, o celular e a troca entre celular e notebook |
| `notebook.js` | O notebook do catálogo, e as imagens da tela e do teclado que a cena usa |
| `ao-vivo.js` | Os oito componentes do catálogo que funcionam na página |
| `pagina.js` | A troca de tema, o voltar ao topo, o botão de segurar, o copiar e os links do Release |
| `img` | Capturas do app |
| `letras` | As fontes. O navegador usa a `.woff2`, que é menor; a `.ttf` é a original e a reserva |

Os scripts são carregados na ordem do `index.html`, e a ordem importa: um usa o que o anterior criou.

## Como a cena funciona

```
rolagem → historia.js (onde está cada placa?) → cena.js (desenha)
                     └→ textos em HTML, por cima do desenho
```

- **São sempre as mesmas quatro placas.** Elas são a pilha do começo, os quatro níveis, o celular e o notebook. Muda só a posição, o giro e o tamanho.
- **Uma unidade da cena é um pixel da página,** com o zero no meio da tela. O que está de frente e em `z = 0` cai exatamente em cima do HTML. É assim que o componente que funciona fica no lugar certo da placa.
- **Cada tema é um material:** pérola no Claro, titânio no Escuro e vidro no Vidro.
- **O último tema da história é sempre o da página,** para não haver emenda com o que vem depois.

**O que foi feito para não pesar:**

- O fundo é calculado num desenho 16 vezes menor e ampliado. Só as estrelas e o grão são feitos no tamanho cheio.
- No Claro e no Escuro, as placas da frente são desenhadas primeiro, e o que fica escondido não é calculado. No Vidro a ordem é a contrária, e o que se vê através dele vem de uma cópia pequena da cena.
- Embaixo do papel e da tela, que são opacos, o metal e o vidro não são calculados.
- Quem não rola a página não baixa as telas do celular e do notebook.
- Parada, a cena desenha 30 quadros por segundo e, depois de uns segundos, 20. Fora da tela, nenhum.
- Se o aparelho não acompanha, o desenho diminui um pouco e volta ao normal quando dá.

A história tem 12 paradas, que estão na lista `paradas`, no `historia.js`. Cada número é a distância do começo, em alturas de tela.

| Parada | O que aparece |
|---|---|
| 0 | A pilha fechada e o título |
| 1 a 4 | Base, Estilizado, Custom e Biblioteca, um de cada vez |
| 5 | Os quatro lado a lado |
| 6 a 8 | O celular, nos três temas |
| 9 a 11 | O notebook, nos três temas |

A função `montar` diz como as placas vão de uma parada à seguinte.

**Há duas ordens de placas, e isso é de propósito.** A pilha segue a ordem em que se conta (`FILA`): Base em cima e Biblioteca embaixo. O celular e o notebook seguem a ordem do ícone (`CAMADAS`), com a tela na placa laranja.

## Como mudar cada coisa

**Um texto.** Quase tudo está no `index.html`. As frases dos níveis, que mudam com o componente escolhido, estão em `frases`, no `historia.js`. Os títulos do notebook saem da função `ordenar`, no mesmo arquivo.

**Uma cor de tema.** As cores são as do app. Mude primeiro em `src/ComponentVault.Lib/Resources/Theme` e depois repita no começo do `estilo.css`. Um teste compara as duas.

**Um componente novo no catálogo.**

1. Ponha o nome e o resumo na lista do `index.html`, iguais aos do app.
2. Ponha as quatro capturas: `img/componentes/claro`, `img/componentes/escuro`, `img/janelas/claro` e `img/janelas/escuro`, com o id do componente como nome.
3. Atualize os totais no texto ("São 56 componentes e 210 variações").

Se faltar algo, o teste diz o quê.

**Fazer um componente do catálogo funcionar na página.** Crie uma função com o id dele no `ao-vivo.js`. O ponto verde na lista aparece sozinho. Para funcionar também no notebook, ponha em `MOLDURA`, no `notebook.js`, a altura da moldura do exemplo na captura da janela, e ajuste o visual em `.nb-encaixe`, no CSS.

**Um componente novo no "Lado a lado".**

1. Ponha as quatro imagens em `img/niveis`, como `nome-base.jpg` e assim por diante, com 712 px de largura.
2. Escreva as quatro frases em `frases`, no `historia.js`.
3. Crie os quatro exemplos no `amostras.js`. Neles, `1em` são 16 px do app.
4. Ponha o botão na `.troca`, no `index.html`.

**As capturas da janela do Windows.** O notebook põe botões invisíveis em cima da captura, nas posições do painel e da barra de título. Se o desenho da janela do app mudar, refaça as capturas e confira as medidas no começo do `notebook.js`.

**Uma fonte.** Troque a `.ttf` em `letras` e rode `node tools/fontes-woff2.mjs`, que faz a `.woff2`.

**Os botões de baixar.** Não precisam de mudança a cada versão: a página pergunta ao GitHub qual é o último Release. Enquanto não houver um, eles levam à página de Releases.

## Antes de publicar

1. Rode os testes, que comparam a página com o app:

   ```powershell
   dotnet test --project tests/ComponentVault.Tests
   ```

2. Olhe os três temas nos tamanhos 390x664, 360x740, 1366x650, 1440x900 e 1867x1273.
3. Ligue "reduzir movimento" no sistema e veja se a versão parada está inteira.
4. Passe pela página só com o teclado: o Tab leva até a parte certa da história, e o Esc fecha uma placa aberta.

A página vai para o ar sozinha quando esta pasta muda na `main` (`.github/workflows/pages.yml`).

As decisões de desenho e as armadilhas já encontradas estão no [AGENTS.md](../AGENTS.md), na seção "Página do app".

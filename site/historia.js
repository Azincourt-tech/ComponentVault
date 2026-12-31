'use strict';
// A história da página: a rolagem entra, e sai onde cada placa está. Quem desenha é a cena.js.
// A pilha do ícone abre, cada nível sai dela como uma gaveta, os quatro ficam lado a lado e depois se juntam num celular,
// que passa pelos três temas e, no fim, deita, alarga e se abre como um notebook. O último tema é sempre o da página:
// quando a cena acaba, não há emenda.

const historia = (() => {
  const raiz = document.documentElement, $ = s => document.querySelector(s), $$ = s => [...document.querySelectorAll(s)];
  // A ordem do ícone, de trás para a frente. É a do celular e a do notebook, que ficam com a tela na placa de Cayenne.
  const CAMADAS = ['base', 'custom', 'biblioteca', 'estilizado'];
  // A ordem em que se conta, e a da pilha, de cima para baixo: cada nível que sai é o de baixo do anterior.
  const FILA = ['base', 'estilizado', 'custom', 'biblioteca'];
  const andar = CAMADAS.map(n => 3 - FILA.indexOf(n)); // 0 é o chão
  const CORES = ['#8B93A1', '#14A394', '#FFBA08', '#E85D04'];
  const TEMAS = ['claro', 'escuro', 'vidro'];
  const ROTEIRO = { claro: ['escuro', 'vidro', 'claro'], escuro: ['claro', 'vidro', 'escuro'], vidro: ['claro', 'escuro', 'vidro'] };
  const camada = Object.fromEntries(CAMADAS.map((n, i) => [n, i]));

  // ---- O componente da vez ----
  const frases = {
    data: ['É o que o sistema entrega, sem nenhum estilo.', 'O mesmo controle recebe as cores, as medidas e os estados do design system.', 'É desenhado do zero quando o controle não dá conta, como esta faixa de três semanas.', 'Vem de um pacote gratuito. Este calendário é o da Syncfusion.'],
    quantidade: ['É o que o sistema entrega. O valor precisa de um texto ao lado.', 'O valor fica entre os botões, e o subtotal acompanha.', 'É desenhado do zero: o número rola na direção da mudança.', 'Vem de um pacote gratuito. O da Syncfusion também deixa digitar o valor.'],
    progresso: ['É o que o sistema entrega: uma barra que não diz o que está carregando.', 'A mesma barra ganha nome, porcentagem e etapas.', 'É desenhado do zero: o anel acompanha o valor sem dar saltos.', 'Vem de um pacote gratuito. O da Syncfusion traz barra, etapas e anel.'],
    campo: ['É o que o sistema entrega. A dica some quando se começa a digitar.', 'O mesmo campo ganha rótulo, ícone e estados de foco e de erro.', 'É desenhado do zero: ao entrar no campo, a dica sobe e vira rótulo.', 'Vem de um pacote gratuito. O da Syncfusion traz texto de ajuda e aviso de erro.'],
  };
  const alternativas = { base: 'Base MAUI', estilizado: 'Estilizado', custom: 'Custom', biblioteca: 'Biblioteca' };
  const opcoes = $$('[data-troca]');
  const legendas = $$('.legendas li');
  let qual = 'data', aoTrocar = () => { };

  function escrever() {
    FILA.forEach((n, i) => {
      $(`.niveis .${n} p`).textContent = frases[qual][i];
      legendas[i].querySelector('span').textContent = frases[qual][i];
      const foto = $(`.niveis .${n} img`);
      foto.src = `img/niveis/${qual}-${n}.jpg`;
      foto.alt = `${opcoes.find(o => o.dataset.troca === qual).textContent}, no nível ${alternativas[n]}`;
      foto.removeAttribute('width'); foto.removeAttribute('height');
    });
  }
  opcoes.forEach(o => o.addEventListener('click', () => {
    if (o.dataset.troca === qual) return;
    qual = o.dataset.troca;
    opcoes.forEach(b => b.setAttribute('aria-pressed', b === o));
    escrever();
    aoTrocar();
  }));

  // ---- Sem WebGL, ou com menos movimento, a página é a parada ----
  const { limitar, misturar, suave, giro, compor, entre, matriz, levar } = Cena;
  const tela = $('#tela');
  let cena = null;
  if (raiz.classList.contains('vivo')) try { cena = new Cena(tela, CORES); } catch (erro) { console.warn('A página vai sem a cena:', erro.message); }
  if (!cena) { raiz.classList.remove('vivo'); return { ir() { return false; }, recomecar() { return false; }, refazer() { } }; }

  const bancada = $('.bancada'), painel = $('.ampliada');
  raiz.classList.add('armando'); // o script chegou: daqui em diante, quem decide se a cena entra é este arquivo
  let desistiu = false;
  const palco = $('.palco'), palcoFixo = $('.cena'), textos = $('.textos'), barra = $('.barra'), dica = $('.dica'), trilha = $('.trilha');
  const materiais = Object.fromEntries(TEMAS.map(t => [t, $(`.materiais [data-material=${t}]`)]));
  const D = 2300; // a distância da câmera
  const GRAU = Math.PI / 180;

  // ---- Medidas ----
  let L, A, U, largo, m, paradas, fim, topoDoPalco = 0, ordem = ROTEIRO[raiz.dataset.tema];
  function medir() {
    [L, A, U] = [palcoFixo.clientWidth, palcoFixo.clientHeight, textos.clientHeight]; // U é o que se vê com a barra do navegador
    largo = matchMedia('(min-width: 861px), (min-aspect-ratio: 6/5)').matches;
    const passo = largo ? 1 : 0.86;
    paradas = [0, 0.9, 1.52, 2.14, 2.76, 3.56, 4.5, 5.2, 5.9, 6.95, 7.65, 8.35].map(v => v * passo);
    fim = paradas[11] + 0.45;
    palco.style.setProperty('--telas', fim + 1);
    const margem = limitar(L * 0.05, 20, 72), x = v => v - L / 2, y = v => A / 2 - v; // de pixels da página para a cena
    m = { x, y };
    // Numa tela larga, texto e peça ficam juntos no meio, e não cada um num canto. "borda" é onde o texto começa.
    const livre = Math.min(L, 1560) - 2 * margem, borda = (L - livre) / 2, em = parte => x(borda + livre * parte);
    if (largo) textos.style.setProperty('--borda', `${borda}px`); else textos.style.removeProperty('--borda');
    if (largo) {
      const util = U - 96 - 66, lado = Math.min(util / 1.52, L * 0.31, 520);
      const titulo1 = document.createRange(); titulo1.selectNodeContents($('.fala h1')); // a pilha começa depois do título
      const centro = Math.min(L - lado * 0.73, Math.max(borda + livre * 0.768, borda + titulo1.getBoundingClientRect().width + 36 + lado * 0.707));
      m.pilha = { x: x(centro), y: y(96 + util / 2), lado, passo: lado * 0.265 };
      const ficha = Math.min(U * 0.5, L * 0.29, 470), monte = ficha * 0.62;
      m.monte = { x: em(0.889), y: y(U * 0.55), lado: monte, passo: monte * 0.3 };
      m.ficha = { x: em(0.594), y: y(U * 0.5), z: 170, lado: ficha };
      const vao = 24, titulo = 84 + U * 0.03 + parseFloat(getComputedStyle($('.lado h2')).fontSize) + 24;
      const s = Math.max(120, Math.min((livre - 3 * vao) / 4, U - titulo - 200)), sobra = borda, folga = (livre - 4 * s) / 3;
      const topo = titulo + Math.max(0, U - titulo - s - 200) * 0.42;
      m.fila = FILA.map((n, i) => ({ esquerda: sobra + i * (s + folga), topo, s }));
      m.folga = folga;
      const alt = Math.min(U - 176, 760);
      m.fone = { x: em(0.62), y: y(88 + (U - 128) / 2), a: alt, l: alt * 0.462 };
      const note = Math.min(L * 0.455, (U - 200) * 1.1, 860), aberta = Math.min(U - 90 - 56, L * 0.46, 640);
      m.note = { x: x(borda + Math.min(470, L * 0.37) + Math.min(80, L * 0.05) + note * 0.56), y: y(98 + (U - 116) / 2), l: note };
      m.grande = { esquerda: borda + livre * 0.7 - aberta / 2, topo: 82 + (U - 82 - aberta) / 2, s: aberta };
    } else {
      const teto = $('.fala').offsetTop + $('.fala').offsetHeight + 8, util = Math.max(230, U - teto - (U > 760 ? 96 : 70));
      const lado = Math.min(util / 1.5, L * 0.64);
      m.pilha = { x: 0, y: y(teto + util / 2), lado, passo: lado * 0.25 };
      const inicio = 92 + 176, resta = U - inicio - 76, ficha = Math.min(L * 0.66, resta * 0.6, 330), monte = ficha * 0.6;
      m.ficha = { x: 0, y: y(inicio + ficha * 0.54), z: 130, lado: ficha };
      m.monte = { x: 0, y: y(inicio + ficha * 1.1 + (resta - ficha * 1.1) * 0.52), lado: monte, passo: monte * 0.17 };
      const vao = 14, topo = 92 + 122, s = Math.max(96, Math.min((L - 2 * margem - vao) / 2, (U - topo - 76 - 2 * 38 - vao) / 2)), folga = Math.min(vao * 2, L - 2 * margem - 2 * s), sobra = (L - 2 * s - folga) / 2;
      const desce = limitar((U - 76 - topo - 2 * (s + 38) - vao) / 2, 0, 64); // o que sobra de altura se divide em cima e embaixo
      m.fila = FILA.map((n, i) => ({ esquerda: sobra + (i % 2) * (s + folga), topo: topo + desce + (i > 1) * (s + 38 + vao / 2), s }));
      m.folga = folga;
      const ini = 92 + 238, alt = Math.max(360, Math.min(U - ini - 84, 620));
      m.fone = { x: 0, y: y(ini + alt / 2), a: alt, l: alt * 0.462 };
      const note = Math.min(L * 0.78, (U - 92 - 170 - 80) * 1.1, 620), acima = 92 + 132, aberta = Math.min(L - 2 * margem, U - acima - 84, 560);
      m.note = { x: 0, y: y(92 + 186 + (U - 92 - 186 - 76) / 2), l: note };
      m.grande = { esquerda: (L - aberta) / 2, topo: acima + (U - acima - 84 - aberta) * 0.35, s: aberta };
    }
    m.fila.forEach((f, i) => {
      legendas[i].style.cssText = `left:${f.esquerda}px;top:${f.topo + f.s + (largo ? 18 : 8)}px;width:${f.s + (largo ? Math.min(20, m.folga * 0.4) : 0)}px`;
    });
    const g = m.grande; // o que funciona fica exatamente em cima do papel da placa; 356 é a largura do desenho no app
    bancada.style.cssText = `left:${g.esquerda + g.s * 0.06}px;top:${g.topo}px;width:${g.s * 0.88}px;height:${g.s}px;font-size:${g.s * 0.8 / 356 * 16}px`;
    // Acima de uns 4 milhões de pontos o olho não vê diferença, e a placa de vídeo sente cada um.
    const nitidez = Math.min(devicePixelRatio || 1, largo ? 2 : 1.75), cabem = Math.sqrt(4e6 / (L * A));
    cena.tamanho(L, A, Math.min(nitidez, Math.max(1, cabem)));
    topoDoPalco = palco.offsetTop;
  }

  // ---- As posições de cada parada ----
  const estado = { volta: 0, tomba: 0, mx: 0, my: 0, ergue: [0, 0, 0, 0], inclina: [0, 0, 0, 0].map(() => [0, 0]), vira: [1, 1, 1, 1], chegada: 0 };
  const eixo = (ax, ay, az, g) => giro(ax, ay, az, g);
  function deitada({ x, y, lado, passo }, i, livre) {
    const { mx, my, volta, tomba, ergue } = estado;
    const q = compor(eixo(1, 0, 0, -60 * GRAU + (livre ? tomba : 0) + my * 0.06), eixo(0, 0, 1, 45 * GRAU + (livre ? volta : 0) + mx * 0.1));
    const normal = levar(matriz(q), [0, 0, 1]), alto = (andar[i] - 1.5) * passo + ergue[i] * lado;
    return { lugar: [x + normal[0] * alto, y + normal[1] * alto, normal[2] * alto], q, forma: [lado / 2, lado / 2, lado * 0.094, lado * 0.027], lado, fone: 0, papel: 1 };
  }
  function ficha() {
    const { x, y, z, lado } = m.ficha, { mx, my, volta, tomba } = estado;
    const q = compor(eixo(0, 1, 0, (largo ? -16 : -9) * GRAU + volta + mx * 0.13), eixo(1, 0, 0, 5 * GRAU + tomba * 0.7 + my * 0.1));
    return { lugar: [x, y, z], q, forma: [lado / 2, lado / 2, lado * 0.094, lado * 0.027], lado, fone: 0, papel: 1 };
  }
  function naFila(i) {
    const { esquerda, topo, s } = m.fila[FILA.indexOf(CAMADAS[i])], [ix, iy] = estado.inclina[i];
    return { lugar: [m.x(esquerda + s / 2), m.y(topo + s / 2), 0], q: compor(eixo(0, 1, 0, ix), eixo(1, 0, 0, iy)), forma: [s / 2, s / 2, s * 0.094, s * 0.03], lado: s, fone: 0, papel: 1 };
  }
  function noFone(i, volta) {
    const { x, y, a, l } = m.fone, { mx, my, tomba } = estado, espessura = a * 0.0155;
    const q = compor(eixo(0, 1, 0, (largo ? -27 : -20) * GRAU + estado.volta + volta + mx * 0.14), eixo(1, 0, 0, 4 * GRAU + tomba * 0.7 + my * 0.08));
    const [nx, ny, nz] = levar(matriz(q), [0, 0, 1]), fora = (i - 1.5) * espessura * 1.04;
    return { lugar: [x + nx * fora, y + ny * fora, nz * fora], q, forma: [l / 2, a / 2, l * 0.135, espessura / 2], lado: l, fone: 1, papel: i === 3 ? 1 : 0 };
  }

  function aberta(k) {
    const { esquerda, topo, s } = m.grande;
    return { lugar: [m.x(esquerda + s / 2), m.y(topo + s / 2), 0], q: [0, 0, 0, 1], forma: [s / 2, s / 2, s * 0.094, s * 0.027], lado: s, fone: 0, papel: 1 };
  }
  // O notebook são as mesmas quatro placas: o celular deitado de bruços, com duas na tampa e duas na base. A tampa gira
  // na dobradiça, que fica atrás.
  function noNote(k, abertura, giro = 0) {
    const { x, y, l } = m.note, { mx, my, volta, tomba } = estado, a = l / 1.56, e = l * 0.0125;
    const todo = compor(eixo(1, 0, 0, (largo ? 21 : 24) * GRAU + tomba * 0.5 + my * 0.05), eixo(0, 1, 0, (largo ? -19 : -12) * GRAU * (0.4 + 0.6 * abertura) + volta + giro + mx * 0.12));
    const deitado = eixo(1, 0, 0, 90 * GRAU), alto = (1.5 - k) * e * 1.05;
    let lugar = [0, alto, 0], q = deitado;
    if (k < 2) {
      const sobe = eixo(1, 0, 0, -107 * GRAU * abertura), [, ty, tz] = levar(matriz(sobe), [0, alto, a / 2]);
      [lugar, q] = [[0, ty, tz - a / 2], compor(sobe, deitado)];
    }
    const [px, py, pz] = levar(matriz(todo), lugar);
    return { lugar: [x + px, y + py + a * misturar(0.16, -0.3, abertura), pz], q: compor(todo, q), forma: [l / 2, a / 2, l * 0.024, e / 2], lado: l, fone: 1, note: 1, papel: k === 1 ? 1 : 0 };
  }
  /** Do celular em pé ao notebook fechado. As placas giram juntas, e por isso a distância entre elas sai do giro. */
  function deitar(k, u) {
    const [a, b] = [noFone(k, 0), noNote(k, 0)], meio = placas => placas[1].map((v, j) => (v + placas[2][j]) / 2);
    const de = meio([0, 1, 2, 3].map(i => noFone(i, 0).lugar)), para = meio([0, 1, 2, 3].map(i => noNote(i, 0).lugar));
    const q = entre(a.q, b.q, u), n = levar(matriz(q), [0, 0, 1]), forma = a.forma.map((v, j) => misturar(v, b.forma[j], u)), fora = (k - 1.5) * forma[3] * 2.09;
    return { lugar: de.map((v, j) => misturar(v, para[j], u) + n[j] * fora + (j === 2) * Math.sin(u * Math.PI) * 90), q, forma, lado: misturar(a.lado, b.lado, u), fone: 1, note: suave((u - 0.3) / 0.5), papel: k === 3 ? limitar(2.2 - u * 3) : k === 1 ? +(u > 0.6) : 0 };
  }

  /** De uma posição a outra. "desvio" é por onde a peça passa, e "atraso" faz ela sair primeiro e girar depois. */
  function ir(a, b, e, desvio, atraso = 0) {
    const lugar = desvio
      ? a.lugar.map((v, k) => (1 - e) ** 2 * v + 2 * e * (1 - e) * desvio[k] + e * e * b.lugar[k])
      : a.lugar.map((v, k) => misturar(v, b.lugar[k], e));
    const r = atraso > 0 ? suave((e - atraso) / (1 - atraso)) : atraso < 0 ? suave(e / (1 + atraso)) : e;
    return {
      lugar, q: entre(a.q, b.q, r), forma: a.forma.map((v, k) => misturar(v, b.forma[k], e)),
      lado: misturar(a.lado, b.lado, e), fone: misturar(a.fone, b.fone, e), papel: misturar(a.papel, b.papel, limitar(e * 1.6)),
    };
  }
  /** A gaveta: a placa escorrega para fora da pilha no próprio plano, e só então se levanta. "u" vai de guardada a fora. */
  function gaveta(i, u) {
    const dentro = deitada(m.monte, i), sai = m.monte.lado * 1.25;
    const desvio = largo ? [dentro.lugar[0] - sai, dentro.lugar[1], dentro.lugar[2]] : [dentro.lugar[0], dentro.lugar[1] - sai * 0.5, dentro.lugar[2] + sai * 0.87];
    return ir(dentro, ficha(), u, desvio, 0.3);
  }
  const janela = (t, de, ate) => suave((t - de) / (ate - de));

  /** Onde está tudo no ponto p da história. */
  function montar(p) {
    let i = 0;
    while (i < 10 && p >= paradas[i + 1]) i++;
    const t = limitar((p - paradas[i]) / (paradas[i + 1] - paradas[i]));
    const casa = raiz.dataset.tema, placas = [];
    let temas = [casa, casa], frente = 0, foco;
    if (i === 0) {
      const saida = janela(t, 0.16, 0.8);
      CAMADAS.forEach((n, k) => {
        const aberta = deitada(m.pilha, k, true), guardada = deitada(m.monte, k);
        placas[k] = n === 'base' ? ir(aberta, gaveta(k, janela(t, 0.42, 0.9)), saida) : ir(aberta, guardada, saida);
      });
      foco = [misturar(m.pilha.x, m.ficha.x, saida), m.pilha.y];
    } else if (i < 4) {
      const [vai, vem] = [camada[FILA[i - 1]], camada[FILA[i]]];
      CAMADAS.forEach((n, k) => { placas[k] = k === vai ? gaveta(k, 1 - janela(t, 0.12, 0.62)) : k === vem ? gaveta(k, janela(t, 0.29, 0.84)) : deitada(m.monte, k); });
      foco = [m.ficha.x, m.ficha.y];
    } else if (i === 4) {
      CAMADAS.forEach((n, k) => {
        const de = n === 'biblioteca' ? ficha() : deitada(m.monte, k), alto = levar(matriz(de.q), [0, 0, 1]);
        const inicio = 0.12 + { biblioteca: 0, base: 0.05, estilizado: 0.1, custom: 0.15 }[n];
        // A que já estava na frente passa na frente, e as outras por trás dela: sem isso, uma atravessaria a outra.
        const para = naFila(k), desvio = n === 'biblioteca'
          ? [(de.lugar[0] + para.lugar[0]) / 2, (de.lugar[1] + para.lugar[1]) / 2, 420]
          : de.lugar.map((v, j) => j < 2 ? v + alto[j] * de.lado * (0.4 + andar[k] * 0.14) : -260 - (3 - andar[k]) * 90);
        placas[k] = ir(de, para, janela(t, inicio, inicio + 0.62), desvio, 0.12);
      });
      foco = [misturar(m.ficha.x, 0, t), m.ficha.y];
    } else if (i === 8) {
      const u = janela(t, 0.08, 0.54), tampa = janela(t, 0.5, 0.92);
      CAMADAS.forEach((n, k) => { placas[k] = tampa > 0 ? noNote(k, tampa) : deitar(k, u); });
      // O tema vira enquanto a tampa se abre, com a tela do celular já virada para baixo.
      temas = [casa, ordem[0]];
      frente = janela(t, 0.36, 0.9);
      placas[1].app = mesas[ordem[0]]; if (teclado) placas[2].verso = teclado;
      foco = [misturar(m.fone.x, m.note.x, t), misturar(m.fone.y, m.note.y, t)];
    } else if (i > 8) {
      temas = [ordem[i - 9], ordem[i - 8]];
      frente = janela(t, 0.2, 0.84);
      const giro = janela(t, 0.12, 0.88) * Math.PI * 2;
      CAMADAS.forEach((n, k) => { placas[k] = noNote(k, 1, giro); });
      placas[1].app = mesas[temas[frente > 0.5 ? 1 : 0]]; if (teclado) placas[2].verso = teclado; // troca com a tela de costas
      foco = [m.note.x, m.note.y];
    } else {
      const j = i - 5; // 0, 1 e 2: as três viradas de tema
      const [de, para] = [j ? ordem[j - 1] : casa, ordem[j]];
      frente = janela(t, 0.2, 0.84);
      temas = [de, para];
      if (!j) {
        CAMADAS.forEach((n, k) => { const s = 0.12 + k * 0.045, e = janela(t, s, s + 0.64); placas[k] = ir(naFila(k), noFone(k, 0), e, null, 0.1); });
      } else {
        const volta = janela(t, 0.12, 0.88) * Math.PI * 2;
        CAMADAS.forEach((n, k) => { placas[k] = noFone(k, volta); });
      }
      foco = [misturar(j ? m.fone.x : 0, m.fone.x, t), m.fone.y];
    }
    return { i, t, placas, temas, frente, foco };
  }

  // ---- Trocar o componente: cada placa vira e volta com o outro ----
  const niveis = {};
  async function buscar(nome) {
    niveis[nome] ??= Promise.all(CAMADAS.map(n => cena.carregar(`img/niveis/${nome}-${n}.jpg`)));
    return niveis[nome];
  }
  let postas = [];
  aoTrocar = async () => {
    const nome = qual, novas = await buscar(nome).catch(() => null);
    if (!novas || nome !== qual) return;
    novas.forEach((n, k) => { estado.vira[k] = -FILA.indexOf(CAMADAS[k]) * 0.12; proximas[k] = n; });
  };
  const proximas = [];
  opcoes.forEach(o => o.addEventListener('pointerenter', () => buscar(o.dataset.troca).catch(() => { }), { once: true }));
  // Meia-volta mostrando a de antes, e outra meia já com a nova: a troca acontece quando a placa está de perfil.
  function virar(placa, k, dt) {
    if (estado.vira[k] >= 1) return;
    estado.vira[k] = Math.min(1, estado.vira[k] + dt / 0.52);
    const v = limitar(estado.vira[k]);
    if (v >= 0.5 && proximas[k]) { postas[k] = proximas[k]; proximas[k] = null; }
    const angulo = v < 0.5 ? 90 * (2 * v) ** 2 : -90 * (2 - 2 * v) ** 3;
    placa.q = compor(placa.q, eixo(0, 1, 0, angulo * GRAU));
  }

  // ---- O que fica em HTML por cima ----
  const passos = [$('.fala'), ...FILA.map(n => $(`.niveis .${n}`)), $('.lado')];
  const passo = j => j < 6 ? passos[j] : j < 9 ? materiais[ordem[j - 6]] : janelas[j - 9];
  const janelas = $$('.computadores li');
  const botoes = $$('.trilha [data-ir]'), visto = new Map();
  const mostrarEm = (el, v, de) => {
    v = Math.round(v * 200) / 200;
    if (visto.get(el) === v) return;
    visto.set(el, v);
    el.style.opacity = v;
    el.style.transform = v === 1 ? '' : `translateY(${(1 - v) * de}px)`;
    el.classList.toggle('longe', v < 0.5);
  };
  let aqui = -1, temaPalco = '';
  function narrar({ i, t, temas, frente }, destaque) {
    for (let j = 0; j < 12; j++) {
      const v = j === i ? 1 - suave((t - 0.08) / 0.2) : j === i + 1 ? suave((t - 0.76) / 0.2) : 0;
      mostrarEm(passo(j), j === 5 ? v * (1 - limitar(destaque * 2)) : v, j === i ? -34 : 34);
    }
    mostrarEm(painel, suave((destaque - 0.45) / 0.5), 0);
    mostrarEm(trilha, 1 - limitar(destaque * 2), 0);
    mostrarEm(dica, i ? 0 : 1 - limitar(t * 8), 0);
    const agora = t > 0.5 ? i + 1 : i;
    if (agora !== aqui) {
      aqui = agora;
      botoes.forEach(b => b.dataset.ir === String(aqui) ? b.setAttribute('aria-current', 'step') : b.removeAttribute('aria-current'));
      trilha.dataset.agora = aqui > 5 ? ordem[(aqui - 6) % 3] : ''; // no celular, um ponto só vale pelos três temas
      botoes.forEach(b => b.classList.toggle('no-grupo', (b.dataset.ir === '6' && aqui > 5 && aqui < 9) || (b.dataset.ir === '9' && aqui > 8)));
      trilha.querySelector('[data-passo="-1"]').disabled = aqui === 0;
    }
    const tema = temas[frente > 0.5 ? 1 : 0];
    if (tema !== temaPalco) { temaPalco = palco.dataset.tema = tema; pintarBarra(); }
  }
  let noPalco = true;
  const porCima = [barra, $('.ao-topo')]; // ficam por cima do palco, e por isso seguem o tema dele
  const pintarBarra = () => porCima.forEach(e => { if (noPalco) e.dataset.tema = temaPalco; else delete e.dataset.tema; });

  // ---- Quando não dá: a placa de vídeo falhou, ou a cena demorou demais ----
  // Volta tudo ao estado da página parada. Sem isto, os textos que a história tinha escondido ficariam invisíveis.
  function desistir(motivo) {
    if (desistiu) return;
    desistiu = true;
    console.warn('A página segue sem a cena:', motivo);
    clearTimeout(prazo);
    if (emDestaque !== null) fechar();
    [rodando, postas] = [false, []];
    for (const el of visto.keys()) { el.style.opacity = el.style.transform = ''; el.classList.remove('longe'); }
    raiz.classList.remove('vivo', 'armando', 'pronto', 'no-palco', 'cena-cheia');
    palco.style.removeProperty('--telas');
    delete palco.dataset.tema; porCima.forEach(e => { delete e.dataset.tema; });
  }
  const prazo = setTimeout(() => desistir('demorou demais para começar'), 9000);

  // ---- Quadro a quadro ----
  let p = 0, alvo = 0, rodando = false, visivel = true, antes = 0, tempo = 0, lento = 0, quadros = 0, parado = 0, ultima = null, tapada = null, acordada = 0, boa = 0, teto = 1;
  const chegar = (a, b, dt, pressa) => a + (b - a) * (1 - Math.exp(-dt * pressa));
  const lerRolagem = () => limitar((scrollY - topoDoPalco) / U, 0, fim);
  let ponteiro = null, apontada = null;

  function desenhar(dt = 0) {
    if (desistiu) return;
    alvo = lerRolagem();
    p = dt ? chegar(p, alvo, dt, 11) : alvo;
    if (Math.abs(p - alvo) < 2e-4) p = alvo;
    estado.mx = chegar(estado.mx, ponteiro?.mx ?? 0, dt, 5);
    estado.my = chegar(estado.my, ponteiro?.my ?? 0, dt, 5);
    estado.tomba = arrasto ? estado.tomba : chegar(estado.tomba, 0, dt, 7);
    const f = montar(p), pilhaAVista = f.i < 1 && f.t < 0.2, fila = (f.i === 5 && f.t < 0.12) || (f.i === 4 && f.t > 0.9);
    CAMADAS.forEach((n, k) => {
      estado.ergue[k] = chegar(estado.ergue[k], pilhaAVista && apontada && andar[k] > andar[apontada.i] ? 0.17 : 0, dt, 9);
      const inclinar = fila && emDestaque === null && apontada?.i === k;
      estado.inclina[k][0] = chegar(estado.inclina[k][0], inclinar ? apontada.u * 0.2 : 0, dt, 9);
      estado.inclina[k][1] = chegar(estado.inclina[k][1], inclinar ? -apontada.v * 0.2 : 0, dt, 9);
    });
    // Ao abrir a página, as camadas caem uma sobre a outra. No celular elas sobem de baixo, para não passar pelo título.
    if (estado.chegada < 1) estado.chegada = Math.min(1, estado.chegada + dt / 1.5);
    f.placas.forEach((placa, k) => {
      const vez = largo ? andar[k] : 3 - andar[k], c = limitar((estado.chegada * 1.5 - 0.1 - vez * 0.12) / 1);
      const falta = f.i ? 0 : (1 - (1 - (1 - c) ** 4)) * (1 - f.t);
      const flutua = Math.sin(tempo * 0.85 + k * 0.35) * (fila ? 0 : 5) * (f.i === 5 ? f.t : f.i === 4 ? 1 - f.t : 1);
      placa.lugar[1] += falta * (U * 0.75 + vez * 90) * (largo ? 1 : -1) + flutua;
      placa.nivel = postas[k];
      virar(placa, k, dt);
    });
    const destaque = destacar(f, dt);
    narrar(f, destaque);
    const luz = [f.foco[0] - L * 0.2 + estado.mx * L * 0.24, f.foco[1] + U * 0.62 - estado.my * U * 0.16, 760];
    cena.desenhar({
      placas: f.placas, temas: f.temas.map(t => TEMAS.indexOf(t)), frente: f.frente, tempo, luz, foco: f.foco, distancia: D,
      app: f.temas[f.i !== 8 && (f.frente > 0.5 || f.i === 5) ? 1 : 0], rodape: suave((p - paradas[11]) / 0.2), veu: destaque * 0.82,
    });
    ultima = f;
    // Enquanto a cena tapa a tela inteira, a luz da página nem precisa existir atrás dela.
    const cheia = p < paradas[11];
    if (cheia !== tapada) { tapada = cheia; raiz.classList.toggle('cena-cheia', cheia); }
    // Só baixa as telas do celular e do notebook quem começou a rolar, e com folga para elas chegarem antes da vez.
    if (p > 0.15 || alvo > 0.15) buscarApps();
    if (p > paradas[2] || alvo > paradas[2]) ordem.forEach(buscarMesa);
  }

  // ---- Abrir uma placa: ela vem para a frente, e o componente funciona em cima dela ----
  const abre = [0, 0, 0, 0], fora = $$('.barra, main > section:not(.palco), footer, .lado, .trilha, .ao-topo');
  let emDestaque = null, veioDe = null;
  function destacar(f, dt) {
    abre.forEach((a, k) => { abre[k] = k === emDestaque ? Math.min(1, a + dt / 0.58) : Math.max(0, a - dt / 0.44); });
    const e = abre.map(suave), maior = Math.max(...e);
    if (!maior) return 0;
    f.placas.forEach((placa, k) => {
      if (e[k]) {
        const para = aberta(k), indo = ir(placa, para, e[k], [(placa.lugar[0] + para.lugar[0]) / 2, (placa.lugar[1] + para.lugar[1]) / 2, 300]);
        Object.assign(placa, indo);
      } else placa.lugar[2] -= 260 * maior;
      placa.veu = maior * (1 - e[k]);
      placa.fora = placa.veu === 1; // sumiu por completo: nem desenha
    });
    // Assentada, o papel dá lugar ao componente de verdade.
    const pronta = emDestaque !== null && abre[emDestaque] === 1 && estado.vira[emDestaque] >= 1;
    if (pronta) f.placas[emDestaque].papel = 0;
    bancada.classList.toggle('posta', pronta);
    return maior;
  }
  function destaqueEm(k) {
    const nivel = CAMADAS[k], amostra = amostras(qual, nivel);
    if (emDestaque === null) {
      veioDe = document.activeElement?.closest?.('.legendas') ? document.activeElement : null;
      if (Math.abs(lerRolagem() - paradas[5]) > 0.01) irPara(5, true);
      raiz.classList.add('ampliando');
      fora.forEach(o => { o.inert = true; });
    }
    emDestaque = k;
    painel.inert = false;
    apontada = null;
    painel.querySelector('h2').textContent = legendas[FILA.indexOf(nivel)].querySelector('button').textContent;
    painel.querySelector('p').textContent = frases[qual][FILA.indexOf(nivel)];
    bancada.classList.remove('posta');
    bancada.replaceChildren(amostra);
    bancada.setAttribute('aria-label', `${painel.querySelector('h2').textContent}, funcionando`);
    painel.focus({ preventScroll: true });
  }
  function fechar() {
    if (emDestaque === null) return;
    emDestaque = null;
    bancada.classList.remove('posta');
    raiz.classList.remove('ampliando');
    fora.forEach(o => { o.inert = false; });
    painel.inert = true;
    veioDe?.focus({ preventScroll: true }); // quem abriu com o mouse não precisa do anel de foco
  }
  const outra = d => destaqueEm(camada[FILA[(FILA.indexOf(CAMADAS[emDestaque]) + d + 4) % 4]]);
  painel.querySelector('[data-fechar]').addEventListener('click', fechar);
  painel.querySelectorAll('[data-outra]').forEach(b => b.addEventListener('click', () => outra(+b.dataset.outra)));
  legendas.forEach((l, i) => l.querySelector('button').addEventListener('click', () => destaqueEm(camada[FILA[i]])));
  addEventListener('keydown', e => {
    if (emDestaque === null) return;
    if (e.key === 'Escape') { e.preventDefault(); fechar(); }
    if (/^Arrow(Left|Right)$/.test(e.key) && !e.target.closest('.bancada')) outra(e.key === 'ArrowLeft' ? -1 : 1);
  });

  function quadro(agora) {
    if (!rodando) return;
    requestAnimationFrame(quadro);
    const passou = (agora - antes) / 1000;
    // Parada, a cena só respira: 30 quadros por segundo bastam, e depois de um tempo, 20.
    const quieta = p === alvo && lerRolagem() === p && !arrasto && abre.every((a, k) => a === +(k === emDestaque)) && !molaGiro.andando && estado.chegada >= 1 && agora - parado > 1500;
    if (!quieta) acordada = agora;
    if (quieta && passou < (agora - acordada > 8000 ? 0.047 : 0.03)) return;
    antes = agora;
    const dt = Math.min(0.05, passou);
    tempo += dt;
    // Quem não acompanha ganha um desenho menor, e não menos quadros.
    if (!cena.fixa && !quieta && ++quadros > 40 && passou < 0.2) {
      lento = misturar(lento, passou, 0.05);
      if (lento > 0.027 && cena.escala > 0.45) {
        if (boa < 0) teto = cena.escala * 0.8; // já tinha tentado voltar a este tamanho: não insiste
        cena.escala *= 0.8; [lento, quadros, boa] = [0.016, 0, 0]; medir();
      } else if (cena.escala < teto && lento < 0.019 && ++boa > 500) {
        // Foi um aperto passageiro: a nitidez volta.
        cena.escala = Math.min(teto, cena.escala / 0.8); [lento, quadros, boa] = [0.016, 0, -1]; medir();
      }
    }
    desenhar(dt);
  }
  function acordar() {
    const anda = visivel && !document.hidden && postas.length > 0;
    if (anda && !rodando) { rodando = true; antes = performance.now(); quadros = 0; requestAnimationFrame(quadro); }
    if (!anda) rodando = false;
  }

  // ---- Girar com a mão: 200 px arrastados são um radiano, e a peça continua com a velocidade que tinha ----
  const molaGiro = criarMola(x => { estado.volta = x / 200; });
  const VOLTA = Math.PI * 2 * 200;
  let arrasto = null;
  const ponto = e => { const r = tela.getBoundingClientRect(); return [e.clientX - r.x - L / 2, A / 2 - (e.clientY - r.y)]; };
  const apontar = e => { apontada = ultima && cena.acertar(...ponto(e), ultima.placas, D); return apontada; };
  const paraGirar = i => i < 5 || i > 5 || (ultima.t > 0.85); // lado a lado, elas ficam quietas para comparar
  tela.addEventListener('pointerdown', e => {
    if (e.button) return;
    if (emDestaque !== null) { if (apontar(e)?.i !== emDestaque) fechar(); apontada = null; return; } // tocar fora fecha
    if (!apontar(e)) return;
    arrasto = { id: e.pointerId, x: e.clientX, y: e.clientY, desde: molaGiro.x, ultimo: e.clientX, t: e.timeStamp, v: 0, andou: false, camada: apontada.i };
  });
  tela.addEventListener('pointermove', e => {
    parado = performance.now();
    if (arrasto?.id !== e.pointerId) {
      if (e.pointerType === 'mouse') { apontar(e); tela.style.cursor = emDestaque !== null ? (apontada?.i === emDestaque ? '' : 'zoom-out') : !apontada ? '' : paraGirar(ultima.i) ? 'grab' : 'zoom-in'; }
      return;
    }
    const dx = e.clientX - arrasto.x, dy = e.clientY - arrasto.y;
    if (!arrasto.andou) {
      if (Math.hypot(dx, dy) < 6 || !paraGirar(ultima.i)) return;
      if (e.pointerType !== 'mouse' && Math.abs(dy) > Math.abs(dx)) { arrasto = null; return; }
      Object.assign(arrasto, { andou: true, x: e.clientX, y: e.clientY, desde: molaGiro.x });
      tela.setPointerCapture(e.pointerId);
      tela.style.cursor = 'grabbing';
      dica.classList.add('usada');
      return;
    }
    arrasto.v = (e.clientX - arrasto.ultimo) / Math.max(8, e.timeStamp - arrasto.t) * 1000;
    [arrasto.ultimo, arrasto.t] = [e.clientX, e.timeStamp];
    molaGiro.por(arrasto.desde + dx);
    if (e.pointerType === 'mouse') estado.tomba = Math.atan(dy / 260) * 0.45; // resiste cada vez mais
  });
  const soltar = e => {
    if (arrasto?.id !== e.pointerId) return;
    const { andou, v, t, camada: qualCamada } = arrasto;
    arrasto = null;
    tela.style.cursor = '';
    if (!andou) { if (e.type !== 'pointerup') return; if (ultima.i < 4 || (ultima.i === 4 && ultima.t < 0.5)) irPara(1 + FILA.indexOf(CAMADAS[qualCamada])); else if (ultima.i === 4 || (ultima.i === 5 && ultima.t < 0.4)) destaqueEm(qualCamada); return; }
    const velocidade = e.type === 'pointercancel' || e.timeStamp - t > 50 ? 0 : v;
    // Lançada com força, ela completa a volta. Sem força, volta para onde estava.
    const destino = Math.round((molaGiro.x + embalo(velocidade) * 3.4) / VOLTA) * VOLTA;
    molaGiro.ir(destino, { velocidade, resposta: 0.85, amortecimento: 0.78, aoFim: () => molaGiro.por(0) });
  };
  ['pointerup', 'pointercancel'].forEach(n => tela.addEventListener(n, soltar));
  tela.addEventListener('pointerleave', () => { apontada = null; });
  addEventListener('pointermove', e => {
    if (e.pointerType !== 'mouse') return;
    parado = performance.now();
    ponteiro = { mx: e.clientX / innerWidth * 2 - 1, my: e.clientY / innerHeight * 2 - 1 };
    if (!textos.contains(e.target) && e.target !== tela) apontada = null;
  }, { passive: true });
  document.addEventListener('mouseleave', () => { ponteiro = apontada = null; });

  // ---- Ir até uma parada. A rolagem tem o tempo da cena, e larga na hora se a pessoa mexer ----
  let rolando = 0;
  const largar = () => { cancelAnimationFrame(rolando); rolando = 0; };
  ['wheel', 'touchstart', 'keydown'].forEach(n => addEventListener(n, largar, { passive: true }));
  function irPara(j, jaAgora) {
    largar();
    if (j > 5) buscarApps();
    if (j > 7) ordem.forEach(buscarMesa);
    const destino = topoDoPalco + paradas[limitar(j, 0, 11)] * U, inicio = scrollY, falta = destino - inicio;
    if (jaAgora) { scrollTo({ top: destino, behavior: 'instant' }); desenhar(); return; }
    const dura = limitar(700 + Math.abs(falta) * 0.42, 800, 2400), comeco = performance.now();
    const andar = agora => {
      const t = limitar((agora - comeco) / dura), e = t < 0.5 ? 4 * t ** 3 : 1 - (2 - 2 * t) ** 3 / 2;
      scrollTo({ top: inicio + falta * e, behavior: 'instant' });
      rolando = t < 1 ? requestAnimationFrame(andar) : 0;
    };
    rolando = requestAnimationFrame(andar);
  }
  botoes.forEach(b => b.addEventListener('click', () => irPara(+b.dataset.ir)));
  trilha.querySelectorAll('[data-passo]').forEach(b => b.addEventListener('click', () => {
    const j = aqui + +b.dataset.passo;
    if (j > 11) { largar(); $('#codigo').scrollIntoView(); } else irPara(j);
  }));
  // Quem chega pelo Tab a algo que ainda não apareceu é levado até lá.
  textos.addEventListener('focusin', e => {
    for (let j = 0; j < 12; j++) if (passo(j).contains(e.target)) { if (passo(j).classList.contains('longe')) irPara(j, true); return; }
  });

  // ---- Temas: a ordem muda para terminar no da página ----
  const nomes = { claro: 'Pérola', escuro: 'Titânio', vidro: 'Vidro' };
  function ordenar() {
    ordem = ROTEIRO[raiz.dataset.tema];
    ordem.forEach((t, j) => {
      $('.materiais').append(materiais[t]); // na ordem em que aparecem, também para o leitor de tela
      materiais[t].toggleAttribute('data-em-uso', t === raiz.dataset.tema);
      const b = botoes.find(o => o.dataset.ir === String(6 + j));
      b.dataset.cor = t;
      b.setAttribute('aria-label', `O app em ${nomes[t].toLowerCase()}`);
      b.title = nomes[t];
      // O notebook passa pelos mesmos temas, na mesma ordem.
      const li = janelas[j], usar = li.querySelector('[data-usar]'), bn = botoes.find(o => o.dataset.ir === String(9 + j));
      li.querySelector('h2').textContent = `No\u00a0Windows, em ${nomes[t].toLowerCase()}`;
      li.toggleAttribute('data-em-uso', t === raiz.dataset.tema);
      usar.dataset.usar = t;
      usar.setAttribute('aria-pressed', t === raiz.dataset.tema);
      bn.dataset.cor = t;
      bn.setAttribute('aria-label', `No Windows, em ${nomes[t].toLowerCase()}`);
      bn.title = `${nomes[t]}, no Windows`;
    });
  }
  function refazer() {
    if (desistiu) return;
    const noFim = p > paradas[5] + 0.3;
    ordenar();
    // O tema escolhido passou a ser o último da história. A cena é a mesma lá: a troca de lugar não se vê.
    const noNotebook = p > (paradas[8] + paradas[9]) / 2;
    if (noFim && visivel) irPara(noNotebook ? 11 : 8, true); else if (postas.length) desenhar();
  }

  // ---- Começar ----
  let pedidos = false;
  function buscarApps() {
    if (pedidos) return;
    pedidos = true;
    TEMAS.forEach(t => cena.carregar(`img/celular-${t}.jpg`).then(i => { cena.apps[t] = i; if (!rodando) desenhar(); }, () => { }));
  }
  // A tela do notebook: a área de trabalho, com a captura do app numa janela. É desenhada uma vez por tema.
  const mesas = {}, pedidas = {}, folga = f => window.requestIdleCallback ? requestIdleCallback(f, { timeout: 1500 }) : setTimeout(f, 60);
  let teclado = null;
  function buscarMesa(tema) {
    if (pedidas[tema]) return;
    pedidas[tema] = true;
    // Uma de cada vez, nas folgas do navegador: feitas juntas no meio da rolagem, elas travavam a cena por 0,3 s.
    folga(() => { teclado ??= cena.pintar(notebook.teclado(largo ? 1 : 0.625)); });
    notebook.areaDeTrabalho(tema, largo ? 1 : 0.6).then(d => folga(() => { mesas[tema] = cena.pintar(d); if (!rodando) desenhar(); }), () => { });
  }
  ordenar();
  escrever();
  medir();
  p = lerRolagem();
  if (p > 0.2) estado.chegada = 1;
  let largura = innerWidth;
  addEventListener('resize', () => {
    // No celular, a barra do navegador que some também avisa: nada mudou de lugar, e refazer a cena só travaria a rolagem.
    if (desistiu || (innerWidth === largura && !largo && palcoFixo.clientHeight === A)) return;
    largura = innerWidth;
    medir();
    if (postas.length) desenhar();
  });
  document.fonts?.ready.then(() => { if (desistiu) return; medir(); if (postas.length) desenhar(); });
  document.addEventListener('visibilitychange', acordar);
  new IntersectionObserver(([v]) => { visivel = v.isIntersecting; acordar(); }).observe(palco);
  new IntersectionObserver(([v]) => {
    if (desistiu) return;
    noPalco = v.isIntersecting;
    raiz.classList.toggle('no-palco', noPalco);
    pintarBarra();
  }, { rootMargin: '-46px 0px -100% 0px' }).observe(palco);
  tela.addEventListener('webglcontextlost', () => desistir('a placa de vídeo parou de responder'));
  cena.carregar('img/icone.svg', 256).then(i => { cena.icone = i.t; }, () => { });
  Promise.all([buscar(qual), cena.preparar()]).then(([novas]) => {
    if (desistiu) return;
    clearTimeout(prazo);
    postas = [...novas];
    desenhar();
    raiz.classList.add('pronto');
    raiz.classList.remove('armando');
    if (location.hash === '#temas') irPara(6, true); // o link direto cai na parte certa da história
    acordar();
  }).catch(erro => desistir(erro.message));

  return { ir: (j, jaAgora) => !desistiu && (irPara(j, jaAgora), true),
    /** De volta ao começo, com as placas caindo de novo. */
    recomecar() { if (desistiu) return false; estado.chegada = 0; irPara(0, true); return true; }, refazer, get cena() { return cena; }, get p() { return p; }, get paradas() { return paradas; }, desenhar };
})();

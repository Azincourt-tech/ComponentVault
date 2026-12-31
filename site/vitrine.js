'use strict';
// O aparelho do catálogo: mostra o componente escolhido num celular, em captura ou funcionando, e passa de um para outro
// com o dedo. No Windows, quem mostra é o notebook.js.

const calmo = matchMedia('(prefers-reduced-motion: reduce)');

/**
 * Mola que se pode pegar no meio do caminho: parte de onde está, com a velocidade que tem. "resposta" é a pressa, em
 * segundos. Com amortecimento 1 ela não passa do ponto; menos que isso, só quando o dedo lançou.
 */
function criarMola(aplicar) {
  let x = 0, v = 0, alvo = 0, pressa = 0, freio = 1, quadro = 0, antes = 0, fim = null;
  const passo = agora => {
    let resta = Math.min(0.064, (agora - antes) / 1000);
    antes = agora;
    for (; resta > 0; resta -= 0.004) {
      const h = Math.min(resta, 0.004);
      v += (-pressa * pressa * (x - alvo) - 2 * freio * pressa * v) * h;
      x += v * h;
    }
    if (Math.abs(x - alvo) < 0.4 && Math.abs(v) < 6) return parar(alvo, true);
    aplicar(x);
    quadro = requestAnimationFrame(passo);
  };
  const parar = (onde, chegou) => {
    cancelAnimationFrame(quadro);
    [x, v, quadro] = [onde, 0, 0];
    aplicar(x);
    const depois = fim;
    fim = null;
    if (chegou) depois?.();
  };
  return {
    get x() { return x; },
    get v() { return v; },
    get andando() { return quadro !== 0; },
    por(onde) { parar(onde, false); },
    ir(onde, { velocidade = v, resposta = 0.34, amortecimento = 1, aoFim } = {}) {
      [alvo, v, pressa, freio, fim] = [onde, velocidade, 2 * Math.PI / resposta, amortecimento, aoFim];
      if (calmo.matches) return parar(onde, true);
      if (!quadro) { antes = performance.now(); quadro = requestAnimationFrame(passo); }
    },
  };
}

/** Onde um lançamento terminaria sozinho: a conta da rolagem da Apple. */
const embalo = velocidade => velocidade / 1000 * 0.99 / 0.01;

const vitrine = (() => {
  const vitrine = document.querySelector('.vitrine');
  const mostra = document.querySelector('.mostra');
  const celular = mostra.querySelector('.celular');
  const nomes = [...document.querySelectorAll('.indice button')];
  let [frente, lado] = celular.querySelectorAll('.tela');
  let atual = nomes.find(b => b.dataset.id === 'signature'), vizinho = null, ligada = false, indo = 0;
  let fixo = null; // o nome clicado: enquanto houver um, passar o mouse nos outros não troca nada
  const prontas = {}; // as que funcionam, guardadas para não perder o que a pessoa fez nelas

  nomes.filter(b => aoVivo[b.dataset.id]).forEach(b => {
    b.dataset.vivo = '';
    b.insertAdjacentHTML('beforeend', '<span class="so-leitor">, funciona aqui</span>');
  });

  const claro = () => document.documentElement.dataset.tema === 'claro';
  const naJanela = () => vitrine.dataset.onde === 'janela';
  const vivo = nome => naJanela() ? notebook.vivo(nome.dataset.id) : aoVivo[nome.dataset.id];
  const imagem = nome => `img/componentes/${claro() ? 'claro' : 'escuro'}/${nome.dataset.id}.jpg`;
  const passados = []; // por onde a pessoa passou, para o voltar da janela
  const rotulo = nome => nome.firstChild.textContent;
  const seguinte = d => nomes[(nomes.indexOf(atual) + d + nomes.length) % nomes.length];

  function encher(tela, nome) {
    const id = nome.dataset.id;
    if (aoVivo[id]) {
      const demo = prontas[id] ??= aoVivo[id]();
      demo.querySelector('.topo b').textContent = `${rotulo(nome)} · Custom`;
      tela.replaceChildren(demo);
      return;
    }
    const figura = tela.firstElementChild?.tagName === 'IMG' ? tela.firstElementChild : Object.assign(new Image(), { draggable: false });
    figura.alt = `${rotulo(nome)} no app, na versão Custom`;
    // Só troca quando a nova chegou: sem isso, a tela ficaria vazia entre uma e outra.
    const nova = new Image(), endereco = imagem(nome);
    figura.dataset.de = endereco;
    nova.onload = () => { if (figura.dataset.de === endereco) figura.src = endereco; };
    nova.src = endereco;
    if (figura.parentNode !== tela) tela.replaceChildren(figura);
  }

  function dizer(nome) {
    // Uma parada só no Tab: a lista se percorre com as setas, e o Tab segue dela para o componente.
    nomes.forEach(b => {
      b.toggleAttribute('data-vista', b === nome);
      b.setAttribute('aria-pressed', b === fixo);
      b.tabIndex = b === nome ? 0 : -1;
    });
    vitrine.toggleAttribute('data-fixo', !!fixo); // com um fixado, o celular fica de frente
    mostra.querySelector('figcaption strong').textContent = rotulo(nome); // só o da legenda: o seletor de cor tem outro
    mostra.querySelector('figcaption span').textContent = nome.dataset.resumo;
    mostra.toggleAttribute('data-vivo', !!vivo(nome));
  }

  // Os componentes que funcionam foram feitos para uma tela de 248 px ou mais. Num celular mais estreito, encolhem com ele.
  new ResizeObserver(() => { if (celular.clientWidth) celular.style.setProperty('--k', Math.min(1, celular.clientWidth / 248)); }).observe(celular);

  const mola = criarMola(x => {
    const largura = celular.clientWidth;
    frente.style.transform = `translate3d(${x}px,0,0)`;
    if (!x) { lado.style.visibility = 'hidden'; return; }
    // Quem entra vem do lado para onde a tela da frente abre espaço.
    const nome = seguinte(x < 0 ? 1 : -1);
    if (vizinho !== nome) { vizinho = nome; encher(lado, nome); }
    lado.style.visibility = 'visible';
    lado.style.transform = `translate3d(${x + (x < 0 ? largura : -largura)}px,0,0)`;
  });

  function assentar(d) {
    if (d) { atual = seguinte(d); [frente, lado] = [lado, frente]; }
    vizinho = null;
    mola.por(0);
    // As duas próximas já ficam a caminho.
    [1, -1].map(seguinte).filter(n => !aoVivo[n.dataset.id]).forEach(n => { new Image().src = imagem(n); });
  }

  /** Pega a tela no meio do caminho: a que já tomou a maior parte vira a atual, e tudo continua no mesmo lugar. */
  function pegar(d = Math.abs(mola.x) > celular.clientWidth / 2 ? -Math.sign(mola.x) : 0) {
    const largura = celular.clientWidth, { x, v } = mola;
    if (d) { atual = seguinte(d); [frente, lado] = [lado, frente]; vizinho = null; }
    mola.por(x + d * largura);
    return v;
  }

  /** Escolhido na lista: troca na hora. É uma ação repetida muitas vezes, e animação só atrasaria. */
  function mostrar(nome) {
    if (nome === atual && ligada && !mola.x) return;
    if (ligada && nome !== atual && passados.at(-1) !== atual) passados.push(atual);
    [atual, vizinho] = [nome, null];
    mola.por(0);
    encher(frente, nome);
    if (naJanela()) notebook.mostrar(nome);
    dizer(nome);
    ligada = true;
  }

  function passar(d, { velocidade = 0, amortecimento = 1 } = {}) {
    if (naJanela()) { // na janela, o conteúdo troca no lugar, como no app
      const nome = seguinte(d);
      if (fixo) fixo = nome;
      return mostrar(nome);
    }
    if (mola.andando) velocidade ||= pegar(indo); // tocar de novo antes de assentar conta: segue dali para a próxima
    indo = d;
    if (fixo) fixo = seguinte(d); // avançar é escolher: quem estava com um fixado segue com o novo
    dizer(seguinte(d));
    mola.ir(-d * celular.clientWidth, { velocidade, amortecimento, resposta: 0.36, aoFim: () => assentar(d) });
  }

  // ---- A lista ----
  const voltar = mostra.querySelector('.voltar'), jeito = () => calmo.matches ? 'auto' : 'smooth';
  let lugar = 0;
  voltar.addEventListener('click', () => {
    voltar.hidden = true;
    scrollTo({ top: lugar, behavior: jeito() });
    atual.focus({ preventScroll: true });
  });
  nomes.forEach(b => { b.tabIndex = b === atual ? 0 : -1; });
  document.querySelector('.indice').addEventListener('keydown', e => {
    const i = nomes.indexOf(document.activeElement);
    const para = { ArrowDown: i + 1, ArrowRight: i + 1, ArrowUp: i - 1, ArrowLeft: i - 1, Home: 0, End: nomes.length - 1 }[e.key];
    if (i < 0 || para === undefined) return;
    e.preventDefault();
    nomes[(para + nomes.length) % nomes.length].focus();
  });
  let espera = 0, andouX = 0, andouY = 0;
  addEventListener('pointermove', e => { andouX = andouX * 0.7 + e.movementX; andouY = andouY * 0.7 + e.movementY; }, { passive: true });
  nomes.forEach(b => {
    b.addEventListener('click', () => {
      fixo = fixo === b ? null : b; // o clique fixa, e outro no mesmo nome solta
      mostrar(b);
      dizer(b);
      const { top, bottom } = (naJanela() ? mostra.querySelector('.portatil') : celular).getBoundingClientRect();
      if (!matchMedia('(max-width: 860px)').matches || (top >= 0 && bottom <= innerHeight)) return;
      // No celular a lista fica embaixo: a página sobe até o componente e guarda o lugar para a volta.
      [lugar, voltar.hidden] = [scrollY, false];
      mostra.scrollIntoView({ behavior: jeito(), block: 'start' });
    });
    b.addEventListener('focus', () => { if (!fixo && b.matches(':focus-visible')) mostrar(b); });
    b.addEventListener('pointerenter', e => {
      if (e.pointerType !== 'mouse') return;
      clearTimeout(espera);
      if (fixo) return;
      // Quem vai em direção ao celular cruza outros nomes no caminho: esses não contam.
      espera = setTimeout(() => { if (!fixo) mostrar(b); }, andouX > Math.abs(andouY) * 0.8 ? 420 : 80);
    });
    b.addEventListener('pointerleave', () => clearTimeout(espera));
  });
  mostra.querySelectorAll('[data-passo]').forEach(b => b.addEventListener('click', () => passar(+b.dataset.passo)));

  // ---- Celular ou janela ----
  const onde = [...mostra.querySelectorAll('[data-onde]')];
  const raizPagina = document.documentElement;
  let mudando = false, querido = 'celular', emCurso = null;
  function porAparelho(qual) {
    vitrine.dataset.onde = qual;
    onde.forEach(o => o.setAttribute('aria-pressed', o.dataset.onde === qual));
    assentar(0);
    if (naJanela()) notebook.abrir(atual); else encher(frente, atual);
    dizer(atual);
  }
  /**
   * O celular se deita e dá lugar ao notebook, que cresce do mesmo ponto e se abre; na volta, a tampa fecha primeiro. A
   * lista, a chave e a legenda deslizam para o lugar novo. Um clique no meio vale: a troca seguinte começa quando esta acaba.
   */
  async function trocarAparelho(qual) {
    querido = qual;
    if (mudando) return emCurso?.skipTransition(); // mudou de ideia: vai direto ao fim e começa a outra
    if (qual === (vitrine.dataset.onde ?? 'celular')) return;
    if (calmo.matches || !document.startViewTransition || !ligada) return porAparelho(qual);
    mudando = true;
    try {
      if (naJanela()) await notebook.fechar();
      raizPagina.classList.add('trocando-aparelho');
      raizPagina.classList.toggle('para-o-celular', qual === 'celular');
      emCurso = document.startViewTransition(() => porAparelho(qual));
      emCurso.ready.catch(() => { }); // aba escondida: troca sem animação
      await emCurso.finished;
    } finally {
      raizPagina.classList.remove('trocando-aparelho', 'para-o-celular');
      [mudando, emCurso] = [false, null];
    }
    if (querido !== qual) trocarAparelho(querido);
  }
  onde.forEach(b => b.addEventListener('click', () => trocarAparelho(b.dataset.onde)));

  // ---- O dedo ----
  let gesto = null;
  celular.addEventListener('pointerdown', e => {
    // No que funciona, o dedo é do componente só em cima dos controles: o resto da tela arrasta como as outras.
    if (e.button || e.target.closest('.demo :is(canvas, input, button, label, .quadro-cor, .faixa)')) return;
    const preso = mola.andando;
    if (preso) { pegar(); celular.setPointerCapture(e.pointerId); }
    gesto = { id: e.pointerId, x: e.clientX, y: e.clientY, desde: mola.x, preso, t: e.timeStamp, ultimo: e.clientX, v: 0 };
  });
  celular.addEventListener('pointermove', e => {
    if (gesto?.id !== e.pointerId) return;
    const [dx, dy] = [e.clientX - gesto.x, e.clientY - gesto.y];
    if (!gesto.preso) {
      if (Math.hypot(dx, dy) < 8) return;
      if (Math.abs(dy) > Math.abs(dx)) { gesto = null; return; }
      gesto.preso = true;
      gesto.x += Math.sign(dx) * 8; // sem isto, a tela pularia os 8 px da folga
      celular.setPointerCapture(e.pointerId);
    }
    gesto.v = (e.clientX - gesto.ultimo) / Math.max(8, e.timeStamp - gesto.t) * 1000;
    [gesto.ultimo, gesto.t] = [e.clientX, e.timeStamp];
    const largura = celular.clientWidth;
    mola.por(Math.max(-largura, Math.min(largura, gesto.desde + e.clientX - gesto.x)));
  });
  const soltar = e => {
    if (gesto?.id !== e.pointerId) return;
    const { preso, v, t } = gesto;
    gesto = null;
    if (!preso) return;
    // Dedo que parou antes de sair não lança nada, e gesto tomado pela rolagem volta ao lugar.
    const velocidade = e.type === 'pointercancel' || e.timeStamp - t > 50 ? 0 : v;
    const destino = e.type === 'pointercancel' ? 0 : mola.x + embalo(velocidade), meio = celular.clientWidth / 2;
    // Peteleco curto também vale: o que conta é a pressa, desde que para o lado em que a tela já ia.
    const peteleco = Math.abs(velocidade) > 500 && Math.sign(velocidade) === Math.sign(mola.x);
    const d = (peteleco || destino < -meio) && mola.x < 0 ? 1 : (peteleco || destino > meio) && mola.x > 0 ? -1 : 0;
    const amortecimento = Math.abs(velocidade) > 300 ? 0.86 : 1;
    if (d) passar(d, { velocidade: velocidade || -d, amortecimento });
    else mola.ir(0, { velocidade, amortecimento, resposta: 0.3, aoFim: () => assentar(0) });
  };
  ['pointerup', 'pointercancel'].forEach(n => celular.addEventListener(n, soltar));

  notebook.ligar({
    escolher(id) { const nome = nomes.find(b => b.dataset.id === id); fixo = nome; mostrar(nome); dizer(nome); },
    voltar() { const nome = passados.pop(); if (!nome) return; if (fixo) fixo = nome; mostrar(nome); passados.pop(); },
    mudou() { dizer(atual); },
  });

  // As capturas só começam a baixar quando a seção se aproxima.
  new IntersectionObserver((vistas, quem) => {
    if (!vistas.some(v => v.isIntersecting)) return;
    quem.disconnect();
    if (!ligada) mostrar(atual);
  }, { rootMargin: '600px' }).observe(mostra);

  return {
    /** O tema mudou: a captura à vista passa a ser a do outro tema. */
    repintar() {
      if (!ligada) return;
      assentar(0);
      encher(frente, atual);
      if (naJanela()) notebook.pintar();
    },
  };
})();

'use strict';
// O notebook. São dois com a mesma cara: o do fim da cena, desenhado em WebGL com as imagens feitas aqui, e o do catálogo,
// que é HTML e funciona. Nele a janela é a captura do app, e por cima dela ficam as partes que respondem: o painel, a
// busca, os botões da janela e o próprio componente, quando existe a versão para a web.

const notebook = (() => {
  // ---- Imagens para a cena ----
  const redondo = (g, x, y, w, h, r) => { g.beginPath(); g.roundRect(x, y, w, h, r); };
  const foto = async endereco => { const i = new Image(); i.src = endereco; await i.decode(); return i; };

  /** O tampo com o teclado e o trackpad, visto de cima. O que é transparente mostra o metal da placa. */
  function teclado(escala = 1) {
    const c = document.createElement('canvas'), g = c.getContext('2d');
    [c.width, c.height] = [1248 * escala, 800 * escala];
    g.scale(escala, escala);
    const x0 = 118, largura = 1012, vao = 9;
    redondo(g, x0 - 14, 74, largura + 28, 392, 20); g.fillStyle = 'rgba(8, 9, 14, .55)'; g.fill();
    const fileiras = [[14, 40], [14, 62], [13.6, 62], [12.8, 62], [12, 62], [10, 62]];
    let y = 88;
    fileiras.forEach(([quantas, alto], f) => {
      const pesos = Array.from({ length: Math.ceil(quantas) }, () => 1);
      if (f === 1) pesos[13] = 1.6; if (f === 2) pesos[0] = 1.5; if (f === 3) pesos[0] = pesos[12] = 1.8; if (f === 4) pesos[0] = pesos[11] = 2.3;
      if (f === 5) { pesos.length = 9; pesos.fill(1.15); pesos[4] = 5.4; }
      const soma = pesos.reduce((a, b) => a + b), util = largura - vao * (pesos.length - 1);
      let x = x0;
      pesos.forEach(p => {
        const w = util * p / soma;
        redondo(g, x, y, w, alto, 8); g.fillStyle = '#15171f'; g.fill();
        const luz = g.createLinearGradient(0, y, 0, y + alto); luz.addColorStop(0, 'rgba(255,255,255,.2)'); luz.addColorStop(0.25, 'rgba(255,255,255,.03)');
        g.fillStyle = luz; g.fill();
        x += w + vao;
      });
      y += alto + vao;
    });
    redondo(g, 404, 506, 440, 248, 18); g.fillStyle = 'rgba(10, 12, 18, .16)'; g.fill(); g.lineWidth = 3; g.strokeStyle = 'rgba(10, 12, 18, .4)'; g.stroke();
    return c;
  }

  const PAPEIS = {
    claro: ['#E6E9F2', ['#FFFFFF', 0.36, 0.3, 0.5], ['#F48C0640', 0.8, 0.75, 0.55], ['#C9D2E6', 0.1, 0.95, 0.5]],
    escuro: ['#15171C', ['#59606E', 0.4, 0.25, 0.55], ['#E85D0448', 0.82, 0.85, 0.5], ['#2A2E37', 0.08, 0.9, 0.5]],
    vidro: ['#03071E', ['#9D0208', 0.3, 0.2, 0.55], ['#DC2F0299', 0.62, 0.45, 0.42], ['#F48C0655', 0.88, 0.88, 0.4]],
  };
  /** A área de trabalho inteira num canvas, com a captura do app numa janela. */
  async function areaDeTrabalho(tema, escala = 1) {
    const [captura, icone] = await Promise.all([foto(`img/janela-${tema}.jpg`), foto('img/icone.svg')]);
    const c = document.createElement('canvas'), g = c.getContext('2d'), W = 1600, H = 1000, claro = tema === 'claro';
    [c.width, c.height] = [W * escala, H * escala];
    g.scale(escala, escala);
    const [fundo, ...luzes] = PAPEIS[tema];
    g.fillStyle = fundo; g.fillRect(0, 0, W, H);
    for (const [cor, x, y, r] of luzes) {
      const d = g.createRadialGradient(x * W, y * H, 0, x * W, y * H, r * W);
      d.addColorStop(0, cor); d.addColorStop(1, cor.slice(0, 7) + '00');
      g.fillStyle = d; g.fillRect(0, 0, W, H);
    }
    const [x, y, w, h] = [92, 26, 1416, 885];
    g.save(); g.shadowColor = '#0009'; g.shadowBlur = 36 * escala; g.shadowOffsetY = 22 * escala; redondo(g, x, y, w, h, 14); g.fillStyle = fundo; g.fill(); g.restore();
    g.save(); redondo(g, x, y, w, h, 14); g.clip(); g.imageSmoothingQuality = 'high'; g.drawImage(captura, x, y, w, h); g.restore();
    g.fillStyle = claro ? '#F3F5FAF0' : '#14161CF0'; g.fillRect(0, H - 62, W, 62);
    g.drawImage(icone, W / 2 - 25, H - 56, 50, 50);
    g.fillStyle = '#E85D04'; redondo(g, W / 2 - 11, H - 8, 22, 4, 2); g.fill();
    g.fillStyle = claro ? '#03071E' : '#F5F3F1'; g.font = '500 19px Jakarta, sans-serif'; g.textAlign = 'right';
    const agora = new Date();
    g.fillText(agora.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' }), W - 26, H - 36);
    g.fillText(agora.toLocaleDateString('pt-BR'), W - 26, H - 13);
    return c;
  }

  // ---- O notebook do catálogo ----
  const lugar = document.querySelector('.portatil'), calmo = matchMedia('(prefers-reduced-motion: reduce)'), mouse = matchMedia('(hover: hover) and (pointer: fine)');
  // Medidas da captura, que é sempre a mesma janela de 1024 x 706: até onde vai a moldura do exemplo de cada componente.
  const MOLDURA = { signature: 440, rating: 298, slider: 171, switch: 285, stepper: 344, colorpicker: 422, progress: 274, otp: 243 };
  const GRUPOS = { 'Ações': 295, 'Entradas': 335, 'Seleção': 375, 'Feedback': 414, 'Exibição': 454, 'Contêineres': 494, 'Navegação': 534, 'Dados': 574 };
  const NO_APP = {
    'Expandir o menu': [10, 43, 44, 40], 'Início': [10, 138, 44, 38], 'Favoritos': [10, 219, 44, 38], 'Sobre': [10, 658, 44, 40],
    'Favoritar': [797, 54, 40, 40], 'Lado a lado': [186, 152, 100, 38], 'Docs': [298, 152, 56, 38], 'Código': [366, 152, 70, 38],
  };
  const zona = (nome, [x, y, w, h], extra = '') => `<button type="button" class="nb-zona" aria-label="${nome}" title="${nome}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px" ${extra}></button>`;
  lugar.innerHTML = `<div class="nb-tampa"><div class="nb-ecra"><div class="nb-mesa" data-estado="aberta">
      <button type="button" class="nb-atalho"><img src="img/icone.svg" alt="" width="64" height="64"><span>Component Gallery</span></button>
      <div class="nb-janela" tabindex="-1" role="group" aria-label="Component Gallery no Windows">
        <img class="nb-foto" alt="" draggable="false" width="1024" height="706">
        <div class="nb-encaixe" hidden></div>
        <div class="nb-titulo"></div>
        ${zona('Voltar', [74, 6, 30, 30], 'data-voltar')}
        ${zona('Buscar no catálogo', [10, 88, 44, 38], 'data-menu="busca" aria-haspopup="true"')}${zona('Catálogo', [10, 178, 44, 38], 'data-menu="busca" aria-haspopup="true"')}
        ${Object.entries(GRUPOS).map(([n, y]) => zona(n, [10, y - 20, 44, 40], `data-menu="${n}" aria-haspopup="true"`)).join('')}
        ${zona('Trocar o tema', [10, 617, 44, 40], 'data-virar')}
        ${Object.entries(NO_APP).map(([n, r]) => zona(n, r, 'data-no-app')).join('')}
        ${zona('Outros níveis', [104, 209, 0, 48], 'data-no-app="Os outros níveis estão no app."')}
        ${zona('Apresentar em tela cheia', [847, 55, 137, 37], 'data-cheia')}
        ${zona('Minimizar', [886, 0, 46, 32], 'data-minimizar')}${zona('Tela cheia', [932, 0, 46, 32], 'data-cheia')}${zona('Fechar a janela', [978, 0, 46, 32], 'data-fechar-janela')}
      </div>
      <div class="nb-menu" hidden></div>
      <div class="nb-aviso" role="status"></div>
      <div class="nb-tarefas"><button type="button" class="nb-app" aria-label="Component Gallery" title="Component Gallery"><img src="img/icone.svg" alt="" width="34" height="34"></button><span><b></b><b></b></span></div>
    </div><button type="button" class="nb-ampliar" hidden>Abrir em tela cheia</button></div></div><div class="nb-base" aria-hidden="true"><i></i><i></i><i></i><i></i></div>`;
  const $ = s => lugar.querySelector(s);
  const ecra = $('.nb-ecra'), mesa = $('.nb-mesa'), janela = $('.nb-janela'), imagem = $('.nb-foto'), encaixe = $('.nb-encaixe'), menu = $('.nb-menu'), aviso = $('.nb-aviso'), ampliar = $('.nb-ampliar');
  let vitrine = null, atual = null, escala = 0, W = 1200, H = 750, fator = 0.965, x = 0, y = 0;
  const prontas = {};
  let descida = null;

  const claro = () => document.documentElement.dataset.tema === 'claro';
  /** Pequena demais para o dedo, a janela mostra a foto. Com o mouse, dá para usar bem menor. */
  const vivo = id => !!MOLDURA[id] && !!aoVivo[id] && escala >= (mouse.matches ? 0.25 : 0.4);

  function medir() {
    const [w, h] = [ecra.clientWidth, ecra.clientHeight];
    if (!w) return;
    const cheia = document.fullscreenElement === ecra, justa = !cheia && w < 640, antes = atual && vivo(atual.dataset.id);
    // Estreito, a janela ocupa a tela toda, e a barra de tarefas passa por cima do fim dela.
    escala = cheia ? Math.min(w / 1200, h / 750) : w / (justa ? 1024 : 1200);
    [W, H, fator] = [w / escala, h / escala, justa ? 1 : 0.965];
    mesa.classList.toggle('justa', justa);
    ampliar.hidden = cheia || mouse.matches || escala >= 0.4 || !ecra.requestFullscreen;
    mesa.style.cssText = `width:${W}px;height:${H}px;transform:scale(${escala});--e:${escala}`;
    [x, y] = justa ? [0, 0] : [(W - 1024 * fator) / 2, Math.max(8, (H - 46 - 706 * fator) / 2)];
    por();
    if (atual && antes !== vivo(atual.dataset.id)) { mostrar(atual); vitrine.mudou(); }
  }
  const por = () => { janela.style.setProperty('--x', `${x}px`); janela.style.setProperty('--y', `${y}px`); janela.style.setProperty('--f', fator); };

  /** Põe um componente na janela: a captura e, quando existe, o que funciona em cima da moldura do exemplo. */
  function mostrar(nome) {
    atual = nome;
    const { id } = nome.dataset, tema = claro() ? 'claro' : 'escuro', endereco = `img/janelas/${tema}/${id}.jpg`;
    janela.dataset.tema = tema;
    fecharMenu();
    const nova = new Image();
    imagem.dataset.de = endereco;
    // A troca espera a captura chegar. O componente vivo entra junto, para um não aparecer em cima do outro.
    const trocar = () => {
      if (imagem.dataset.de !== endereco) return;
      imagem.src = endereco;
      imagem.alt = `${nome.firstChild.textContent} no app do Windows, na versão Custom`;
      const funciona = vivo(id);
      encaixe.hidden = !funciona;
      if (!funciona) return encaixe.replaceChildren();
      encaixe.style.height = `${MOLDURA[id]}px`;
      encaixe.dataset.id = id;
      encaixe.replaceChildren(prontas[id] ??= aoVivo[id]());
    };
    nova.onload = trocar;
    nova.src = endereco;
    if (nova.complete) trocar();
    // A faixa dos níveis muda de largura conforme quantos o componente tem.
    janela.querySelector('[data-no-app^="Os outros"]').style.width = '430px';
    if (mesa.dataset.estado !== 'aberta') estado('aberta');
  }

  // ---- A janela ----
  function estado(qual) {
    mesa.dataset.estado = qual;
    janela.inert = qual !== 'aberta';
    fecharMenu();
  }
  const telaCheia = () => {
    if (document.fullscreenElement) return document.exitFullscreen();
    if (!ecra.requestFullscreen) return avisar('Este navegador não abre em tela cheia.');
    return ecra.requestFullscreen().catch(() => avisar('O navegador não deixou abrir em tela cheia.'));
  };
  // No celular a janela ficaria pequena demais para o dedo: ela abre na tela inteira, deitada.
  ampliar.addEventListener('click', async () => { await telaCheia(); screen.orientation?.lock?.('landscape').catch(() => { }); });
  const titulo = $('.nb-titulo');
  let puxando = null;
  titulo.addEventListener('pointerdown', e => {
    if (e.button || mesa.classList.contains('justa')) return;
    puxando = { id: e.pointerId, dx: x - e.clientX / escala, dy: y - e.clientY / escala };
    titulo.setPointerCapture(e.pointerId);
    janela.classList.add('puxada');
  });
  titulo.addEventListener('pointermove', e => {
    if (puxando?.id !== e.pointerId) return;
    [x, y] = [Math.min(W - 160, Math.max(-820, e.clientX / escala + puxando.dx)), Math.min(H - 90, Math.max(0, e.clientY / escala + puxando.dy))];
    por();
  });
  ['pointerup', 'pointercancel'].forEach(n => titulo.addEventListener(n, () => { puxando = null; janela.classList.remove('puxada'); }));
  titulo.addEventListener('dblclick', telaCheia);

  // ---- Os menus do painel ----
  const semAcento = t => t.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  let abriu = null, peloTeclado = false;
  addEventListener('keydown', () => { peloTeclado = true; }, true);
  addEventListener('pointerdown', () => { peloTeclado = false; }, true);
  function fecharMenu(devolver) {
    if (menu.hidden) return;
    menu.hidden = true;
    if (devolver) (peloTeclado ? abriu : janela).focus({ preventScroll: true });
    abriu = null;
  }
  const itens = nomes => nomes.map(b => `<button type="button" data-id="${b.dataset.id}">${b.firstChild.textContent}${MOLDURA[b.dataset.id] ? '<i title="Funciona aqui"></i>' : ''}</button>`).join('') || '<p>Nada com esse nome.</p>';
  function abrirMenu(botao, qual) {
    if (abriu === botao) return fecharMenu(true);
    abriu = botao;
    menu.hidden = false;
    const secao = [...document.querySelectorAll('.indice section')].find(s => s.querySelector('h3').textContent === qual);
    const nomes = [...(secao ?? document.querySelector('.indice')).querySelectorAll('[data-id]')];
    menu.innerHTML = `${secao ? `<strong>${qual}</strong>` : '<input type="text" placeholder="Buscar componente" aria-label="Buscar componente" autocomplete="off">'}<div class="nb-lista">${itens(nomes)}</div>`;
    menu.classList.toggle('larga', nomes.length > 9);
    const busca = menu.querySelector('input');
    busca?.addEventListener('input', () => { const t = semAcento(busca.value.trim()); menu.querySelector('.nb-lista').innerHTML = itens(nomes.filter(b => semAcento(b.firstChild.textContent + ' ' + b.dataset.resumo).includes(t))); });
    const topo = y + (parseFloat(botao.style.top) - 6) * fator, chao = H - 46 - menu.offsetHeight - 8;
    menu.style.left = `${Math.max(8, x + 66 * fator)}px`;
    menu.style.top = `${Math.max(8, Math.min(topo, chao))}px`;
    (busca ?? menu.querySelector('button')).focus({ preventScroll: true, focusVisible: false });
  }
  menu.addEventListener('click', e => {
    const b = e.target.closest('[data-id]');
    if (b) { fecharMenu(true); vitrine.escolher(b.dataset.id); }
  });
  menu.addEventListener('keydown', e => {
    if (e.key === 'Escape') { e.stopPropagation(); e.preventDefault(); return fecharMenu(true); }
    const lista = [...menu.querySelectorAll('input, button')], i = lista.indexOf(document.activeElement), para = { ArrowDown: i + 1, ArrowUp: i - 1 }[e.key];
    if (para === undefined) { if (e.key === 'Enter' && e.target.tagName === 'INPUT') lista[1]?.click(); return; }
    e.preventDefault();
    lista[(para + lista.length) % lista.length].focus({ preventScroll: false });
  });
  mesa.addEventListener('pointerdown', e => { if (!e.target.closest('.nb-menu, [data-menu]')) fecharMenu(); });

  let sumir = 0;
  function avisar(texto, comLink) {
    clearTimeout(sumir);
    aviso.innerHTML = `<img src="img/icone.svg" alt="" width="30" height="30"><p>${texto}${comLink ? ' <a href="#baixar">Baixar</a>' : ''}</p>`;
    aviso.classList.add('a-vista');
    sumir = setTimeout(() => aviso.classList.remove('a-vista'), 4200);
  }
  aviso.addEventListener('click', e => { if (e.target.closest('a') && document.fullscreenElement) document.exitFullscreen(); });

  lugar.addEventListener('click', e => {
    const b = e.target.closest('button');
    if (!b || !vitrine) return;
    const d = b.dataset;
    if ('voltar' in d) vitrine.voltar();
    else if (d.menu) abrirMenu(b, d.menu);
    else if ('virar' in d) document.querySelector(`.temas-barra [data-usar=${claro() ? 'escuro' : 'claro'}]`).click();
    else if ('noApp' in d) avisar(d.noApp || 'Esta parte só existe no app.', true);
    else if ('cheia' in d) telaCheia();
    else if ('minimizar' in d) { estado('minimizada'); if (peloTeclado) $('.nb-app').focus({ preventScroll: true }); }
    else if ('fecharJanela' in d) { estado('fechada'); if (peloTeclado) $('.nb-atalho').focus({ preventScroll: true }); }
    else if (b.matches('.nb-atalho')) estado('aberta');
    else if (b.matches('.nb-app')) estado(mesa.dataset.estado === 'aberta' ? 'minimizada' : 'aberta');
  });

  const relogio = () => {
    const agora = new Date(), [hora, data] = mesa.querySelectorAll('.nb-tarefas b');
    hora.textContent = agora.toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
    data.textContent = agora.toLocaleDateString('pt-BR');
  };
  relogio(); setInterval(relogio, 20000);
  new ResizeObserver(medir).observe(ecra);

  return {
    teclado, areaDeTrabalho, vivo, mostrar,
    ligar(quem) { vitrine = quem; },
    /** A pessoa escolheu ver no Windows: a tampa se abre. */
    abrir(nome) {
      medir();
      mostrar(nome);
      if (calmo.matches) return;
      descida?.cancel();
      descida = null;
      $('.nb-tampa').animate([{ transform: 'rotateX(-86deg)' }, { transform: 'none' }], { duration: 860, delay: 330, easing: 'cubic-bezier(.4, .1, .15, 1)', fill: 'backwards' });
    },
    /** A tampa desce e fica fechada até a próxima vez que o notebook aparecer. */
    fechar() {
      fecharMenu();
      descida = $('.nb-tampa').animate([{ transform: 'none' }, { transform: 'rotateX(-86deg)' }], { duration: 300, easing: 'cubic-bezier(.5, 0, .75, .3)', fill: 'forwards' });
      return descida.finished.catch(() => { });
    },
    /** O tema mudou: a captura também muda. */
    pintar() { if (atual) mostrar(atual); },
  };
})();

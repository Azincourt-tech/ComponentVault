'use strict';
// Componentes que funcionam dentro do celular da página. São refeitos para a web, com as cores do tema e o mesmo
// comportamento dos do app. Cada um devolve um elemento, criado na primeira vez que aparece.

const real = v => v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL', maximumFractionDigits: 0 });

function peca(html) {
  const demo = document.createElement('div');
  demo.className = 'demo';
  demo.innerHTML = `<div class="topo"><b></b>versão para a web</div><div class="cartao">${html}</div>`;
  return demo;
}

const aoVivo = {
  signature() {
    const demo = peca(`<h4>Confirme o recebimento</h4><p>Pedido 4821, 3 volumes</p>
      <div class="folha"><canvas aria-label="Área para assinar com o dedo ou o mouse" role="img"></canvas>
      <svg viewBox="0 0 260 210" preserveAspectRatio="xMidYMid meet" aria-hidden="true"><path pathLength="1" d="M52 140c14-34 30-66 40-64s-14 58-20 64 6 2 16-14 12-22 17-20-8 24-2 26 14-18 20-26 10-2 4 10-4 18 4 14 14-20 20-26 8 4 2 14-2 14 6 10 20-26 46-32"/></svg><span>Assine aqui</span></div>
      <div class="linha"><button type="button" class="simples" data-limpar disabled>Limpar</button><button type="button" class="cheio" data-ok disabled>Confirmar</button></div>`);
    const tela = demo.querySelector('canvas'), traco = tela.getContext('2d');
    const limpar = demo.querySelector('[data-limpar]'), ok = demo.querySelector('[data-ok]');
    let ultimo = null, grossura = 3;
    const medir = () => {
      const { width, height } = tela.getBoundingClientRect(), k = devicePixelRatio || 1;
      if (!width || tela.width === Math.round(width * k)) return;
      [tela.width, tela.height] = [Math.round(width * k), Math.round(height * k)];
      traco.scale(k, k);
      apagar();
    };
    const apagar = () => {
      traco.clearRect(0, 0, tela.width, tela.height);
      demo.classList.remove('assinado', 'feito');
      [limpar.disabled, ok.disabled, ok.textContent] = [true, true, 'Confirmar'];
    };
    const ponto = e => { const r = tela.getBoundingClientRect(); return { x: e.clientX - r.x, y: e.clientY - r.y, t: e.timeStamp }; };
    tela.addEventListener('pointerdown', e => {
      medir();
      tela.setPointerCapture(e.pointerId);
      ultimo = { ...ponto(e), mx: null };
      [grossura, limpar.disabled, ok.disabled] = [3, false, false];
      demo.classList.add('assinado');
      traco.fillStyle = getComputedStyle(demo).color;
      traco.beginPath(); traco.arc(ultimo.x, ultimo.y, 1.5, 0, 7); traco.fill();
    });
    tela.addEventListener('pointermove', e => {
      if (!ultimo) return;
      // O traço afina quando a mão corre, como tinta. As curvas passam pelo meio dos pontos, e por isso não têm quina.
      for (const parte of e.getCoalescedEvents?.() ?? [e]) {
        const p = ponto(parte), rapidez = Math.hypot(p.x - ultimo.x, p.y - ultimo.y) / Math.max(1, p.t - ultimo.t);
        grossura += (Math.max(1.3, 3.6 - rapidez * 1.4) - grossura) * 0.3;
        const mx = (p.x + ultimo.x) / 2, my = (p.y + ultimo.y) / 2;
        traco.strokeStyle = getComputedStyle(demo).color;
        [traco.lineWidth, traco.lineCap] = [grossura, 'round'];
        traco.beginPath(); traco.moveTo(ultimo.mx ?? ultimo.x, ultimo.my ?? ultimo.y); traco.quadraticCurveTo(ultimo.x, ultimo.y, mx, my); traco.stroke();
        ultimo = { ...p, mx, my };
      }
    });
    ['pointerup', 'pointercancel'].forEach(n => tela.addEventListener(n, () => { ultimo = null; }));
    limpar.addEventListener('click', apagar);
    ok.addEventListener('click', () => { demo.classList.add('feito'); ok.textContent = 'Recebido'; ok.disabled = true; });
    new ResizeObserver(medir).observe(tela);
    // Mudou o tema, a tinta muda junto: a assinatura escura sumiria no fundo escuro.
    document.addEventListener('tema', () => {
      traco.save();
      traco.globalCompositeOperation = 'source-in';
      traco.fillStyle = getComputedStyle(document.documentElement).getPropertyValue('--tinta');
      traco.fillRect(0, 0, tela.width, tela.height);
      traco.restore();
    });
    return demo;
  },

  rating() {
    const notas = ['Toque numa estrela', 'Ruim', 'Regular', 'Bom', 'Muito bom', 'Excelente'];
    const estrela = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 2.6l2.9 5.9 6.5.95-4.7 4.6 1.1 6.45L12 17.45 6.2 20.5l1.1-6.45-4.7-4.6 6.5-.95z"/></svg>';
    const demo = peca(`<h4>Avalie este componente</h4><fieldset class="estrelas"><legend class="so-leitor">Nota</legend>${[1, 2, 3, 4, 5].map(n =>
      `<label><input type="radio" name="nota" value="${n}"><span class="so-leitor">${n} de 5</span>${estrela}</label>`).join('')}</fieldset><p class="valor" aria-live="polite">${notas[0]}</p>`);
    const rotulos = [...demo.querySelectorAll('label')];
    const pintar = n => rotulos.forEach((r, i) => r.classList.toggle('cheia', i < n));
    let nota = 0;
    demo.addEventListener('change', e => { nota = +e.target.value; pintar(nota); demo.querySelector('.valor').textContent = notas[nota]; });
    rotulos.forEach((r, i) => r.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse') pintar(i + 1); }));
    demo.querySelector('fieldset').addEventListener('pointerleave', () => pintar(nota));
    return demo;
  },

  slider() {
    const demo = peca(`<h4>Faixa de preço</h4><p class="valor"></p><div class="faixa"><i></i>
      <input type="range" min="0" max="1000" step="10" value="120" aria-label="Preço mínimo"><input type="range" min="0" max="1000" step="10" value="680" aria-label="Preço máximo"></div>
      <div class="linha pontas"><span>R$ 0</span><span>R$ 1.000</span></div>`);
    const [de, ate] = demo.querySelectorAll('input');
    const pintar = e => {
      // As duas pontas nunca se cruzam: a que se move para na outra.
      if (e?.target === de && +de.value > ate.value - 10) de.value = ate.value - 10;
      if (e?.target === ate && +ate.value < +de.value + 10) ate.value = +de.value + 10;
      demo.querySelector('i').style.cssText = `left:${de.value / 10}%;right:${100 - ate.value / 10}%`;
      demo.querySelector('.valor').textContent = `${real(+de.value)} a ${real(+ate.value)}`;
    };
    demo.addEventListener('input', pintar);
    // Tocar na trilha leva até lá a ponta mais perto, que segue o dedo dali em diante. As pontas em si são do navegador.
    const faixa = demo.querySelector('.faixa');
    let ponta = null;
    const levar = e => {
      const r = faixa.getBoundingClientRect(), v = Math.round((e.clientX - r.x) / r.width * 100) * 10;
      ponta ??= Math.abs(v - de.value) < Math.abs(v - ate.value) ? de : ate;
      ponta.value = v;
      pintar({ target: ponta });
    };
    faixa.addEventListener('pointerdown', e => { if (e.target.tagName !== 'INPUT') { faixa.setPointerCapture(e.pointerId); levar(e); ponta.focus({ focusVisible: false, preventScroll: true }); } });
    faixa.addEventListener('pointermove', e => { if (ponta) levar(e); });
    ['pointerup', 'pointercancel'].forEach(n => faixa.addEventListener(n, () => { ponta = null; }));
    pintar();
    return demo;
  },

  switch() {
    const demo = peca(`<h4>Ajustes</h4>${[['Sincronizar sozinho', 'Em todos os aparelhos', 1], ['Avisos de entrega', 'Só quando sair e quando chegar', 1], ['Usar dados móveis', 'Fora do Wi-Fi', 0]].map(([t, d, l]) =>
      `<label class="ajuste"><span><b>${t}</b><small>${d}</small></span><input type="checkbox" role="switch" ${l ? 'checked' : ''}><i></i></label>`).join('')}`);
    return demo;
  },

  stepper() {
    const tipos = [['Inteira', 60, 2], ['Meia', 30, 1], ['Infantil', 0, 0]];
    const demo = peca(`<h4>Ingressos</h4>${tipos.map(([n, p, q], i) => `<div class="ingresso" data-i="${i}"><span><b>${n}</b><small>${p ? real(p) : 'Grátis até 6 anos'}</small></span>
      <button type="button" data-d="-1" aria-label="Menos um, ${n}">−</button><output aria-label="${n}"><b>${q}</b></output><button type="button" data-d="1" aria-label="Mais um, ${n}">+</button></div>`).join('')}
      <div class="linha total"><span></span><b></b></div>`);
    const quantos = tipos.map(t => t[2]);
    const pintar = () => {
      demo.querySelectorAll('.ingresso').forEach((l, i) => { const [menos, mais] = l.querySelectorAll('button'); [menos.disabled, mais.disabled] = [quantos[i] === 0, quantos[i] === 9]; });
      const n = quantos.reduce((a, b) => a + b);
      demo.querySelector('.total span').textContent = n === 1 ? '1 ingresso' : `${n} ingressos`;
      demo.querySelector('.total b').textContent = real(quantos.reduce((s, q, i) => s + q * tipos[i][1], 0));
    };
    demo.addEventListener('click', e => {
      const botao = e.target.closest('[data-d]');
      if (!botao) return;
      const linha = botao.closest('.ingresso'), i = +linha.dataset.i, d = +botao.dataset.d, saida = linha.querySelector('output');
      quantos[i] += d;
      // O número rola na direção da mudança: sobe ao somar, desce ao tirar.
      const velho = saida.firstElementChild, novo = document.createElement('b');
      novo.textContent = quantos[i];
      saida.replaceChildren(velho, novo);
      if (matchMedia('(prefers-reduced-motion: reduce)').matches) velho.remove();
      else {
        const jeito = { duration: 260, easing: 'cubic-bezier(.16,1,.3,1)' };
        novo.animate([{ transform: `translateY(${d * 100}%)`, opacity: 0 }, { transform: 'none', opacity: 1 }], jeito);
        velho.animate([{ transform: 'none', opacity: 1 }, { transform: `translateY(${-d * 100}%)`, opacity: 0 }], jeito).onfinish = () => velho.remove();
      }
      pintar();
    });
    pintar();
    return demo;
  },

  colorpicker() {
    const demo = peca(`<h4>Cor do tema</h4><div class="quadro-cor" tabindex="0" role="slider" aria-label="Saturação e brilho" aria-valuemin="0" aria-valuemax="100"><i></i></div>
      <input type="range" class="matiz" min="0" max="359" step="0.1" value="23.4" aria-label="Matiz"><div class="linha amostra"><b>Publicar</b><span><strong></strong><small></small></span></div>`);
    const quadro = demo.querySelector('.quadro-cor'), matiz = demo.querySelector('.matiz'), amostra = demo.querySelector('.amostra b');
    let s = 0.983, v = 0.91; // o Cayenne da marca
    const canal = (n, h) => { const k = (n + h / 60) % 6; return v - v * s * Math.max(0, Math.min(k, 4 - k, 1)); };
    const pintar = () => {
      const h = +matiz.value, rgb = [5, 3, 1].map(n => Math.round(canal(n, h) * 255));
      const hex = '#' + rgb.map(c => c.toString(16).padStart(2, '0')).join('').toUpperCase();
      const lum = rgb.map(c => (c /= 255) <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4).reduce((a, c, i) => a + c * [0.2126, 0.7152, 0.0722][i], 0);
      const [branco, preto] = [1.05 / (lum + 0.05), (lum + 0.05) / 0.05], melhor = Math.max(branco, preto);
      quadro.style.setProperty('--matiz', h);
      quadro.firstElementChild.style.cssText = `left:${s * 100}%;top:${(1 - v) * 100}%;background:${hex}`;
      quadro.setAttribute('aria-valuenow', Math.round(s * 100));
      quadro.setAttribute('aria-valuetext', `${hex}, saturação ${Math.round(s * 100)}%, brilho ${Math.round(v * 100)}%`);
      amostra.style.cssText = `background:${hex};color:${branco > preto ? '#fff' : '#000'}`;
      demo.querySelector('strong').textContent = hex;
      demo.querySelector('.amostra small').textContent = `Texto ${branco > preto ? 'branco' : 'preto'}: ${melhor.toLocaleString('pt-BR', { maximumFractionDigits: 1 })}:1`;
    };
    const seguir = e => {
      const r = quadro.getBoundingClientRect();
      [s, v] = [Math.min(1, Math.max(0, (e.clientX - r.x) / r.width)), 1 - Math.min(1, Math.max(0, (e.clientY - r.y) / r.height))];
      pintar();
    };
    quadro.addEventListener('pointerdown', e => { quadro.setPointerCapture(e.pointerId); seguir(e); });
    quadro.addEventListener('pointermove', e => { if (quadro.hasPointerCapture(e.pointerId)) seguir(e); });
    quadro.addEventListener('keydown', e => {
      const passo = { ArrowLeft: [-0.05, 0], ArrowRight: [0.05, 0], ArrowUp: [0, 0.05], ArrowDown: [0, -0.05] }[e.key];
      if (!passo) return;
      e.preventDefault();
      [s, v] = [Math.min(1, Math.max(0, s + passo[0])), Math.min(1, Math.max(0, v + passo[1]))];
      pintar();
    });
    matiz.addEventListener('input', pintar);
    pintar();
    return demo;
  },

  progress() {
    const demo = peca(`<h4>Armazenamento</h4><div class="anel"><svg viewBox="0 0 120 120" aria-hidden="true"><circle cx="60" cy="60" r="50"/><circle cx="60" cy="60" r="50" pathLength="100"/></svg><b></b></div>
      <p>Arraste para mudar</p><input type="range" class="fino" min="0" max="100" value="72" aria-label="Armazenamento usado">`);
    const pintar = () => {
      const n = +demo.querySelector('input').value;
      demo.querySelector('circle + circle').style.strokeDashoffset = 100 - n;
      demo.querySelector('.anel').classList.toggle('cheio', n >= 90);
      demo.querySelector('.anel b').textContent = `${n}%`;
    };
    demo.addEventListener('input', pintar);
    pintar();
    return demo;
  },

  otp() {
    const demo = peca(`<h4>Digite o código</h4><p>Para testar, use 123456.</p><div class="codigo-otp">${Array.from({ length: 6 }, (_, i) =>
      `<input inputmode="numeric" maxlength="1" autocomplete="off" aria-label="Número ${i + 1} de 6">`).join('')}</div><p class="valor" role="status"></p>`);
    const casas = [...demo.querySelectorAll('input')], fala = demo.querySelector('.valor');
    const conferir = () => {
      const codigo = casas.map(c => c.value).join('');
      demo.classList.remove('certo', 'errado');
      fala.textContent = '';
      if (codigo.length < 6) return;
      const bom = codigo === '123456';
      demo.classList.add(bom ? 'certo' : 'errado');
      fala.textContent = bom ? 'Código certo' : 'Esse não é o código. Tente 123456.';
    };
    casas.forEach((casa, i) => {
      casa.addEventListener('focus', () => casa.select());
      casa.addEventListener('input', () => {
        casa.value = casa.value.replace(/\D/g, '').slice(-1);
        if (casa.value) casas[i + 1]?.focus();
        conferir();
      });
      casa.addEventListener('keydown', e => {
        if (e.key !== 'Backspace' || casa.value || !i) return;
        casas[i - 1].value = '';
        casas[i - 1].focus();
        conferir();
      });
      // Colar o código inteiro preenche as seis casas.
      casa.addEventListener('paste', e => {
        e.preventDefault();
        const numeros = e.clipboardData.getData('text').replace(/\D/g, '').slice(0, 6);
        casas.forEach((c, n) => { c.value = numeros[n] ?? ''; });
        casas[Math.min(5, numeros.length)].focus();
        conferir();
      });
    });
    return demo;
  },
};

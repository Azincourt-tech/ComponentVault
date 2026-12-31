'use strict';
// O que aparece quando se abre uma placa do "Lado a lado": os quatro níveis de cada componente, refeitos para a web com a
// cara e o comportamento dos do app. Cada um é criado na primeira vez e guarda o que a pessoa fez nele.
// As medidas vão em "em": 1em são os 16 px do app, e a placa grande só muda o tamanho da letra.

const amostras = (() => {
  const icone = d => `<svg viewBox="0 0 24 24" aria-hidden="true"><path d="${d}"/></svg>`;
  const I = {
    calendario: icone('M7 3v3M17 3v3M4 9h16M6 5h12a2 2 0 0 1 2 2v11a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2zM8 13h.01M12 13h.01M16 13h.01M8 16.5h.01M12 16.5h.01'),
    relogio: icone('M12 3.500a8.500 8.500 0 1 0 0 17 8.500 8.500 0 0 0 0-17zM12 7.500V12h3.500'),
    pessoa: icone('M12 4a4 4 0 1 0 0 8 4 4 0 0 0 0-8zM5 20.500c0-3.600 2.800-5.500 7-5.500s7 1.900 7 5.500'),
    carta: icone('M4.500 5.500h15a1.500 1.500 0 0 1 1.500 1.500v10a1.500 1.500 0 0 1-1.500 1.500h-15A1.500 1.500 0 0 1 3 17V7a1.500 1.500 0 0 1 1.500-1.500zM3.500 8l8.500 5 8.500-5'),
    cadeado: icone('M7 10.500h10a1.500 1.500 0 0 1 1.500 1.500v7a1.500 1.500 0 0 1-1.500 1.500H7A1.500 1.500 0 0 1 5.500 19v-7A1.500 1.500 0 0 1 7 10.500zM8.500 10.500V8a3.500 3.500 0 0 1 7 0v2.500'),
    olho: icone('M2.500 12S6 5.500 12 5.500 21.500 12 21.500 12 18 18.500 12 18.500 2.500 12 2.500 12zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z'),
    cima: icone('M6 15l6-6 6 6'), baixo: icone('M6 9l6 6 6-6'),
  };
  const calmo = matchMedia('(prefers-reduced-motion: reduce)');
  const criar = (classe, html) => {
    const e = document.createElement('div');
    e.className = `exemplo em-claro ${classe}`;
    e.innerHTML = html;
    return e;
  };
  const dinheiro = v => v.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });

  // ---- Datas ----
  const DIA = 864e5, hoje = (() => { const d = new Date(); return new Date(d.getFullYear(), d.getMonth(), d.getDate(), 12); })();
  const mais = (d, n) => new Date(d.getFullYear(), d.getMonth(), d.getDate() + n, 12), entre = (a, b) => Math.round((b - a) / DIA);
  const iso = d => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
  const deIso = t => { const [a, m, d] = t.split('-').map(Number); return new Date(a, m - 1, d, 12); };
  const curta = d => d.toLocaleDateString('pt-BR', { weekday: 'short', day: 'numeric', month: 'short' }).replace(' de ', ' ');
  const mesAno = d => d.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' });

  /** Um período de dois toques: o primeiro começa, o segundo termina, e um novo recomeça. */
  function periodo(caixa, de, ate, aoMudar, antigos) {
    const marcar = () => caixa.querySelectorAll('[data-dia]').forEach(b => {
      const d = deIso(b.dataset.dia), ponta = +d === +de || +d === +ate;
      b.classList.toggle('ponta', ponta);
      b.classList.toggle('dentro', !!ate && +de !== +ate && d >= de && d <= ate);
      b.classList.toggle('inicio', +d === +de); b.classList.toggle('fim', +d === +ate);
      b.classList.toggle('hoje', +d === +hoje);
      b.setAttribute('aria-pressed', ponta);
      b.disabled = !antigos && d < hoje;
    });
    caixa.addEventListener('click', e => {
      const b = e.target.closest('[data-dia]');
      if (!b) return;
      const d = deIso(b.dataset.dia);
      if (ate || d < de) [de, ate] = [d, null]; else ate = d;
      marcar(); aoMudar(de, ate);
    });
    marcar(); aoMudar(de, ate);
    return marcar;
  }
  const dia = d => `<button type="button" data-dia="${iso(d)}" aria-label="${d.toLocaleDateString('pt-BR', { day: 'numeric', month: 'long' })}">${d.getDate()}</button>`;

  const data = {
    base: () => criar('crua', `<input type="date" aria-label="Data" value="${iso(hoje)}"><input type="time" aria-label="Horário" value="00:00">`),
    estilizado() {
      const e = criar('', `<div class="dois"><label><small>Data</small><span class="caixa">${I.calendario}<b></b><input type="date" value="${iso(mais(hoje, 1))}"></span></label>
        <label class="curto"><small>Horário</small><span class="caixa">${I.relogio}<b></b><input type="time" value="09:00"></span></label></div><p class="recado" role="status"></p>`);
      const [d, h] = e.querySelectorAll('input'), [td, th] = e.querySelectorAll('b');
      const dizer = () => {
        const quando = d.value ? deIso(d.value) : hoje, n = entre(hoje, quando);
        td.textContent = quando.toLocaleDateString('pt-BR', { day: 'numeric', month: 'short', year: 'numeric' }).replaceAll(' de ', ' ');
        th.textContent = h.value || '--:--';
        const dia = n === 0 ? 'hoje' : n === 1 ? 'amanhã' : n > 1 && n < 7 ? `em ${n} dias` : `em ${quando.toLocaleDateString('pt-BR', { day: 'numeric', month: 'long' })}`;
        e.querySelector('.recado').textContent = n < 0 ? 'Esta data já passou.' : `Você será lembrado ${dia}, às ${h.value || '--:--'}.`;
      };
      [d, h].forEach(c => { c.addEventListener('input', dizer); c.addEventListener('click', () => { try { c.showPicker(); } catch { /* o navegador abre do jeito dele */ } }); });
      dizer();
      return e;
    },
    custom() {
      const domingo = mais(hoje, -hoje.getDay()), dias = Array.from({ length: 21 }, (_, i) => mais(domingo, i)), fim = dias[20];
      const titulo = domingo.getMonth() === fim.getMonth() ? mesAno(fim) : domingo.getFullYear() === fim.getFullYear() ? `${domingo.toLocaleDateString('pt-BR', { month: 'long' })} – ${mesAno(fim)}` : `${mesAno(domingo)} – ${mesAno(fim)}`;
      const e = criar('', `<div class="quadro"><strong>${titulo[0].toUpperCase() + titulo.slice(1)}</strong><div class="dias redondos">${['dom', 'seg', 'ter', 'qua', 'qui', 'sex', 'sáb'].map(n => `<i>${n}</i>`).join('')}${dias.map(dia).join('')}</div></div>
        <p class="resumo" role="status">${I.calendario}<span></span></p>`);
      const de = mais(hoje, 3), ate = mais(hoje, 6);
      periodo(e, de, ate, (a, b) => {
        const n = b ? entre(a, b) : 0;
        e.querySelector('.resumo span').textContent = b ? `${curta(a)} → ${curta(b)} · ${n === 1 ? '1 noite' : `${n} noites`}` : `${curta(a)} · escolha a volta`;
      });
      return e;
    },
    biblioteca() {
      const e = criar('sync', `<div class="quadro"><div class="mes"><span role="status"></span><button type="button" data-mes="-1" aria-label="Mês anterior">${I.cima}</button><button type="button" data-mes="1" aria-label="Próximo mês">${I.baixo}</button></div><div class="dias"></div></div>`);
      const ida = mais(hoje, 7);
      let mes = new Date(ida.getFullYear(), ida.getMonth(), 1, 12);
      const grade = e.querySelector('.dias');
      const montar = () => {
        e.querySelector('.mes span').textContent = mesAno(mes);
        const vazios = mes.getDay(), quantos = new Date(mes.getFullYear(), mes.getMonth() + 1, 0).getDate();
        grade.innerHTML = ['dom.', 'seg.', 'ter.', 'qua.', 'qui.', 'sex.', 'sáb.'].map(n => `<i>${n}</i>`).join('') + '<i></i>'.repeat(vazios) + Array.from({ length: quantos }, (_, i) => dia(mais(mes, i))).join('') + '<i></i>'.repeat(42 - vazios - quantos);
      };
      montar();
      const marcar = periodo(e, ida, mais(ida, 6), () => { }, true);
      e.addEventListener('click', ev => { const b = ev.target.closest('[data-mes]'); if (b) { mes = new Date(mes.getFullYear(), mes.getMonth() + +b.dataset.mes, 1, 12); montar(); marcar(); } });
      return e;
    },
  };

  // ---- Quantidade ----
  const passos = (e, n, min, max, d, aoMudar) => {
    const [menos, mais] = e.querySelectorAll('[data-d]');
    const por = v => { n = Math.min(max, Math.max(min, v)); [menos.disabled, mais.disabled] = [n === min, n === max]; aoMudar(n); };
    menos.addEventListener('click', () => por(n - d)); mais.addEventListener('click', () => por(n + d));
    por(n);
    return por;
  };
  const quantidade = {
    base() {
      const e = criar('crua linha', `<button type="button" data-d aria-label="Menos">−</button><button type="button" data-d aria-label="Mais">+</button><span role="status"></span>`);
      passos(e, 1, 0, 10, 1, n => { e.querySelector('span').textContent = `Quantidade: ${n}`; });
      return e;
    },
    estilizado() {
      const e = criar('', `<div class="quadro"><div class="entre"><div><strong>Camiseta Component Gallery</strong><p>R$ 89,90 cada · máximo de 5 por pedido</p></div><div class="contador"><button type="button" data-d aria-label="Menos uma camiseta">−</button><output></output><button type="button" data-d aria-label="Mais uma camiseta">+</button></div></div><hr><div class="entre"><span>Subtotal</span><strong class="soma"></strong></div></div>`);
      passos(e, 1, 1, 5, 1, n => { e.querySelector('output').textContent = n; e.querySelector('.soma').textContent = dinheiro(n * 89.9); });
      return e;
    },
    custom: () => aoVivo.stepper(),
    biblioteca() {
      const campo = (nome, dica) => `<div class="numero"><small>${nome}</small><span class="caixa"><button type="button" data-d aria-label="Menos, ${nome}">−</button><input inputmode="numeric" autocomplete="off" aria-label="${nome}"><button type="button" data-d aria-label="Mais, ${nome}">+</button></span><p>${dica}</p></div>`;
      const e = criar('sync', campo('Quantidade', 'Máximo de 5 por pedido.') + campo('Gorjeta', 'De 0% a 30%, de 5 em 5.'));
      [[1, 1, 5, 1, ''], [10, 0, 30, 5, '%']].forEach(([n, min, max, d, sinal], i) => {
        const caixa = e.querySelectorAll('.numero')[i], entrada = caixa.querySelector('input');
        const por = passos(caixa, n, min, max, d, v => { entrada.value = v + sinal; });
        entrada.addEventListener('focus', () => entrada.select());
        entrada.addEventListener('change', () => { const v = parseInt(entrada.value, 10); por(Number.isNaN(v) ? n : Math.round(v / d) * d); });
      });
      return e;
    },
  };

  // ---- Progresso ----
  /** Leva um valor de 0 a 1 no tempo dado. Com menos movimento, vai direto. */
  function correr(ms, passo, fim) {
    if (calmo.matches) { passo(1); fim(); return; }
    const inicio = performance.now();
    const andar = agora => { const t = Math.min(1, (agora - inicio) / ms); passo(t); if (t < 1) requestAnimationFrame(andar); else fim(); };
    requestAnimationFrame(andar);
  }
  const etapas = (n, feitas, nomes) => `<div class="etapas" role="group" aria-label="Etapas">${Array.from({ length: n }, (_, i) => `<button type="button" data-etapa="${i + 1}" aria-label="${nomes[i]}"></button>`).join('')}</div>`;
  const ligarEtapas = (e, feitas, dizer) => {
    const por = n => { e.querySelectorAll('[data-etapa]').forEach(b => { b.classList.toggle('feita', +b.dataset.etapa <= n); b.setAttribute('aria-current', +b.dataset.etapa === n ? 'step' : 'false'); }); dizer(n); };
    e.addEventListener('click', ev => { const b = ev.target.closest('[data-etapa]'); if (b) por(+b.dataset.etapa); });
    por(feitas);
  };
  const progresso = {
    base() {
      const e = criar('crua', `<div class="barra-crua"><i></i></div><button type="button">Simular um envio</button>`);
      const barra = e.querySelector('i'), botao = e.querySelector('button');
      barra.style.width = '40%';
      botao.addEventListener('click', () => { botao.disabled = true; correr(2600, t => { barra.style.width = `${t * 100}%`; }, () => { botao.disabled = false; }); });
      return e;
    },
    estilizado() {
      const nomes = ['Dados pessoais', 'Endereço', 'Pagamento', 'Revisão'], depois = ['endereço', 'forma de pagamento', 'revisão', ''];
      const e = criar('', `<div class="quadro"><div class="entre"><span>relatorio-q4.pdf</span><strong class="quanto"></strong></div><div class="trilho"><i></i></div><div class="entre"><p class="detalhe" role="status"></p><button type="button" class="contorno">Enviar</button></div></div>
        <small>Cadastro em etapas</small>${etapas(4, 2, nomes)}<div class="entre"><strong class="nome"></strong><small class="qual"></small></div><p class="proxima"></p>`);
      const botao = e.querySelector('.contorno');
      const por = t => {
        e.querySelector('.quanto').textContent = `${Math.round(t * 100)}%`;
        e.querySelector('.trilho i').style.width = `${t * 100}%`;
        const falta = Math.ceil((1 - t) * 6);
        e.querySelector('.detalhe').textContent = t >= 1 ? '5 MB enviados' : `${(t * 5).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} MB de 5 MB${t ? ` · cerca de ${falta} s` : ''}`;
      };
      por(0);
      botao.addEventListener('click', () => { botao.disabled = true; correr(6000, por, () => { botao.disabled = false; botao.textContent = 'Enviar de novo'; }); });
      ligarEtapas(e, 2, n => {
        e.querySelector('.nome').textContent = nomes[n - 1]; e.querySelector('.qual').textContent = `Etapa ${n} de 4`;
        e.querySelector('.proxima').textContent = depois[n - 1] ? `A seguir: ${depois[n - 1]}.` : 'É a última etapa.';
      });
      return e;
    },
    custom: () => aoVivo.progress(),
    biblioteca() {
      const e = criar('sync', `<div class="entre"><small>Reprodução</small><small class="tempo"></small></div><div class="ouvir"><i class="lido"></i><i></i><input type="range" min="0" max="1865" value="760" aria-label="Posição da reprodução"></div>
        <div class="entre"><small>Cadastro</small><small class="qual"></small></div>${etapas(4, 3, ['Etapa 1', 'Etapa 2', 'Etapa 3', 'Etapa 4'])}
        <div class="disco"><svg viewBox="0 0 120 120" aria-hidden="true"><circle cx="60" cy="60" r="50"/><circle cx="60" cy="60" r="50" pathLength="100"/></svg><b></b><div><strong>Armazenamento</strong><p></p></div></div>
        <input type="range" class="fino" min="0" max="100" value="72" aria-label="Armazenamento usado">`);
      const [onde, disco] = e.querySelectorAll('input'), hora = s => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
      const tocar = () => { const t = onde.value / 1865; e.querySelector('.tempo').textContent = `${hora(+onde.value)} de 31:05`; e.querySelector('.ouvir i:not(.lido)').style.width = `${t * 100}%`; e.querySelector('.lido').style.width = `${Math.min(1, t + 0.27) * 100}%`; };
      const encher = () => { const n = +disco.value; e.querySelector('circle + circle').style.strokeDashoffset = 100 - n; e.querySelector('.disco b').textContent = `${n}%`; e.querySelector('.disco p').textContent = `${(n / 10).toLocaleString('pt-BR')} GB de 10 GB`; };
      onde.addEventListener('input', tocar); disco.addEventListener('input', encher);
      tocar(); encher();
      ligarEtapas(e, 3, n => { e.querySelector('.qual').textContent = `Etapa ${n} de 4`; });
      return e;
    },
  };

  // ---- Campo ----
  const email = v => !v ? 'Digite o seu e-mail.' : !v.includes('@') ? 'Falta o domínio, ex.: @empresa.com' : /^\S+@\S+\.\S{2,}$/.test(v) ? '' : 'Confira o que vem depois do @.';
  /** O erro só aparece quando se sai do campo, e some assim que é corrigido. */
  function conferir(entrada, regra, mostrar) {
    let saiu = false;
    const ver = () => mostrar(saiu ? regra(entrada.value.trim()) : '');
    entrada.addEventListener('blur', () => { if (entrada.value) saiu = true; ver(); });
    entrada.addEventListener('input', ver);
    return () => { saiu = true; ver(); return !regra(entrada.value.trim()); };
  }
  const espiar = (e, entrada) => e.addEventListener('click', ev => {
    const b = ev.target.closest('.espiar');
    if (!b) return;
    const ver = entrada.type === 'password';
    entrada.type = ver ? 'text' : 'password';
    b.setAttribute('aria-pressed', ver);
  });
  const campo = {
    base: () => criar('crua', `<input placeholder="Nome do componente" aria-label="Nome do componente" autocomplete="off"><input type="email" placeholder="E-mail" aria-label="E-mail" autocomplete="off"><input type="password" placeholder="Senha" aria-label="Senha" autocomplete="new-password">`),
    estilizado() {
      const um = (nome, ic, dica, tipo, extra = '') => `<label class="campo"><small>${nome}</small><span class="caixa">${ic}<input type="${tipo}" placeholder="${dica}" autocomplete="${tipo === 'password' ? 'new-password' : 'off'}">${extra}</span><em role="status"></em></label>`;
      const e = criar('', um('Nome', I.pessoa, 'Como devemos te chamar', 'text') + um('E-mail', I.carta, 'voce@exemplo.com', 'email') + um('Senha', I.cadeado, '', 'password', `<button type="button" class="espiar" aria-label="Mostrar a senha" aria-pressed="false">${I.olho}</button>`));
      const [, correio, senha] = e.querySelectorAll('input'), aviso = c => t => { const l = c.closest('.campo'); l.classList.toggle('errado', !!t); l.querySelector('em').textContent = t; };
      conferir(correio, email, aviso(correio));
      conferir(senha, v => v.length < 8 ? 'Use pelo menos 8 caracteres.' : '', aviso(senha));
      espiar(e, senha);
      return e;
    },
    custom() {
      const um = (nome, valor = '', classe = '', modo = 'text') => `<label class="sobe ${classe}"><input placeholder=" " value="${valor}" inputmode="${modo}" autocomplete="off"><span>${nome}</span></label>`;
      const e = criar('', `${um('CEP', '', '', 'numeric')}${um('Rua', 'Av. Paulista')}<div class="dois">${um('Número', '', 'curto', 'numeric')}${um('Complemento (opcional)')}</div><div class="entre"><button type="button" class="cheio">Continuar</button><p role="status"></p></div>`);
      const [cep, rua, numero] = e.querySelectorAll('input'), fala = e.querySelector('p');
      cep.addEventListener('input', () => { const n = cep.value.replace(/\D/g, '').slice(0, 8); cep.value = n.length > 5 ? `${n.slice(0, 5)}-${n.slice(5)}` : n; });
      e.addEventListener('input', ev => { ev.target.closest('.sobe')?.classList.remove('errado'); fala.textContent = ''; });
      e.querySelector('.cheio').addEventListener('click', () => {
        const faltam = [[cep, cep.value.length < 9, 'o CEP'], [rua, !rua.value.trim(), 'a rua'], [numero, !numero.value.trim(), 'o número']].filter(f => f[1]);
        [cep, rua, numero].forEach(c => c.closest('.sobe').classList.toggle('errado', faltam.some(f => f[0] === c)));
        fala.textContent = faltam.length ? `Falta ${faltam[0][2]}.` : 'Endereço completo.';
        faltam[0]?.[0].focus();
      });
      return e;
    },
    biblioteca() {
      const um = (nome, ic, valor, ajuda, tipo, extra = '') => `<label class="borda"><span class="caixa">${ic}<input type="${tipo}" placeholder=" " value="${valor}" autocomplete="${tipo === 'password' ? 'new-password' : 'off'}"><b>${nome}</b>${extra}</span><em data-ajuda="${ajuda}">${ajuda}</em></label>`;
      const e = criar('sync', um('Nome completo', I.pessoa, '', 'Como aparece no seu perfil.', 'text') + um('E-mail', I.carta, 'ana.souza', 'Só para avisos da sua conta.', 'email') + um('Senha', I.cadeado, '', 'De 8 a 20 caracteres.', 'password', `<button type="button" class="espiar" aria-label="Mostrar a senha" aria-pressed="false">${I.olho}</button>`));
      const [, correio, senha] = e.querySelectorAll('input'), aviso = c => t => { const l = c.closest('.borda'), em = l.querySelector('em'); l.classList.toggle('errado', !!t); em.textContent = t || em.dataset.ajuda; };
      conferir(correio, email, aviso(correio))();
      conferir(senha, v => v.length === 7 ? 'Falta 1 caractere.' : v.length < 7 ? `Faltam ${8 - v.length} caracteres.` : v.length > 20 ? 'Passou de 20 caracteres.' : '', aviso(senha));
      espiar(e, senha);
      return e;
    },
  };

  const todas = { data, quantidade, progresso, campo }, prontas = {};
  return (qual, nivel) => prontas[`${qual}-${nivel}`] ??= (() => {
    const e = todas[qual][nivel]();
    e.classList.add('exemplo', 'em-claro');
    return e;
  })();
})();

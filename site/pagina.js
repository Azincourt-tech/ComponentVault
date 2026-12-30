'use strict';
const raiz = document.documentElement;

// ---- Tema: vale para a página toda, como no app ----
const botoesTema = document.querySelectorAll('.seletor button');
function usarTema(tema, guardar) {
  raiz.dataset.tema = tema;
  botoesTema.forEach(b => b.setAttribute('aria-pressed', b.dataset.usar === tema));
  vitrine.repintar();
  document.dispatchEvent(new Event('tema'));
  requestAnimationFrame(() => { document.querySelector('meta[name=theme-color]').content = getComputedStyle(raiz).getPropertyValue('--fundo').trim(); });
  if (guardar) try { localStorage.setItem('tema', tema); } catch { /* navegação privada: vale só nesta visita */ }
}
let virando = 0;
/** O tema novo se abre a partir do botão tocado. Fundo, texto e capturas mudam juntos: nada fica ilegível no meio. */
function virarTema(botao) {
  const aplicar = () => usarTema(botao.dataset.usar, true);
  if (!document.startViewTransition || calmo.matches) return aplicar();
  const r = botao.getBoundingClientRect(), x = r.x + r.width / 2, y = r.y + r.height / 2;
  const raio = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
  const vez = ++virando;
  raiz.classList.add('virando');
  const troca = document.startViewTransition(aplicar);
  troca.ready.then(() => raiz.animate({ clipPath: [`circle(0px at ${x}px ${y}px)`, `circle(${raio}px at ${x}px ${y}px)`] }, { duration: 560, easing: 'cubic-bezier(.4, 0, .2, 1)', pseudoElement: '::view-transition-new(root)' }), () => { });
  troca.finished.finally(() => { if (vez === virando) raiz.classList.remove('virando'); });
}
botoesTema.forEach(b => b.addEventListener('click', () => { if (b.dataset.usar !== raiz.dataset.tema) virarTema(b); }));

// ---- Segurar para confirmar, como o HoldButton do app: 1,2 s, e soltar antes desfaz ----
const segurar = document.querySelector('.segurar');
const desfazer = document.querySelector('.desfazer');
const aviso = document.querySelector('.prova [role=status]');
let quanto = 0, segurando = false, antes = 0, quadro = 0;
function andar(agora) {
  const passou = Math.min(200, agora - antes); // aba que volta do fundo não confirma sozinha
  antes = agora;
  quanto = Math.min(1, Math.max(0, quanto + (segurando ? passou / 1200 : -passou / 300)));
  segurar.style.setProperty('--quanto', quanto);
  if (quanto === 1) return confirmar(true);
  quadro = segurando || quanto > 0 ? requestAnimationFrame(andar) : 0;
}
function apertar(ligado) {
  if (segurar.dataset.feito !== undefined || segurando === ligado) return;
  segurando = ligado;
  if (!quadro) { antes = performance.now(); quadro = requestAnimationFrame(andar); }
}
function confirmar(feito) {
  cancelAnimationFrame(quadro);
  [quanto, segurando, quadro] = [0, false, 0];
  segurar.style.setProperty('--quanto', 0);
  segurar.toggleAttribute('data-feito', feito);
  segurar.querySelector('span').textContent = feito ? 'Projeto excluído' : 'Segure para excluir';
  desfazer.hidden = !feito;
  aviso.textContent = feito ? 'Projeto excluído' : '';
  if (!feito) segurar.focus({ preventScroll: true });
}
segurar.addEventListener('pointerdown', e => { if (e.button === 0) { segurar.setPointerCapture(e.pointerId); apertar(true); } });
// Escorregar para fora também desiste. No toque, o "pointerleave" não avisa: é preciso olhar onde o dedo está.
segurar.addEventListener('pointermove', e => {
  const r = segurar.getBoundingClientRect();
  if (segurando && (e.clientX < r.left - 10 || e.clientX > r.right + 10 || e.clientY < r.top - 10 || e.clientY > r.bottom + 10)) apertar(false);
});
['pointerup', 'pointercancel', 'blur'].forEach(n => segurar.addEventListener(n, () => apertar(false)));
segurar.addEventListener('keydown', e => { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); if (!e.repeat) apertar(true); } });
segurar.addEventListener('keyup', e => { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); apertar(false); } });
segurar.addEventListener('contextmenu', e => e.preventDefault());
desfazer.addEventListener('click', () => confirmar(false));

usarTema(raiz.dataset.tema, false);

// ---- Trocar o componente da abertura ----
const frases = {
  data: ['É o que o sistema entrega, sem nenhum estilo.', 'O mesmo controle recebe as cores, as medidas e os estados do design system.', 'Desenhado do zero quando o controle não dá conta, como esta faixa de três semanas.', 'Feito com um pacote gratuito. Este calendário é o da Syncfusion.'],
  quantidade: ['É o que o sistema entrega. O valor precisa de um texto ao lado.', 'O valor vem para o meio dos botões, e o subtotal acompanha.', 'Desenhado do zero: o número rola na direção da mudança.', 'Feito com um pacote gratuito. O da Syncfusion também aceita digitar o valor.'],
  progresso: ['É o que o sistema entrega: uma barra, sem dizer o que carrega.', 'A mesma barra ganha nome, porcentagem e etapas.', 'Desenhado do zero: o anel acompanha o valor sem pular.', 'Feito com um pacote gratuito. O da Syncfusion traz barra, etapas e anel.'],
  campo: ['É o que o sistema entrega. A dica some quando se começa a digitar.', 'O mesmo campo ganha rótulo, ícone e estados de foco e de erro.', 'Desenhado do zero: a dica sobe e vira rótulo quando o campo tem texto.', 'Feito com um pacote gratuito. O da Syncfusion traz ajuda e aviso de erro.'],
};
// Nestes dois, a placa Custom traz o componente funcionando, e não a foto: dá para comparar o cru usando o acabado.
const vivasNaPlaca = { quantidade: 'stepper', progresso: 'progress' };
const alternativas = { base: 'sem estilo', estilizado: 'estilizado', custom: 'desenhado do zero', biblioteca: 'de biblioteca' };
const opcoes = [...document.querySelectorAll('[data-troca]')];
let trocando = 0;
function carregar(qual) {
  return Promise.all(Object.keys(alternativas).map(n => {
    const nova = new Image();
    nova.src = `img/niveis/${qual}-${n}.jpg`;
    return nova.decode().then(() => nova, () => nova);
  }));
}
async function trocar(opcao) {
  const qual = opcao.dataset.troca, vez = ++trocando;
  opcoes.forEach(o => o.setAttribute('aria-pressed', o === opcao));
  const novas = await carregar(qual);
  if (vez !== trocando) return; // escolheram outro enquanto este carregava
  Object.keys(alternativas).forEach((n, i) => {
    const nivel = document.querySelector('.pilha .' + n), placa = nivel.querySelector('.placa');
    let nova = novas[i];
    Object.assign(nova, { alt: `${opcao.textContent}, ${alternativas[n]}`, width: nova.naturalWidth, height: nova.naturalHeight });
    nivel.querySelector('.legenda p').textContent = document.querySelectorAll('.explica span')[i].textContent = frases[qual][i];
    // Numa placa pequena, os botões ficariam menores que o dedo: ali continua a foto.
    if (n === 'custom' && vivasNaPlaca[qual] && placa.offsetWidth >= 230) {
      nova = aoVivo[vivasNaPlaca[qual]]();
      nova.classList.add('em-claro');
      nivel.querySelector('.legenda p').textContent += ' Esta funciona: experimente.';
    }
    placa.replaceChildren(nova);
    // A nova cresce de dentro da placa, da mais simples à mais completa. Uma troca no meio da outra só recomeça.
    if (raiz.classList.contains('vivo')) nova.animate([{ opacity: 0, transform: 'scale(.86)' }, { opacity: 1, transform: 'none' }], { duration: 380, delay: [0, 45, 80, 105][i], easing: 'cubic-bezier(.16, 1, .3, 1)', fill: 'backwards' });
  });
}
opcoes.forEach(o => {
  o.addEventListener('click', () => trocar(o));
  o.addEventListener('pointerenter', () => carregar(o.dataset.troca), { once: true });
});

// ---- O palco: a rolagem abre a pilha do ícone nos quatro níveis ----
// No CSS, a posição final é a normal da página: sem GSAP, ou com menos movimento, os níveis já nascem abertos.
if (raiz.classList.contains('vivo') && window.gsap && window.ScrollTrigger) {
  gsap.registerPlugin(ScrollTrigger);
  const midia = gsap.matchMedia();
  midia.add({ largo: '(min-width: 861px) and (min-height: 541px)', estreito: '(max-width: 860px) and (min-height: 541px)' }, contexto => {
    const { largo } = contexto.conditions;
    const cena = document.querySelector('.cena');
    const convite = document.querySelector('.convite');
    const niveis = ['base', 'custom', 'biblioteca', 'estilizado'].map(n => document.querySelector('.pilha .' + n)); // de baixo para cima
    const placas = niveis.map(n => n.querySelector('.placa'));
    const passo = largo ? 0.3 : 0.25; // distância entre as camadas, em partes do lado
    // Tudo o que a conta precisa, lido de uma vez: ler o layout entre uma escrita e outra obriga o navegador a refazer a
    // página a cada camada, e num celular simples a abertura engasgava por meio segundo.
    let medidas;
    const medir = () => {
      const lado = placas[0].offsetWidth, chao = cena.offsetHeight - 16;
      // A pilha começa embaixo da barra ou, no celular, embaixo dos botões.
      const teto = largo ? 92 : convite.offsetParent.offsetTop + convite.offsetTop + convite.offsetHeight + 12;
      // Deitada, a placa tem 1,41 do lado de largura e a metade disso de altura.
      const escala = Math.min(largo ? 1.3 : 1.12, (chao - teto) / (lado * (0.71 + 3 * passo)));
      const meio = cena.offsetWidth * (largo ? 0.73 : 0.5), pilha = niveis[0].offsetParent;
      const de = pilha === cena ? { x: 0, y: 0 } : { x: pilha.offsetLeft, y: pilha.offsetTop };
      medidas = {
        lado, escala,
        // Do lugar de cada um na fileira até o lugar dele na pilha.
        ate: niveis.map((n, camada) => ({
          x: meio - (de.x + n.offsetLeft + lado / 2),
          y: (teto + chao) / 2 + (1.5 - camada) * lado * escala * passo - (de.y + n.offsetTop + lado / 2),
        })),
      };
    };
    medir();
    ScrollTrigger.addEventListener('refreshInit', medir);

    const abrir = gsap.timeline({
      defaults: { ease: 'none' },
      scrollTrigger: { trigger: '.palco', start: 'top top', end: 'bottom bottom', scrub: 0.5, invalidateOnRefresh: true },
    });
    abrir
      .to('h1', { scale: largo ? 0.62 : 0.8, duration: 0.5, ease: 'power1.inOut' }, 0)
      .to(convite, { autoAlpha: 0, y: -30, duration: 0.18 }, 0.02);
    niveis.forEach((nivel, camada) => {
      const quando = 0.06 + (3 - camada) * 0.055; // a de cima sai primeiro, como quem destampa
      abrir
        .fromTo(nivel, { x: () => medidas.ate[camada].x, y: () => medidas.ate[camada].y }, { x: 0, y: 0, duration: 0.56, ease: 'power2.inOut' }, quando)
        // Deitar é achatar pela metade e girar 45 graus, como no ícone. São dois elementos porque a ordem importa.
        .fromTo(nivel.querySelector('.plano'), { scaleY: 0.5 }, { scaleY: 1, duration: 0.5, ease: 'power2.inOut' }, quando + 0.05)
        .fromTo(placas[camada], { rotation: 45, scale: () => medidas.escala, '--anel': '9px' }, { rotation: 0, scale: 1, '--anel': '0px', duration: 0.5, ease: 'power2.inOut' }, quando + 0.05)
        // Só opacidade: escondidas de verdade, as legendas sumiriam também para o leitor de tela.
        .fromTo(nivel.querySelector('.legenda'), { opacity: 0, y: 18 }, { opacity: 1, y: 0, duration: 0.14, ease: 'power2.out' }, quando + 0.52);
    });
    abrir.fromTo('.troca', { opacity: 0, y: 14 }, { opacity: 1, y: 0, duration: 0.12, ease: 'power2.out' }, 0.68);
    abrir.to({}, { duration: 0.16 }); // parado no fim, para dar tempo de olhar

    // Ao abrir a página, as camadas assentam uma sobre a outra.
    const planos = niveis.map(n => n.querySelector('.plano'));
    const chegada = scrollY < 40 ? gsap.from(planos, { y: -90, autoAlpha: 0, duration: 0.9, ease: 'expo.out', stagger: 0.09 }) : null;

    // Fechada, a pilha é um objeto: segue o mouse em profundidade, separa as camadas onde ele aponta e abre com um toque.
    const levar = planos.map(p => ({ x: gsap.quickTo(p, 'x', { duration: 0.7, ease: 'power3' }), y: gsap.quickTo(p, 'y', { duration: 0.5, ease: 'power3' }) }));
    let [mx, my, apontada] = [0, 0, -1];
    cena.classList.add('presa');
    const posicionar = () => {
      cena.classList.toggle('aberta', abrir.progress() > 0.7);
      if (chegada?.isActive()) return;
      const fechada = 1 - Math.min(1, abrir.progress() * 3);
      levar.forEach((l, camada) => {
        const fundo = camada - 1.5;
        l.x(mx * fundo * 16 * fechada);
        // As de cima da apontada sobem e a deixam à vista.
        l.y((my * fundo * 9 - (apontada >= 0 && camada > apontada ? medidas.lado * 0.2 : 0)) * fechada);
      });
    };
    abrir.eventCallback('onUpdate', posicionar);
    const olhar = e => {
      if (e.pointerType !== 'mouse') return;
      [mx, my] = [e.clientX / innerWidth * 2 - 1, e.clientY / innerHeight * 2 - 1];
      apontada = niveis.indexOf(e.target.closest('.pilha li'));
      posicionar();
      // Aberta, é a placa embaixo do mouse que se inclina.
      placas.forEach((placa, i) => {
        const r = i === apontada && abrir.progress() > 0.86 && !placa.querySelector('.demo') ? placa.getBoundingClientRect() : null;
        gsap.to(placa, { rotationY: r ? ((e.clientX - r.x) / r.width - 0.5) * 14 : 0, rotationX: r ? (0.5 - (e.clientY - r.y) / r.height) * 14 : 0, transformPerspective: 900, duration: 0.5, ease: 'power3', overwrite: 'auto' });
      });
    };
    const sair = () => { [mx, my, apontada] = [0, 0, -1]; posicionar(); gsap.to(placas, { rotationX: 0, rotationY: 0, duration: 0.6, ease: 'power3', overwrite: 'auto' }); };
    const tocar = e => {
      if (!e.target.closest('.placa') || abrir.progress() > 0.5) return;
      ate(0.94);
    };
    // A rolagem do navegador passaria por tudo em um terço de segundo. Aqui ela tem o tempo da abertura, e larga na hora
    // se a pessoa mexer.
    let rolando = null;
    const largar = () => { rolando?.kill(); rolando = null; };
    const ate = parte => {
      largar();
      const onde = { y: scrollY }, alvo = (document.querySelector('.palco').offsetHeight - innerHeight) * parte;
      rolando = gsap.to(onde, { y: alvo, duration: 1.15, ease: 'power2.inOut', onUpdate: () => scrollTo({ top: onde.y, behavior: 'instant' }), onComplete: largar });
    };
    const largam = ['wheel', 'touchstart', 'keydown'];
    largam.forEach(n => addEventListener(n, largar, { passive: true }));
    // Quem chega pelo teclado à troca de componente precisa ver o que ela troca.
    const focar = () => { if (abrir.progress() < 0.7) scrollTo({ top: (document.querySelector('.palco').offsetHeight - innerHeight) * 0.94, behavior: 'instant' }); };
    document.querySelector('.troca').addEventListener('focusin', focar);
    cena.addEventListener('pointermove', olhar);
    cena.addEventListener('pointerleave', sair);
    cena.addEventListener('click', tocar);

    // Fora do palco e dos temas a luz recua: ali o assunto é outro.
    gsap.fromTo('.luz', { '--luz': 1 }, { '--luz': 0.28, ease: 'none', scrollTrigger: { trigger: '#codigo', start: 'top bottom', end: 'top 40%', scrub: true } });

    // O celular sobe um pouco mais depressa que a janela: os dois se separam em planos.
    gsap.fromTo('.aparelhos .celular', { yPercent: 16 }, { yPercent: 0, ease: 'none', scrollTrigger: { trigger: '.aparelhos', start: 'top bottom', end: 'bottom 85%', scrub: 0.5 } });

    return () => {
      ScrollTrigger.removeEventListener('refreshInit', medir);
      cena.removeEventListener('pointermove', olhar);
      cena.removeEventListener('pointerleave', sair);
      cena.removeEventListener('click', tocar);
      document.querySelector('.troca').removeEventListener('focusin', focar);
      largar();
      largam.forEach(n => removeEventListener(n, largar));
      cena.classList.remove('presa', 'aberta');
    };
  });
  raiz.classList.add('pronto'); // o CSS só mostra a pilha a partir daqui
} else {
  raiz.classList.remove('vivo');
}

// ---- Copiar o trecho ----
const copiar = document.querySelector('[data-copiar]');
copiar.addEventListener('click', async () => {
  const codigo = copiar.closest('figure').querySelector('code');
  try {
    await navigator.clipboard.writeText(codigo.textContent);
    copiar.textContent = 'Copiado';
  } catch {
    getSelection().selectAllChildren(codigo);
    copiar.textContent = 'Selecionado';
  }
  setTimeout(() => { copiar.textContent = 'Copiar'; }, 2000);
});

// ---- Baixar ----
// Com um Release no ar, os botões passam a apontar para os arquivos. Sem ele, ou sem resposta do GitHub, levam à
// página de Releases, que é o que está no HTML.
fetch('https://api.github.com/repos/Azincourt-tech/ComponentVault/releases/latest')
  .then(r => r.ok ? r.json() : null)
  .then(release => {
    if (!release) return;
    for (const arquivo of release.assets) {
      document.querySelectorAll(`[data-arquivo="${CSS.escape(arquivo.name)}"]`).forEach(a => { a.href = arquivo.browser_download_url; });
      document.querySelectorAll(`[data-tamanho="${CSS.escape(arquivo.name)}"]`).forEach(s => { s.textContent = `${Math.round(arquivo.size / 1048576)} MB.`; });
    }
    // No começo da página, o botão vai direto ao arquivo de quem está vendo.
    const principal = document.querySelector('[data-baixar]');
    const [onde, nome] = /Android/i.test(navigator.userAgent) ? ['Android', 'ComponentGallery-android-arm64.apk'] : /Windows/i.test(navigator.userAgent) ? ['Windows', 'ComponentGallery-windows-x64.zip'] : [];
    const meu = release.assets.find(a => a.name === nome);
    if (meu) { principal.href = meu.browser_download_url; principal.textContent = `Baixar para ${onde}`; }

    const data = new Date(release.published_at).toLocaleDateString('pt-BR', { day: 'numeric', month: 'long', year: 'numeric' });
    document.querySelector('[data-versao]').textContent = `Versão ${release.tag_name.replace(/^v/, '')}, de ${data}. O app não tem cadastro nem anúncio, e os favoritos e as preferências ficam só no seu aparelho. Depois de instalado, ele avisa quando sai uma versão nova.`;
  })
  .catch(() => { });

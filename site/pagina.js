'use strict';
const raiz = document.documentElement;

// ---- Tema: vale para a página toda, como no app ----
const botoesTema = document.querySelectorAll('[data-usar]');
function usarTema(tema, guardar) {
  raiz.dataset.tema = tema;
  botoesTema.forEach(b => b.setAttribute('aria-pressed', b.dataset.usar === tema));
  vitrine.repintar();
  historia.refazer(); // a cena termina sempre no tema da página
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

// Com a cena no ar, os temas são uma parte da história, e não um lugar na página.
document.querySelector('.barra a[href="#temas"]').addEventListener('click', e => { if (historia.ir(6)) e.preventDefault(); });

// ---- Voltar ao topo ----
const aoTopo = document.querySelector('.ao-topo');
/** No computador ele surge depois de pouco mais de uma tela. No celular, só depois da história, que já tem a barra dela. */
function verAltura() {
  const estreita = matchMedia('(max-width: 860px)').matches, palco = document.querySelector('.palco');
  // No celular, ela sai enquanto o aparelho do catálogo está ali: ficaria em cima da seta de próximo.
  const { top, bottom } = document.querySelector('.mostra').getBoundingClientRect(), emCima = estreita && top < innerHeight - 60 && bottom > innerHeight - 70;
  aoTopo.classList.toggle('a-vista', !emCima && scrollY > (estreita ? palco.offsetTop + palco.offsetHeight - innerHeight * 0.5 : innerHeight * 1.2));
}
addEventListener('scroll', verAltura, { passive: true });
addEventListener('resize', verAltura);
verAltura();
aoTopo.addEventListener('click', e => {
  const subir = () => { if (!historia.recomecar()) scrollTo({ top: 0, behavior: 'instant' }); verAltura(); };
  // De perto, a história volta rolando. De longe ela passaria inteira de trás para a frente: melhor ir direto.
  if (scrollY < innerHeight * 3 && historia.ir(0)) { /* já está subindo */ }
  else if (!document.startViewTransition || calmo.matches) subir();
  else {
    raiz.classList.add('subindo');
    document.startViewTransition(subir).finished.finally(() => raiz.classList.remove('subindo'));
  }
  if (e.detail === 0) document.querySelector('.marca').focus({ preventScroll: true }); // veio do teclado: o foco sobe junto
});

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

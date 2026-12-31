'use strict';
// A pilha do ícone em WebGL2, sem biblioteca. Este arquivo só desenha: recebe onde está cada placa e em que tema, e não
// sabe nada da rolagem (historia.js). Uma unidade é um pixel da página, com o zero no meio da tela. Por isso o que está
// de frente, em z = 0, cai exatamente em cima do HTML.

const Cena = (() => {
  const limitar = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
  const misturar = (a, b, t) => a + (b - a) * t;
  const suave = t => (t = limitar(t), t * t * t * (t * (6 * t - 15) + 10));

  // ---- Giros, em quatérnions ----
  const giro = (x, y, z, angulo) => { const s = Math.sin(angulo / 2); return [x * s, y * s, z * s, Math.cos(angulo / 2)]; };
  const compor = ([ax, ay, az, aw], [bx, by, bz, bw]) => [
    aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
    aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz,
  ];
  function entre(a, b, t) {
    let cos = a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3];
    const lado = cos < 0 ? -1 : 1; // sempre pelo caminho mais curto
    cos *= lado;
    let ka = 1 - t, kb = t;
    if (cos < 0.9995) { const o = Math.acos(cos), s = Math.sin(o); ka = Math.sin(ka * o) / s; kb = Math.sin(kb * o) / s; }
    const r = a.map((v, i) => v * ka + b[i] * kb * lado), n = Math.hypot(...r);
    return r.map(v => v / n);
  }
  const matriz = ([x, y, z, w]) => [
    1 - 2 * (y * y + z * z), 2 * (x * y + w * z), 2 * (x * z - w * y),
    2 * (x * y - w * z), 1 - 2 * (x * x + z * z), 2 * (y * z + w * x),
    2 * (x * z + w * y), 2 * (y * z - w * x), 1 - 2 * (x * x + y * y),
  ];
  const levar = (m, [x, y, z]) => [m[0] * x + m[3] * y + m[6] * z, m[1] * x + m[4] * y + m[7] * z, m[2] * x + m[5] * y + m[8] * z];
  const trazer = (m, [x, y, z]) => [m[0] * x + m[1] * y + m[2] * z, m[3] * x + m[4] * y + m[5] * z, m[6] * x + m[7] * y + m[8] * z];

  // ---- Sombreadores ----
  const COMUM = `#version 300 es
precision highp float;
uniform vec3 uTela;            // largura, altura e distância da câmera
uniform vec2 uPixels;          // o tamanho do desenho, que pode ser menor que o da tela
uniform ivec2 uTemas;          // de qual para qual: 0 pérola, 1 titânio, 2 vidro
uniform float uFrente, uTempo;
uniform vec3 uLuz;             // a luz principal
uniform vec2 uFoco;            // onde está o assunto
uniform float uVeu;            // quanto isto recua para a cor do fundo, quando outra placa está aberta
uniform mat3 uGiros[4]; uniform vec3 uLugares[4]; uniform vec4 uFormas[4]; uniform vec3 uCores[4];

vec3 linear(vec3 c) { return pow(max(c, 0.), vec3(2.2)); }
vec3 tela(vec3 c) { return pow(max(c, 0.), vec3(1. / 2.2)); }
float acaso(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float ruido(vec2 p) {
  vec2 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f);
  return mix(mix(acaso(i), acaso(i + vec2(1, 0)), f.x), mix(acaso(i + vec2(0, 1)), acaso(i + vec2(1, 1)), f.x), f.y);
}
float caixa(vec2 p, vec2 meia, float raio) { vec2 q = abs(p) - meia + raio; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - raio; }
// A troca de tema é uma faixa de luz que atravessa a tela na diagonal. Antes dela vale um material; depois, o outro.
float faixa(vec2 uv) { return uv.x * .72 + (1. - uv.y) * .28 - mix(-.2, 1.2, uFrente); }
vec3 um(int t) { return vec3(t == 0, t == 1, t == 2); }
vec3 pesos(vec2 uv) { return mix(um(uTemas.x), um(uTemas.y), 1. - smoothstep(-.13, .13, faixa(uv))); }
vec3 veu(vec3 w) { return mat3(vec3(.93, .938, .957), vec3(.106, .114, .133), vec3(.014, .027, .11)) * w; }
// Quanto a luz chega a P. Cada placa no caminho tapa um retângulo, mais borrado quanto mais longe ela está.
vec4 sombra(vec3 P, int eu, float macia) {
  vec3 L = normalize(uLuz - P), cor = vec3(0); float claro = 1.;
  for (int j = 0; j < 4; j++) { // sem desvios: assim compila mais rápido
    vec3 o = (P - uLugares[j]) * uGiros[j], d = L * uGiros[j];
    float s = -o.z / (abs(d.z) < .001 ? .001 : d.z), borrao = 5. + s * macia;
    float c = 1. - smoothstep(-borrao, borrao, caixa(o.xy + d.xy * s, uFormas[j].xy, uFormas[j].z));
    c *= (1. - smoothstep(500., 1500., s) * .6) * step(1., s) * step(.02, abs(d.z)) * float(j != eu);
    claro *= 1. - c; cor += uCores[j] * c;
  }
  return vec4(cor, claro);
}
`;

  const FUNDO_V = `#version 300 es
void main() { vec2 p = vec2(gl_VertexID == 1 ? 3. : -1., gl_VertexID == 2 ? 3. : -1.); gl_Position = vec4(p, 1, 1); }`; // no fundo de tudo

  // O fundo de cada tema, com as luzes em volta do assunto. O lado do texto fica quieto. É tudo macio, e por isso é
  // calculado num quarto da largura e da altura, com 10 bits por cor, e ampliado depois.
  const FUNDO_F = `${COMUM}
out vec4 saida;
float mancha(vec2 p, vec2 centro, vec2 raio) { float d = length((p - centro) / raio); return exp(-d * d * 2.2); }
void main() {
  vec2 uv = gl_FragCoord.xy / uPixels, p = (uv - .5) * uTela.xy;
  vec3 w = pesos(uv), cor = vec3(0);
  float M = max(uTela.x, uTela.y), t = uTempo * .15;
  vec2 a = uFoco + vec2(sin(t * 1.3) * .05, cos(t) * .06) * M, b = uFoco + vec2(cos(t * .9 + 1.) * .09 + .1, sin(t * 1.1) * .06 - .2) * M, c = uFoco + vec2(sin(t * .7 + 2.) * .08 - .1, cos(t * 1.2 + .6) * .05 + .2) * M;
  if (w.x > 0.) {
    vec3 k = vec3(.933, .941, .961);
    k = mix(k, vec3(1.), mancha(p, a, vec2(.3, .26) * M) * .75);
    k = mix(k, vec3(.957, .549, .024), mancha(p, b, vec2(.3, .22) * M) * .13);
    k = mix(k, vec3(1., .73, .03), mancha(p, c, vec2(.26, .2) * M) * .1);
    k -= .035 * smoothstep(.35, 1., length(uv - .5));
    cor += k * w.x;
  }
  if (w.y > 0.) {
    vec3 k = vec3(.114, .122, .141);
    k = mix(k, vec3(.545, .576, .631), mancha(p, a, vec2(.3, .25) * M) * .3);
    k = mix(k, vec3(.91, .365, .016), mancha(p, b, vec2(.28, .2) * M) * .15);
    k *= 1. - .3 * smoothstep(.4, 1.05, length(uv - .5));
    cor += k * w.y;
  }
  if (w.z > 0.) {
    vec3 k = vec3(.012, .027, .118);
    k = mix(k, vec3(.616, .008, .031), mancha(p, c, vec2(.32, .24) * M) * .8);
    k = mix(k, vec3(.863, .184, .008), mancha(p, a, vec2(.24, .2) * M) * .62);
    k = mix(k, vec3(.957, .44, .02), mancha(p, b, vec2(.17, .13) * M) * .42);
    cor += k * w.z;
  }
  // A sombra das placas na parede de trás. No vidro, a luz passa por elas e leva a cor.
  vec4 sb = sombra(vec3(p * (uTela.z + 240.) / uTela.z, -240.), -1, .42);
  cor *= 1. - (1. - sb.a) * (vec3(.11, .095, .06) * w.x + .42 * w.y + .3 * w.z);
  cor += tela(sb.rgb) * (w.z * .07 + w.x * .02);
  float linha = faixa(uv);
  cor += (exp(-abs(linha) * 26.) * .22 + exp(-abs(linha) * 7.) * .08) * vec3(1., .82, .6) * step(.001, uFrente) * step(uFrente, .999);
  saida = vec4(mix(cor, veu(w), uVeu), 1);
}`;

  // A segunda passada, no tamanho cheio: amplia o fundo e põe o que é fino, as estrelas e o grão.
  const FUNDO2_F = `${COMUM}
uniform sampler2D uFundo; out vec4 saida;
void main() {
  vec2 uv = gl_FragCoord.xy / uPixels, p = (uv - .5) * uTela.xy;
  vec3 cor = texture(uFundo, uv).rgb;
  float vidro = pesos(uv).z * (1. - uVeu);
  if (vidro > 0.) {
    vec2 g = p / 46., cel = floor(g); float s = acaso(cel); // uma estrela em cada oito casas
    vec2 onde = fract(g) - .2 - .6 * vec2(acaso(cel + 7.1), acaso(cel + 3.7));
    cor += vidro * vec3(1., .93, .84) * step(.875, s) * smoothstep(.034, .006, length(onde)) * (.35 + .4 * sin(uTempo * (.6 + s) + s * 90.)) * mix(.5, 1., smoothstep(-.4, -.12, (p.x - uFoco.x) / uTela.x)); // mais fracas atrás do texto
  }
  saida = vec4(cor + (acaso(gl_FragCoord.xy + fract(uTempo) * 61.) - .5) / 110., 1); // sem este grão, o degradê faz anéis
}`;

  const PLACA_V = `#version 300 es
precision highp float;
layout(location = 0) in vec4 aCanto;  // em que canto está e para que lado aponta
layout(location = 1) in vec3 aPerfil; // a curva da borda: seno, cosseno e de que lado
uniform vec3 uTela, uLugar; uniform mat3 uGiro; uniform vec4 uForma; uniform float uBisel;
out vec3 vP, vL; centroid out vec3 vN, vLN; // sem o "centroid", a curva da borda serrilha
void main() {
  vec2 xy = aCanto.xy * (uForma.xy - uForma.z) + aCanto.zw * (uForma.z - uBisel + uBisel * aPerfil.x);
  vL = vec3(xy, aPerfil.z * (uForma.w - uBisel) + uBisel * aPerfil.y);
  vLN = vec3(aCanto.zw * aPerfil.x, aPerfil.y);
  vP = uGiro * vL + uLugar; vN = uGiro * vLN;
  float w = (uTela.z - vP.z) / uTela.z; // vale 1 em z = 0
  gl_Position = vec4(vP.xy / (uTela.xy * .5), (w * 3.2 - 1.2) / 2.8, w);
}`;

  const PLACA_F = `${COMUM}
in vec3 vP, vL; centroid in vec3 vN, vLN; out vec4 saida;
uniform mat3 uGiro; uniform vec4 uForma, uCartao, uFone; uniform vec3 uTinta; uniform vec2 uFoto; uniform int uEu; uniform float uVerso;
uniform sampler2D uNivel, uApp, uCopia, uIcone;

// O estúdio em volta, que é o que o metal e o vidro refletem: teto claro, chão escuro e três janelas de luz.
vec3 estudio(vec3 d, vec3 w, float aspero) {
  float s = .05 + aspero * .5;
  vec3 teto = mat3(vec3(1.0, 1.0, 1.04), vec3(.62, .66, .74), vec3(.34, .3, .42)) * w, chao = mat3(vec3(.62, .64, .72), vec3(.07, .075, .09), vec3(.05, .03, .09)) * w;
  vec3 c = mix(chao, teto, smoothstep(-.7, .9, d.y));
  float alto = smoothstep(.62 + s, .62 - s, abs(d.x + .1)) * smoothstep(.3 - s, .3 + s, d.y) * smoothstep(1.02 + s, .9 - s, d.y);
  float esquerda = smoothstep(.13 + s, .13 - s * .6, abs(d.x + .78)) * smoothstep(1.1, .2, abs(d.y));
  float direita = smoothstep(.1 + s, .1 - s * .6, abs(d.x - .72)) * smoothstep(1., .1, abs(d.y + .1));
  c += alto * (mat3(vec3(1.1), vec3(1.5, 1.55, 1.7), vec3(1.2, 1.1, 1.15)) * w);
  c += esquerda * (mat3(vec3(.9), vec3(1.1, 1.25, 1.5), vec3(1.5, .5, .2)) * w);
  c += direita * (mat3(vec3(1.2, .95, .7), vec3(1.9, .9, .35), vec3(2., 1.2, .35)) * w);
  return c;
}

void main() {
  vec3 N = normalize(vN), V = normalize(vec3(0, 0, uTela.z) - vP), L = normalize(uLuz - vP);
  float chata = smoothstep(.9, .995, abs(vLN.z)); // face, e não borda
  vec3 cor0 = mix(uTinta, uCores[0], uFone.z * chata); // no notebook, as faces são de aço, e a cor do nível fica na borda
  // De leve abaulada: numa face reta de verdade, o reflexo seria uma cor só.
  N = normalize(N + uGiro * vec3(vL.xy / uForma.xy * .085 * chata, 0));
  vec2 uv = gl_FragCoord.xy / uPixels;
  vec3 w = pesos(uv), H = normalize(L + V), R = reflect(-V, N), cor = vec3(0);
  float NV = max(dot(N, V), 0.), NL = dot(N, L), NH = max(dot(N, H), 0.), rasante = pow(1. - NV, 4.);

  // Lido fora dos desvios: a GPU precisa dos vizinhos para escolher o tamanho da imagem.
  float d = caixa(vL.xy, uCartao.xy, uCartao.z), fio = max(fwidth(d), .001);
  float cima = step(.5, vLN.z), dentro = (1. - smoothstep(-fio, fio, d)) * uCartao.w * cima;
  // Embaixo do papel e da tela, que são opacos, não há por que calcular o metal ou o vidro. A tela acesa nem recebe sombra.
  bool exposta = dentro < .999;
  vec4 sb = exposta || uFone.x < .999 ? sombra(vP + N * 2., uEu, .2) : vec4(0, 0, 0, 1);
  float borda = -caixa(vL.xy, uForma.xy, uForma.z);
  float claro = mix(sb.a, 1., w.x * .5 + w.z * .4); // na pérola a luz se espalha, e no vidro ela passa: a sombra é mais leve
  vec2 qf = vL.xy / uFoto * .5 + .5, qa = vL.xy / uCartao.xy * .5 + .5, qi = uFone.w > .5 ? vec2(vL.x, -vL.y) / uForma.xy * .5 + .5 : vec2(-vL.x, vL.y) / (min(uForma.x, uForma.y * .72) * .62) * .5 + .5;
  vec3 foto = texture(uNivel, qf).rgb, app = texture(uApp, qa).rgb; vec4 icone = texture(uIcone, qi);
  float fino = fwidth(vL.y);

  if (exposta && w.x > .001) { // pérola: esmalte com um brilho que muda de cor conforme o ângulo
    float fase = (1. - NV) * 1.5 + ruido(vL.xy * .006 + float(uEu) * 3.) * .5 + dot(vL.xy, vec2(.0006, .0009));
    vec3 filme = .5 + .5 * cos(6.283 * (fase + vec3(0., .33, .67)));
    vec3 k = cor0 * (.42 + .62 * max(NL * .6 + .4, 0.) * mix(.72, 1., sb.a));
    k = mix(k, filme * (.5 + .6 * cor0) + .12, .055 + .42 * rasante + .14 * (1. - chata));
    k += (.05 + .5 * rasante) * estudio(R, vec3(1, 0, 0), .5) + pow(NH, 60.) * .3 * sb.a;
    cor += w.x * k;
  }
  if (exposta && w.y > .001) { // titânio: riscado num sentido só, e por isso o reflexo se estica no outro
    float risco = (ruido(vec2(vL.x * .0016 + float(uEu) * 5., vL.y * .95)) - .5) * (1. - smoothstep(.6, 1.5, fino)) + (ruido(vec2(vL.x * .0022 + 9., vL.y * .37)) - .5) * .5;
    vec3 T = uGiro * vec3(1, 0, 0), B = cross(N, T), Nr = normalize(N + B * risco * .1 * chata), Rr = reflect(-V, Nr);
    vec3 metal = mix(cor0, vec3(dot(cor0, vec3(.33))), .12);
    vec3 k = metal * (estudio(Rr, vec3(0, 1, 0), mix(.12, .62, chata)) * mix(1., .5, chata) + .2 * max(NL, 0.) + .1);
    // Uma fileira de janelas de luz atrás da câmera e outra no alto, ao fundo: uma pega a placa de frente, e a outra, a
    // deitada. Cada janela vira uma faixa atravessada no risco, e as faixas correm quando a peça gira.
    float estica = 0., mouse = uLuz.x - uFoco.x + uTela.x * .2;
    for (int j = 0; j < 2; j++) {
      vec3 onde = uLugares[uEu] + (j == 0 ? vec3(mouse, 520., 2600.) : vec3(mouse, 2300., -1250.)), Hj = normalize(normalize(onde - vP) + V);
      float ht = dot(Hj, T) + risco * .02, hb = dot(Hj, B) + risco * .12;
      vec4 longe = vec4(ht / .042, (abs(ht) - .26) / .055, (abs(ht) - .62) / .07, ht / .3);
      float faixas = dot(exp(-longe * longe), vec4(1., .8, .7, .22));
      estica += faixas * exp(-hb * hb / .2) * chata;
    }
    k *= 1. + risco * .26 * chata;
    k += mix(metal * 1.5, vec3(.9, .93, 1.), .13) * (estica * (.7 + risco * .5) + pow(NH, 90.) * (1. - chata) * 1.6) + metal * rasante * .3;
    cor += w.y * k * mix(.3, 1., sb.a);
  }
  if (exposta && w.z > .001) { // vidro: mostra, torto e tingido, o que já foi desenhado atrás
    vec3 Nv = normalize(N + uGiro * vec3(ruido(vL.xy * .02) - .5, ruido(vL.yx * .02 + 5.) - .5, 0) * .05);
    float grossa = mix(1., .26, chata);
    vec2 torto = -Nv.xy * vec2(uTela.y / uTela.x, 1.) * .085 * grossa;
    vec3 atras = linear(textureLod(uCopia, uv + torto, mix(.5, 2.1, chata)).rgb);
    vec3 tinta = mix(vec3(1), cor0 / max(max(cor0.r, cor0.g), cor0.b), .82);
    vec3 k = atras * tinta * 1.25 + cor0 * (.16 + .16 * max(NL, 0.)) * mix(.55, 1., sb.a);
    k += cor0 * (exp(-borda / (uForma.x * .035)) * .55 * chata + (1. - chata) * .55); // a luz presa na borda
    k += estudio(R, vec3(0, 0, 1), .08) * mix(cor0 + .15, vec3(1), chata * .7) * (.05 + .6 * rasante + .22 * (1. - chata)) + pow(NH, 220.) * 1.2 * sb.a;
    cor += w.z * k;
  }

  // O aro do celular: a face em volta da tela escurece, e só as bordas ficam com a cor dos níveis.
  cor = mix(cor, vec3(.004, .005, .009) + estudio(R, w, .3) * .02, uFone.x * cima * chata * (1. - .45 * w.z));
  if (cima > 0.) {
    cor *= 1. - .32 * uCartao.w * (1. - uFone.x) * exp(-max(d, 0.) / (uForma.x * .03)); // o papel assenta na placa
    vec3 papel = mix(vec3(.933, .945, .969), vec3(.992, .992, 1.), vL.y / uCartao.y * .5 + .5);
    vec2 fora = step(vec2(1), abs(qf * 2. - 1.));
    vec3 k = linear(mix(mix(foto, papel, max(fora.x, fora.y)), app, uFone.y));
    k *= mix(mix(.52, 1.02, clamp(NL * .75 + .42, 0., 1.)) * mix(.42, 1., claro), 1., uFone.x);
    k += estudio(R, w, .05) * (.012 + .35 * rasante) + exp(-abs(d + 1.5) / 1.2) * .05;
    cor = mix(cor, k, dentro);
  } else if (uVerso > 0.) {
    cor = mix(cor, linear(icone.rgb / max(icone.a, .001)) * (uFone.w > .5 ? .55 + .5 * estudio(R, w, .5) : .35 + .9 * estudio(R, w, .5)), icone.a * chata * uVerso);
  }
  float linha = faixa(uv);
  cor += exp(-abs(linha) * 20.) * .5 * vec3(1., .78, .5) * step(.001, uFrente) * step(uFrente, .999);
  saida = vec4(mix(tela(cor), veu(w), uVeu) + (acaso(gl_FragCoord.xy + 3.) - .5) / 160., 1);
}`;

  const FINAL_F = `#version 300 es
precision highp float;
uniform sampler2D uImagem; uniform vec2 uPixels; uniform float uRodape; out vec4 saida;
void main() {
  vec2 uv = gl_FragCoord.xy / uPixels;
  float a = mix(1., smoothstep(0., .24, uv.y), uRodape); // no fim, a cena se desfaz na página
  saida = vec4(texture(uImagem, uv).rgb * a, a);
}`;

  const hex = c => [1, 3, 5].map(i => (parseInt(c.slice(i, i + 2), 16) / 255) ** 2.2);

  class Cena {
    /** Lança um erro quando não há WebGL2: quem chama mostra a página parada. */
    constructor(canvas, cores) {
      const gl = canvas.getContext('webgl2', { alpha: true, antialias: false, depth: false, powerPreference: 'high-performance' });
      if (!gl) throw new Error('sem WebGL2');
      Object.assign(this, { gl, canvas, cores: cores.map(hex), escala: 1, niveis: [], apps: {} });
      this.aparte = gl.getExtension('KHR_parallel_shader_compile');
      this.programas = { fundo: this.#compilar(FUNDO_V, FUNDO_F), fundo2: this.#compilar(FUNDO_V, FUNDO2_F), placa: this.#compilar(PLACA_V, PLACA_F), final: this.#compilar(FUNDO_V, FINAL_F) };
      this.vazio = gl.createVertexArray();
      this.#malha();
      this.maximo = gl.getParameter(gl.MAX_SAMPLES);
      // Perguntado uma vez só: cada pergunta espera a placa de vídeo responder.
      this.nitidez = gl.getExtension('EXT_texture_filter_anisotropic');
      this.nitidezMaxima = this.nitidez ? Math.min(8, gl.getParameter(this.nitidez.MAX_TEXTURE_MAX_ANISOTROPY_EXT)) : 1;
      this.branca = this.#textura(new ImageData(new Uint8ClampedArray([245, 247, 252, 255]), 1, 1));
      this.apagada = this.#textura(new ImageData(new Uint8ClampedArray([11, 13, 20, 255]), 1, 1)); // a tela que ainda não chegou
      this.icone = this.branca;
      gl.enable(gl.CULL_FACE);
    }

    #compilar(v, f) {
      const { gl } = this, p = gl.createProgram();
      p.partes = [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]].map(([tipo, texto]) => {
        const s = gl.createShader(tipo);
        gl.shaderSource(s, texto); gl.compileShader(s); gl.attachShader(p, s);
        return s;
      });
      gl.linkProgram(p);
      return p;
    }
    /** Compilar leva mais de um segundo na primeira visita. A placa de vídeo faz isso à parte, e a página não trava. */
    async preparar() {
      const { gl, aparte } = this, todos = Object.entries(this.programas);
      while (aparte && !gl.isContextLost() && todos.some(([, p]) => !gl.getProgramParameter(p, aparte.COMPLETION_STATUS_KHR))) await new Promise(r => setTimeout(r, 16));
      for (const [nome, p] of todos) {
        if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(p.partes.map(s => gl.getShaderInfoLog(s)).join('') + gl.getProgramInfoLog(p));
        const u = {};
        for (let i = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i--;) {
          const { name } = gl.getActiveUniform(p, i);
          u[name.replace('[0]', '')] = gl.getUniformLocation(p, name);
        }
        this[nome] = { p, u };
      }
    }

    /** Uma placa de cantos redondos com a borda curva. O tamanho entra no sombreador, e por isso ela muda de forma sem refazer nada. */
    #malha() {
      const { gl } = this, dados = [], indices = [], curva = 5, canto = 10, volta = [];
      [[1, 1], [-1, 1], [-1, -1], [1, -1]].forEach(([x, y], q) => {
        for (let i = 0; i <= canto; i++) { const a = (q + i / canto) * Math.PI / 2; volta.push([x, y, Math.cos(a), Math.sin(a)]); }
      });
      const aneis = [];
      for (const lado of [1, -1]) for (let i = 0; i <= curva; i++) { const a = (lado > 0 ? i / curva : 1 + i / curva) * Math.PI / 2; aneis.push([Math.sin(a), Math.cos(a), lado]); }
      aneis.forEach(anel => volta.forEach(c => dados.push(...c, ...anel)));
      const n = volta.length, topo = dados.length / 7;
      for (let a = 0; a < aneis.length - 1; a++) for (let i = 0; i < n; i++) {
        const j = (i + 1) % n, [p, q, r, s] = [a * n + i, a * n + j, (a + 1) * n + i, (a + 1) * n + j];
        indices.push(p, r, q, q, r, s);
      }
      dados.push(0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, -1, -1);
      const fim = (aneis.length - 1) * n;
      for (let i = 0; i < n; i++) { const j = (i + 1) % n; indices.push(topo, i, j, topo + 1, fim + j, fim + i); }
      this.malha = gl.createVertexArray(); gl.bindVertexArray(this.malha);
      gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(dados), gl.STATIC_DRAW);
      gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 4, gl.FLOAT, false, 28, 0);
      gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 28, 16);
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(indices), gl.STATIC_DRAW);
      this.quantos = indices.length;
      gl.bindVertexArray(null);
    }

    #textura(imagem, virada = false) {
      const { gl } = this, t = gl.createTexture();
      gl.bindTexture(gl.TEXTURE_2D, t);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, !virada);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, imagem);
      gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
      gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
      for (const e of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, e, gl.CLAMP_TO_EDGE);
      if (this.nitidez) gl.texParameterf(gl.TEXTURE_2D, this.nitidez.TEXTURE_MAX_ANISOTROPY_EXT, this.nitidezMaxima);
      return t;
    }

    /** Baixa uma imagem e a deixa pronta na placa de vídeo. */
    async carregar(endereco, lado) {
      if (!lado && window.createImageBitmap) { // decodifica e vira a imagem fora da linha principal: a rolagem não sente
        const resposta = await fetch(endereco);
        if (!resposta.ok) throw new Error(`faltou ${endereco}`);
        const mapa = await createImageBitmap(await resposta.blob(), { imageOrientation: 'flipY', premultiplyAlpha: 'none' });
        const pronta = { t: this.#textura(mapa, true), forma: mapa.height / mapa.width };
        mapa.close();
        return pronta;
      }
      const img = new Image();
      if (lado) [img.width, img.height] = [lado, lado]; // um SVG não tem tamanho próprio
      img.src = endereco;
      await img.decode();
      return { t: this.#textura(img), forma: img.naturalHeight / img.naturalWidth };
    }
    /** O mesmo com um desenho feito aqui, num canvas. */
    pintar(desenho) { return { t: this.#textura(desenho), forma: desenho.height / desenho.width }; }
    soltar(imagem) { if (imagem?.t && imagem.t !== this.branca) this.gl.deleteTexture(imagem.t); }

    tamanho(largura, altura, densidade) {
      const { gl, canvas } = this;
      const [w, h] = [largura, altura].map(v => Math.max(2, Math.round(v * densidade * this.escala)));
      [this.largura, this.altura] = [largura, altura];
      this.amostras = Math.min(this.maximo, densidade * this.escala >= 1.9 ? 2 : 4);
      if (canvas.width === w && canvas.height === h && this.quadro) return;
      [canvas.width, canvas.height] = [w, h];
      for (const f of this.quadro ? [this.quadro, this.pronta.f, this.baixo.f, ...this.copias.map(a => a.f)] : []) gl.deleteFramebuffer(f);
      for (const r of this.restos ?? []) gl.deleteRenderbuffer(r);
      for (const t of this.quadro ? [this.pronta.t, this.baixo.t, ...this.copias.map(a => a.t)] : []) gl.deleteTexture(t);
      const cor = gl.createRenderbuffer(), fundura = gl.createRenderbuffer();
      this.restos = [cor, fundura];
      this.quadro = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, this.quadro);
      gl.bindRenderbuffer(gl.RENDERBUFFER, cor); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, this.amostras, gl.RGBA8, w, h);
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, cor);
      gl.bindRenderbuffer(gl.RENDERBUFFER, fundura); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, this.amostras, gl.DEPTH_COMPONENT16, w, h);
      gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, fundura);
      const alvo = (lw, lh, niveis, formato = gl.RGBA8) => {
        const t = gl.createTexture(), f = gl.createFramebuffer();
        gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, niveis, formato, lw, lh);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, niveis > 1 ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR);
        for (const e of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, e, gl.MIRRORED_REPEAT);
        gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
        return { t, f, w: lw, h: lh };
      };
      this.pronta = alvo(w, h, 1);
      this.baixo = alvo(Math.max(1, w >> 2), Math.max(1, h >> 2), 1, gl.RGB10_A2);
      const [cw, ch] = [w, h].map(v => Math.max(1, v >> 2));
      this.copias = [0, 1].map(() => alvo(cw, ch, Math.min(4, 1 + Math.floor(Math.log2(Math.max(cw, ch))))));
    }

    /** O retângulo que uma placa ocupa na tela, com a folga de quanto o vidro entorta o que mostra. */
    #area({ m, lugar, forma: [mw, mh, , me] }, distancia) {
      const folga = this.altura * 0.09, r = [Infinity, Infinity, -Infinity, -Infinity];
      for (const x of [-mw, mw]) for (const y of [-mh, mh]) for (const z of [-me, me]) {
        const [a, b, c] = levar(m, [x, y, z]), k = distancia / (distancia - c - lugar[2]), [px, py] = [(a + lugar[0]) * k, (b + lugar[1]) * k];
        r[0] = Math.min(r[0], px - folga); r[1] = Math.min(r[1], py - folga); r[2] = Math.max(r[2], px + folga); r[3] = Math.max(r[3], py + folga);
      }
      return r;
    }

    #resolver() {
      const { gl, canvas: { width: w, height: h } } = this;
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, this.quadro); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, this.pronta.f);
      gl.blitFramebuffer(0, 0, w, h, 0, 0, w, h, gl.COLOR_BUFFER_BIT, gl.NEAREST);
    }

    /**
     * placas: { lugar, q, forma: [meia largura, meia altura, raio, meia espessura], lado, fone, papel, nivel } e, no
     * notebook, { note, app, verso }: a imagem da tela e a do teclado. "veu" apaga o que não está em destaque.
     */
    desenhar({ placas, temas, frente, tempo, luz, foco, distancia, app, rodape, veu = 0 }) {
      const { gl, canvas: { width: w, height: h } } = this;
      if (gl.isContextLost()) return;
      const giros = new Float32Array(36), lugares = new Float32Array(12), formas = new Float32Array(16);
      placas.forEach((p, i) => { p.m = matriz(p.q); giros.set(p.m, i * 9); lugares.set(p.lugar, i * 3); formas.set(p.forma, i * 4); });
      const comum = ({ p, u }, lw = w, lh = h) => {
        gl.useProgram(p);
        gl.uniform3f(u.uTela, this.largura, this.altura, distancia); gl.uniform2f(u.uPixels, lw, lh);
        gl.uniform2i(u.uTemas, ...temas); gl.uniform1f(u.uFrente, frente); gl.uniform1f(u.uTempo, tempo);
        gl.uniform3f(u.uLuz, ...luz); gl.uniform2f(u.uFoco, ...foco);
        gl.uniformMatrix3fv(u.uGiros, false, giros); gl.uniform3fv(u.uLugares, lugares); gl.uniform4fv(u.uFormas, formas); gl.uniform3fv(u.uCores, this.cores.flat());
        return u;
      };
      const temVidro = temas.includes(2);
      const por = (i, t) => { gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, t); };
      const cobrir = u => { gl.uniform1f(u.uVeu, veu); gl.bindVertexArray(this.vazio); gl.drawArrays(gl.TRIANGLES, 0, 3); };
      const pintarFundo = (lw, lh) => { const u = comum(this.fundo2, lw, lh); por(0, this.baixo.t); gl.uniform1i(u.uFundo, 0); cobrir(u); };
      gl.disable(gl.DEPTH_TEST);
      gl.viewport(0, 0, this.baixo.w, this.baixo.h);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.baixo.f);
      cobrir(comum(this.fundo, this.baixo.w, this.baixo.h));
      gl.viewport(0, 0, w, h);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.quadro);
      gl.clear(gl.DEPTH_BUFFER_BIT);
      // O vidro mostra o que está atrás: fundo primeiro, e as placas de trás para a frente. Nos outros temas é ao contrário,
      // e o que fica escondido nem chega a ser calculado.
      if (temVidro) pintarFundo();
      const ordem = placas.map((p, i) => i).filter(i => !placas[i].fora).sort((a, b) => placas[a].lugar[2] - placas[b].lugar[2]);
      if (!temVidro) ordem.reverse();
      // Copiar a tela a cada placa era o que mais pesava no vidro. Em vez disso, a cena é desenhada também num tamanho 16
      // vezes menor, e é para ela que o vidro olha: ali tudo aparece borrado mesmo.
      let [vista, outra] = this.copias;
      const { w: cw, h: ch } = vista;
      if (temVidro) {
        gl.bindFramebuffer(gl.FRAMEBUFFER, vista.f); gl.viewport(0, 0, cw, ch);
        pintarFundo(cw, ch);
        por(2, vista.t); gl.generateMipmap(gl.TEXTURE_2D);
        gl.bindFramebuffer(gl.FRAMEBUFFER, this.quadro); gl.viewport(0, 0, w, h);
      }
      gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL);
      const u = comum(this.placa), areas = temVidro ? placas.map(p => this.#area(p, distancia)) : [];
      const encosta = (a, b) => a[0] < b[2] && a[2] > b[0] && a[1] < b[3] && a[3] > b[1];
      ['uNivel', 'uApp', 'uCopia', 'uIcone'].forEach((n, i) => gl.uniform1i(u[n], i));
      por(2, vista.t);
      gl.bindVertexArray(this.malha);
      ordem.forEach((i, vez) => {
        const p = placas[i], [mw, mh, raio] = p.forma, nivel = p.nivel;
        const forma = nivel?.forma ?? 0.5, aro = mw * 0.045, f = p.fone, note = p.note ?? 0, verso = p.verso ? note : i === 0 ? f : 0;
        // Só vai a imagem que a placa mostra agora. Ler as outras custa caro numa placa deitada, mesmo sem aparecer.
        por(0, (p.papel && f < 0.85 && nivel?.t) || this.branca);
        por(1, p.papel && f > 0.35 ? (p.app ?? this.apps[app])?.t ?? this.apagada : this.branca);
        por(3, (verso && (p.verso?.t ?? this.icone)) || this.branca);
        gl.uniform1f(u.uVeu, p.veu ?? 0);
        const cartao = [misturar(p.lado * 0.44, mw - aro, f), misturar(p.lado * (forma * 0.4 + 0.04), mh - aro, f), Math.max(3, misturar(p.lado * 0.047, raio - aro, f))];
        gl.uniform3f(u.uLugar, ...p.lugar); gl.uniformMatrix3fv(u.uGiro, false, p.m); gl.uniform4f(u.uForma, ...p.forma);
        gl.uniform1f(u.uBisel, Math.min(p.forma[3] * 0.62, raio * 0.5));
        gl.uniform4f(u.uCartao, ...cartao, p.papel); gl.uniform2f(u.uFoto, p.lado * 0.4, p.lado * forma * 0.4);
        gl.uniform4f(u.uFone, f, suave((f - 0.35) / 0.5), note, p.verso ? 1 : 0); gl.uniform1f(u.uVerso, verso);
        gl.uniform3f(u.uTinta, ...this.cores[i]); gl.uniform1i(u.uEu, i);
        gl.drawElements(gl.TRIANGLES, this.quantos, gl.UNSIGNED_SHORT, 0);
        // Só entra na cena pequena a placa que tem outra na frente.
        if (!temVidro || !ordem.slice(vez + 1).some(k => encosta(areas[i], areas[k]))) return;
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, vista.f); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, outra.f);
        gl.blitFramebuffer(0, 0, cw, ch, 0, 0, cw, ch, gl.COLOR_BUFFER_BIT, gl.NEAREST);
        gl.bindFramebuffer(gl.FRAMEBUFFER, outra.f); gl.viewport(0, 0, cw, ch); gl.uniform2f(u.uPixels, cw, ch);
        gl.drawElements(gl.TRIANGLES, this.quantos, gl.UNSIGNED_SHORT, 0);
        [vista, outra] = [outra, vista];
        por(2, vista.t); gl.generateMipmap(gl.TEXTURE_2D);
        gl.bindFramebuffer(gl.FRAMEBUFFER, this.quadro); gl.viewport(0, 0, w, h); gl.uniform2f(u.uPixels, w, h);
      });
      if (!temVidro) { gl.depthMask(false); pintarFundo(); gl.depthMask(true); }
      this.#resolver();
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.disable(gl.DEPTH_TEST);
      gl.useProgram(this.final.p);
      por(0, this.pronta.t); gl.uniform1i(this.final.u.uImagem, 0); gl.uniform2f(this.final.u.uPixels, w, h); gl.uniform1f(this.final.u.uRodape, rodape);
      gl.bindVertexArray(this.vazio); gl.drawArrays(gl.TRIANGLES, 0, 3);
    }

    /** A placa que está embaixo de um ponto da tela, e onde nela, de -1 a 1. */
    acertar(x, y, placas, distancia) {
      let melhor = null;
      placas.forEach((p, i) => {
        if (!p.m) return;
        const o = trazer(p.m, [-p.lugar[0], -p.lugar[1], distancia - p.lugar[2]]), d = trazer(p.m, [x, y, -distancia]);
        const s = ((d[2] < 0 ? 1 : -1) * p.forma[3] - o[2]) / d[2], u = (o[0] + d[0] * s) / p.forma[0], v = (o[1] + d[1] * s) / p.forma[1];
        if (s > 0 && Math.abs(u) < 1 && Math.abs(v) < 1 && (!melhor || s < melhor.s)) melhor = { i, s, u, v };
      });
      return melhor;
    }
  }
  Object.assign(Cena, { limitar, misturar, suave, giro, compor, entre, matriz, levar });
  return Cena;
})();

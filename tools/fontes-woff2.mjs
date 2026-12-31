// Faz as versões .woff2 das fontes do site a partir das .ttf que estão em site/letras. O desenho das letras não muda, só a
// embalagem: o arquivo fica bem menor para baixar. Rode de novo sempre que trocar uma .ttf:
//
//   node tools/fontes-woff2.mjs
//
// É a forma mais simples que o formato aceita (https://www.w3.org/TR/WOFF2/): as tabelas vão como estão, sem a
// transformação dos contornos, comprimidas juntas com o Brotli que já vem no Node.
import { readdirSync, readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { brotliCompressSync, constants } from 'node:zlib';

const pasta = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'site', 'letras');
const CONHECIDAS = 'cmap head hhea hmtx maxp name OS/2 post cvt_ fpgm glyf loca prep CFF_ VORG EBDT EBLC gasp hdmx kern LTSH PCLT VDMX vhea vmtx BASE GDEF GPOS GSUB EBSC JSTF MATH CBDT CBLC COLR CPAL SVG_ sbix acnt avar bdat bloc bsln cvar fdsc feat fmtx fvar gvar hsty just lcar mort morx opbd prop trak Zapf Silf Glat Gloc Feat Sill'
  .split(' ').map(n => n.replace('_', ' '));

/** Um número em grupos de 7 bits, do jeito que o formato pede. */
function base128(n) {
  const partes = [n & 127];
  while ((n = Math.floor(n / 128))) partes.unshift((n & 127) | 128);
  return Buffer.from(partes);
}

function converter(ttf) {
  const quantas = ttf.readUInt16BE(4);
  const tabelas = Array.from({ length: quantas }, (_, i) => {
    const em = 12 + i * 16, inicio = ttf.readUInt32BE(em + 8);
    return { nome: ttf.toString('latin1', em, em + 4), dados: ttf.subarray(inicio, inicio + ttf.readUInt32BE(em + 12)) };
  }).filter(t => t.nome !== 'DSIG'); // a assinatura não vale mais num arquivo reembalado
  // A tabela "loca" vem logo depois da "glyf".
  const loca = tabelas.splice(tabelas.findIndex(t => t.nome === 'loca'), 1)[0];
  tabelas.splice(tabelas.findIndex(t => t.nome === 'glyf') + 1, 0, loca);

  const lista = Buffer.concat(tabelas.map(({ nome, dados }) => {
    const i = CONHECIDAS.indexOf(nome), crua = nome === 'glyf' || nome === 'loca' ? 3 << 6 : 0; // 3: sem transformação
    return Buffer.concat([Buffer.from([(i < 0 ? 63 : i) | crua]), i < 0 ? Buffer.from(nome, 'latin1') : Buffer.alloc(0), base128(dados.length)]);
  }));
  const dados = Buffer.concat(tabelas.map(t => t.dados));
  const comprimido = brotliCompressSync(dados, { params: { [constants.BROTLI_PARAM_MODE]: constants.BROTLI_MODE_FONT, [constants.BROTLI_PARAM_QUALITY]: 11, [constants.BROTLI_PARAM_LGWIN]: 24, [constants.BROTLI_PARAM_SIZE_HINT]: dados.length } });
  const cabeca = Buffer.alloc(48), total = Math.ceil((48 + lista.length + comprimido.length) / 4) * 4;
  cabeca.write('wOF2', 0, 'latin1');
  ttf.copy(cabeca, 4, 0, 4);
  cabeca.writeUInt32BE(total, 8);
  cabeca.writeUInt16BE(tabelas.length, 12);
  cabeca.writeUInt32BE(12 + 16 * tabelas.length + tabelas.reduce((s, t) => s + Math.ceil(t.dados.length / 4) * 4, 0), 16);
  cabeca.writeUInt32BE(comprimido.length, 20);
  cabeca.writeUInt16BE(1, 24);
  return Buffer.concat([cabeca, lista, comprimido], total);
}

for (const nome of readdirSync(pasta).filter(n => n.endsWith('.ttf'))) {
  const ttf = readFileSync(path.join(pasta, nome)), woff2 = converter(ttf);
  writeFileSync(path.join(pasta, nome.replace('.ttf', '.woff2')), woff2);
  console.log(`${nome.replace('.ttf', '')}: ${Math.round(ttf.length / 1024)} KB → ${Math.round(woff2.length / 1024)} KB`);
}

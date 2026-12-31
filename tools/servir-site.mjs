// Mostra a página do app (pasta "site") no computador. Aberta direto pelo arquivo, ela cai na versão parada: o navegador
// não deixa o WebGL usar imagens de um endereço file://.
//
//   node tools/servir-site.mjs          http://localhost:4173
//
// No Chrome do emulador do Android, o endereço é http://10.0.2.2:4173. Esta pasta não é publicada.
import http from 'node:http';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const site = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'site');
const tipos = { '.html': 'text/html; charset=utf-8', '.css': 'text/css; charset=utf-8', '.js': 'text/javascript; charset=utf-8', '.svg': 'image/svg+xml', '.jpg': 'image/jpeg', '.webp': 'image/webp', '.ttf': 'font/ttf', '.woff2': 'font/woff2' };
const porta = Number(process.env.PORT) || 4173;

http.createServer(async (pedido, resposta) => {
  try {
    let nome = decodeURIComponent(new URL(pedido.url, 'http://localhost').pathname);
    if (nome.endsWith('/')) nome += 'index.html';
    const arquivo = path.join(site, nome), tipo = tipos[path.extname(arquivo)];
    if (!arquivo.startsWith(site + path.sep) || !tipo) throw new Error('fora do site');
    const dados = await readFile(arquivo);
    resposta.writeHead(200, { 'content-type': tipo, 'cache-control': 'no-store' });
    resposta.end(dados);
  } catch {
    resposta.writeHead(404).end('Não encontrado');
  }
}).listen(porta, '127.0.0.1', () => console.log(`Página do app em http://localhost:${porta}`));

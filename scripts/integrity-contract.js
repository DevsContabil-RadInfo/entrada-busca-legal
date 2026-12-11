#!/usr/bin/env node
/**
 * Gera integrity.json do pacote estatico EntradaBuscaLegal.
 * Contrato espelhado em Rules/uRadBuscaLegalIntegrity.pas (Delphi):
 *   - lista recursiva de TODOS os arquivos da pasta, exceto integrity.json na raiz
 *   - path relativo com '/' como separador
 *   - ordenacao ordinal (UTF-16), igual ao CompareStr do Delphi
 *   - HMAC-SHA256, chave = segredo em UTF-8
 *   - para cada arquivo: update(path + "\n" em UTF-8) e depois update(bytes do arquivo)
 *   - hash em hex minusculo
 *
 * Uso (no postbuild do projeto Next, apos "next build" com output: 'export'):
 *   node integrity-contract.js out 1.0
 *     out : pasta do export estatico
 *     1.0 : versao publicada (compare com /versao/buscalegal da API de versao)
 *
 * Segredo: variavel BUSCALEGAL_INTEGRITY_SECRET. Deve ser igual ao do host Delphi
 * (C_INTEGRITY_SECRET_BUSCALEGAL em uRadBuscaLegalIntegrity.pas ou o arquivo
 * C:\RAD\WebFiscal\.integrity-secret-entradabuscalegal).
 */
const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const MANIFESTO = 'integrity.json';
const secret = process.env.BUSCALEGAL_INTEGRITY_SECRET || 'teste-secret';
const dir = path.resolve(process.argv[2] || 'out');
const version = process.argv[3] || '1.0';

function listar(base, atual = base) {
  const out = [];
  for (const e of fs.readdirSync(atual, { withFileTypes: true })) {
    const full = path.join(atual, e.name);
    if (e.isDirectory()) out.push(...listar(base, full));
    else out.push(path.relative(base, full).split(path.sep).join('/'));
  }
  return out;
}

function gerar(pasta) {
  const arquivos = listar(pasta)
    .filter((rel) => rel !== MANIFESTO)
    .sort((a, b) => (a < b ? -1 : a > b ? 1 : 0));
  const hmac = crypto.createHmac('sha256', Buffer.from(secret, 'utf8'));
  for (const rel of arquivos) {
    hmac.update(Buffer.from(rel + '\n', 'utf8'));
    hmac.update(fs.readFileSync(path.join(pasta, ...rel.split('/'))));
  }
  return { hash: hmac.digest('hex'), fileCount: arquivos.length };
}

const { hash, fileCount } = gerar(dir);
const manifesto = {
  version,
  algorithm: 'HMAC-SHA256',
  hash,
  fileCount,
  generatedAt: new Date().toISOString(),
};
fs.writeFileSync(path.join(dir, MANIFESTO), JSON.stringify(manifesto, null, 2) + '\n');
console.log(`integrity.json gerado em ${dir}: ${fileCount} arquivos, hash ${hash}`);

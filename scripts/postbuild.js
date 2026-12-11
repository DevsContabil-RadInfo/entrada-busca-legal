/** Gera out/integrity.json com a versao do package.json (contrato HMAC igual ao host Delphi). */
const { spawnSync } = require('child_process');
const path = require('path');
const fs = require('fs');
const pkg = require('../package.json');

// Carrega BUSCALEGAL_INTEGRITY_SECRET do .env (se nao vier do ambiente).
const envFile = path.join(__dirname, '..', '.env');
if (fs.existsSync(envFile)) {
  for (const l of fs.readFileSync(envFile, 'utf8').split(/\r?\n/)) {
    const m = /^\s*([A-Z0-9_]+)\s*=\s*(.*)\s*$/.exec(l);
    if (m && !l.trim().startsWith('#') && process.env[m[1]] === undefined) process.env[m[1]] = m[2].replace(/^["']|["']$/g, '');
  }
}

const root = path.join(__dirname, '..');
const r = spawnSync(process.execPath, [path.join(__dirname, 'integrity-contract.js'), path.join(root, 'out'), pkg.version], {
  stdio: 'inherit',
  cwd: root,
});
process.exit(r.status ?? 1);

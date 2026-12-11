/** next build com a ponte simulada DESLIGADA (producao fala so com o host Delphi), depois gera integrity.json. */
const { spawnSync } = require('child_process');
const path = require('path');

const root = path.join(__dirname, '..');
const env = { ...process.env, NEXT_PUBLIC_BRIDGE_MOCK: '0' };
const npx = process.platform === 'win32' ? 'npx.cmd' : 'npx';
let r = spawnSync(npx, ['next', 'build'], { cwd: root, stdio: 'inherit', env, shell: true });
if (r.status !== 0) process.exit(r.status ?? 1);
r = spawnSync(process.execPath, [path.join(__dirname, 'postbuild.js')], { cwd: root, stdio: 'inherit', env });
process.exit(r.status ?? 1);

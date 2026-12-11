/**
 * Gera dist/EntradaBuscaLegal_v<versao>.zip a partir de out/ (index.html na raiz, entradas com '/').
 * Antes: npm run build (gera out/ e out/integrity.json). Verifica a versao do integrity.json.
 */
const fs = require('fs');
const path = require('path');
const AdmZip = require('adm-zip');

const root = path.join(__dirname, '..');
const out = path.join(root, 'out');
const manifesto = path.join(out, 'integrity.json');
if (!fs.existsSync(manifesto) || !fs.existsSync(path.join(out, 'index.html'))) {
  console.error('out/ incompleto: rode "npm run build" antes.');
  process.exit(1);
}
const versao = JSON.parse(fs.readFileSync(manifesto, 'utf8')).version;
const pkgVersao = require('../package.json').version;
if (versao !== pkgVersao) {
  console.error(`integrity.json (${versao}) difere do package.json (${pkgVersao}): rebuild.`);
  process.exit(1);
}
const [maj, min] = versao.split('.');
const zip = new AdmZip();
zip.addLocalFolder(out);
const destDir = path.join(root, 'dist');
fs.mkdirSync(destDir, { recursive: true });
const arq = path.join(destDir, `EntradaBuscaLegal_v${maj}.${min}.zip`);
zip.writeZip(arq);
console.log(`Pacote gerado: ${arq} (${zip.getEntries().length} entradas)`);

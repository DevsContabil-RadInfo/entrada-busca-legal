# EntradaBuscaLegal (Next.js)

UI da validação fiscal de itens da nota de entrada (Busca.Legal). Hospedada pelo `RADBUSCALEGAL.exe` (Delphi/WebView2)
em `https://buscalegal.app/`. **Regra de negócio, SQL, chave de API e chamadas à Busca.Legal ficam no Delphi**; aqui só UI.
Contrato da ponte: `RadBuscaLegal/docs/CONTRATO_BRIDGE.md` (seção 3.1) e `src/lib/bridge/contrato.ts`.

O projeto WPF/.NET anterior está em `_old_dotnet/` (referência; será removido no cutover).

## Desenvolvimento
```
cp .env.example .env     # NEXT_PUBLIC_BRIDGE_MOCK=1 usa a ponte simulada no navegador
npm run dev              # http://localhost:3000/busca-legal/  (aceita ?codloja=1&numeronota=10)
npm test                 # vitest (parser, situação, mock da ponte)
```
Com o host real: `RADBUSCALEGAL.exe --dev` abre `http://localhost:3000` (sem CDN e sem integridade).

## Release
1. Subir a versão em `package.json` (`MAJOR.MINOR.PATCH`; o zip usa `vMAJOR.MINOR`).
2. `BUSCALEGAL_INTEGRITY_SECRET` no `.env` (ou ambiente) **igual** ao do host Delphi
   (`C_INTEGRITY_SECRET_BUSCALEGAL` em `uRadBuscaLegalIntegrity.pas` ou arquivo `C:\RAD\WebFiscal\.integrity-secret-entradabuscalegal`).
   O padrão de dev (`teste-secret`) **deve ser trocado antes de produção** nos dois lados.
3. `npm run release` → `out/` (com `integrity.json`) e `dist/EntradaBuscaLegal_vX.Y.zip` (index.html na raiz).
4. Copiar o zip para `C:\inetpub\wwwroot\cdn\fiscal\buscalegalweb\` e atualizar `BuscaLegalWeb.json` da API de versionamento
   (`/versao/buscalegal`, app `fiscal-buscalegalweb`).

/**
 * Paridade com o parser C# do WPF: *.expected.json foi gerado por BuscaLegalRespostaParser.Extrair
 * (projeto _old_dotnet) para os mesmos *.input.json. Regerar so se o parser mudar.
 */
import fs from "node:fs";
import path from "node:path";
import { describe, expect, it } from "vitest";
import { extrairDetalhes } from "../detalhes";

const dir = __dirname;
const casos = fs.readdirSync(dir).filter((f) => f.endsWith(".input.json"));

describe("paridade parser TS x C#", () => {
  it("ha casos", () => expect(casos.length).toBeGreaterThan(0));
  for (const f of casos) {
    it(f.replace(".input.json", ""), () => {
      const entrada = JSON.parse(fs.readFileSync(path.join(dir, f), "utf8"));
      const esperado = JSON.parse(fs.readFileSync(path.join(dir, f.replace(".input", ".expected")), "utf8"));
      expect(extrairDetalhes(entrada.retorno, entrada.item)).toEqual(esperado);
    });
  }
});

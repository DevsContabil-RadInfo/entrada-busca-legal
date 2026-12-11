import { describe, expect, it } from "vitest";
import { extrairCodigoClassTrib, extrairDetalhes, regrasDoRetorno, texto } from "./detalhes";

const item = { ncm: "2202.10.00", barra1: "789", origem: "" };
const retorno = {
  data: {
    creditos_consumidos: 1,
    regra_atual: {
      NCM: "22021000",
      EAN: "7891",
      icms: { cfop_entrada: "1102", aliquota: "18", cest: "0300100", hash_retorno: "xx", vazio: "", sub: { a: 1 } },
      credito_icms: { cst_entrada: "00", indicador_credito: "1" },
    },
    regra_reforma: {
      mensagem: "ok",
      CBS: { cClassTrib: "000001 - Alíquota padrão", cst: "000", pCBS: "0.9", gDeson: { cClassTrib: "x", pRedAliq: "10" } },
      IBSUF: { cClassTrib: "200003", pIBSUF: 0.1 },
    },
  },
};

describe("detalhes", () => {
  it("texto tolerante", () => {
    expect(texto(null)).toBe("");
    expect(texto(5)).toBe("5");
    expect(texto(["a", "", "b"])).toBe("a, b");
    expect(texto({ a: 1 })).toBe("");
  });
  it("classtrib", () => {
    expect(extrairCodigoClassTrib("000001 - X")).toBe("000001");
    expect(extrairCodigoClassTrib("3")).toBe("000003");
    expect(extrairCodigoClassTrib(" ")).toBe("");
  });
  it("regras na raiz ou em data", () => {
    expect(regrasDoRetorno({ regra_atual: { a: 1 } }).atual).toEqual({ a: 1 });
    expect(regrasDoRetorno(null).atual).toBeNull();
  });
  it("organiza grupos e resumo", () => {
    const d = extrairDetalhes(retorno, item);
    expect(d.icms[0].titulo).toBe("ICMS");
    expect(d.icms[0].campos.map((c) => c.titulo)).toEqual(["CFOP entrada", "Alíquota (%)", "CEST"]);
    expect(d.icms[0].campos[1].valor).toBe("18,00");
    expect(d.icms[1].campos[1].valor).toBe("1 — Com crédito");
    expect(d.cClassTrib).toBe("200003"); // IBSUF tem prioridade sobre CBS
    expect(d.reforma.map((g) => g.titulo)).toEqual(["IBS — UF · 200003", "CBS · 000001", "CBS · Desoneração (gDeson)"]);
    expect(d.mensagemReforma).toBe("ok");
    expect(d.resumo.find((c) => c.titulo === "CFOP entrada")?.valor).toBe("1102");
    expect(d.ncmDivergente).toBe(false);
  });
  it("NCM divergente gera alerta", () => {
    const d = extrairDetalhes(retorno, { ...item, ncm: "11111111" });
    expect(d.ncmDivergente).toBe(true);
    expect(d.produtoNcm[0].campos[1].alerta).toBe(true);
    expect(d.produtoNcm[0].campos[4].valor).toBe("0");
  });
  it("sem regras: tudo vazio", () => {
    const d = extrairDetalhes({ mensagem: "x" }, item);
    expect(d.icms).toEqual([]);
    expect(d.reforma).toEqual([]);
  });
});

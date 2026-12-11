import { describe, expect, it } from "vitest";
import type { ItemNota, ResultadoItem } from "@/lib/bridge";
import { resumir, situacaoDoItem } from "./situacao";

const res = (o: Partial<ResultadoItem>): ResultadoItem => ({
  numeroItem: "1", registroId: 1, dataEnvio: null, ambiente: 2, enviado: true, sucesso: true, httpStatus: 200, erro: null,
  creditos: 1, duracaoMs: 1, validado: false, request: null, retorno: null, comparativo: [], totalDivergencias: 0, ...o,
});
const it1 = (n: string) => ({ numeroItem: n }) as ItemNota;

describe("situacao", () => {
  it("classifica", () => {
    expect(situacaoDoItem(undefined, false)).toBe("pendente");
    expect(situacaoDoItem(undefined, true)).toBe("consultando");
    expect(situacaoDoItem(res({ sucesso: false }), false)).toBe("erro");
    expect(situacaoDoItem(res({ totalDivergencias: 2 }), false)).toBe("divergente");
    expect(situacaoDoItem(res({}), false)).toBe("ok");
  });
  it("resume", () => {
    const r = resumir([it1("1"), it1("2"), it1("3")], { "1": res({ validado: true }), "2": res({ sucesso: false }), "3": res({ numeroItem: "3", totalDivergencias: 1 }) });
    expect(r).toEqual({ total: 3, validados: 1, erros: 1, divergentes: 1 });
  });
});

import { describe, expect, it } from "vitest";
import type { BuscaLegalEvento, Parametros } from "./contrato";
import { mockAssinar, mockEnviar } from "./mock";

const par: Parametros = { ufOrigem: "SP", ufDestino: "MG", entradaSaida: 1, natOp: "121", remetente: "2", destinatario: "140", finalidade: "202" };

describe("mock da ponte", () => {
  it("fluxo consultar: eventos de progresso e concluido", async () => {
    const eventos: BuscaLegalEvento[] = [];
    const off = mockAssinar((e) => eventos.push(e));
    const { nota, itens } = await mockEnviar("buscalegal.nota.carregar", { codLoja: 1, numero: "10" });
    const { jobId } = await mockEnviar("buscalegal.consultar", { codLoja: 1, codEntrada: nota.codEntrada, parametros: par });
    await expect(mockEnviar("buscalegal.consultar", { codLoja: 1, codEntrada: "1", parametros: par })).rejects.toMatchObject({ code: "JOB_EM_ANDAMENTO" });
    await new Promise((r) => setTimeout(r, itens.length * 500 + 400));
    off();
    expect(eventos.filter((e) => e.event === "buscalegal.progresso")).toHaveLength(itens.length);
    const fim = eventos.at(-1);
    expect(fim?.event).toBe("buscalegal.concluido");
    expect(fim && fim.jobId).toBe(jobId);
  }, 10000);
  it("valida parametros", async () => {
    await expect(mockEnviar("buscalegal.consultar", { codLoja: 1, codEntrada: "1", parametros: { ...par, ufOrigem: "" } })).rejects.toMatchObject({ code: "PARAMETROS_INVALIDOS", detalhes: ["UF origem"] });
  });
});

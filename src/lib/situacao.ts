import type { ItemNota, ResultadoItem } from "@/lib/bridge";

export type SituacaoItem = "pendente" | "consultando" | "ok" | "divergente" | "erro";

export function situacaoDoItem(aResultado: ResultadoItem | undefined, aConsultando: boolean): SituacaoItem {
  if (aConsultando) return "consultando";
  if (!aResultado) return "pendente";
  if (!aResultado.sucesso) return "erro";
  return aResultado.totalDivergencias > 0 ? "divergente" : "ok";
}

export const ROTULO_SITUACAO: Record<SituacaoItem, string> = {
  pendente: "Pendente",
  consultando: "Consultando…",
  ok: "Conforme",
  divergente: "Divergente",
  erro: "Erro",
};

/** Itens sem NCM nao saem para a Busca.Legal. */
export const itemSemNcm = (aItem: ItemNota): boolean => aItem.ncm.replace(/\D/g, "").length === 0;

export interface ResumoTela {
  total: number;
  validados: number;
  erros: number;
  divergentes: number;
}

export function resumir(aItens: ItemNota[], aResultados: Record<string, ResultadoItem>): ResumoTela {
  let validados = 0, erros = 0, divergentes = 0;
  for (const i of aItens) {
    const r = aResultados[i.numeroItem];
    if (!r) continue;
    if (r.validado) validados++;
    if (!r.sucesso) erros++;
    else if (r.totalDivergencias > 0) divergentes++;
  }
  return { total: aItens.length, validados, erros, divergentes };
}

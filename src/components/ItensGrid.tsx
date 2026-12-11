"use client";
import { ChevronDown, ChevronUp } from "lucide-react";
import clsx from "clsx";
import type { ValidacaoFiscalCtl } from "@/hooks/useValidacaoFiscal";
import { ROTULO_SITUACAO, situacaoDoItem, type SituacaoItem } from "@/lib/situacao";
import { Botao, Chip } from "./ui";

const TOM: Record<SituacaoItem, "ok" | "aviso" | "erro" | "info" | "neutro"> = {
  pendente: "neutro", consultando: "info", ok: "ok", divergente: "aviso", erro: "erro",
};

export function ItensGrid({ ctl }: { ctl: ValidacaoFiscalCtl }) {
  const { itens, resultados, consultando, selecionado, resumo } = ctl;
  const pct = resumo.total === 0 ? 0 : (100 * resumo.validados) / resumo.total;

  return (
    <section className="flex min-h-0 flex-col rounded-xl border border-slate-200 bg-white">
      <div className="flex items-center justify-between gap-2 border-b border-slate-200 px-4 py-2.5">
        <div className="flex items-center gap-2">
          <h2 className="text-sm font-semibold text-slate-900">Itens da nota</h2>
          <Chip tom="neutro">{itens.length}</Chip>
        </div>
        <div className="flex items-center gap-2">
          {resumo.total > 0 && (
            <div className="flex items-center gap-2 text-xs text-slate-600">
              <div className="h-1.5 w-24 overflow-hidden rounded-full bg-slate-200" aria-hidden>
                <div className="h-full bg-emerald-500" style={{ width: `${pct}%` }} />
              </div>
              {resumo.validados} de {resumo.total} itens validados
            </div>
          )}
          <Botao aria-label="Item anterior" title="Item anterior" disabled={itens.length === 0} onClick={() => ctl.navegar(-1)}><ChevronUp className="h-4 w-4" /></Botao>
          <Botao aria-label="Próximo item" title="Próximo item" disabled={itens.length === 0} onClick={() => ctl.navegar(1)}><ChevronDown className="h-4 w-4" /></Botao>
        </div>
      </div>

      <div className="min-h-0 flex-1 overflow-auto">
        {itens.length === 0 ? (
          <p className="p-6 text-slate-500">Carregue uma nota de entrada para ver os itens.</p>
        ) : (
          <table className="w-full border-collapse text-left text-[12px]">
            <thead className="sticky top-0 bg-slate-50 text-[11px] font-semibold text-slate-500 uppercase">
              <tr>
                {["Item", "CodProd", "Barra1", "Descrição", "NCM", "Situação", "Div.", "OK"].map((h) => (
                  <th key={h} className="border-b border-slate-200 px-2 py-2">{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {itens.map((i) => {
                const r = resultados[i.numeroItem];
                const sit = situacaoDoItem(r, consultando.has(i.numeroItem));
                return (
                  <tr
                    key={i.numeroItem}
                    aria-selected={i.numeroItem === selecionado}
                    onClick={() => ctl.setSelecionado(i.numeroItem)}
                    className={clsx("cursor-pointer border-b border-slate-100 hover:bg-primary-light/60", i.numeroItem === selecionado && "bg-primary-light")}
                  >
                    <td className="px-2 py-1.5 font-semibold">{i.numeroItem}</td>
                    <td className="px-2 py-1.5">{i.codProd}</td>
                    <td className="px-2 py-1.5">{i.barra1}</td>
                    <td className="max-w-56 truncate px-2 py-1.5" title={i.descricao}>{i.descricao}</td>
                    <td className={clsx("px-2 py-1.5", !i.ncm && "text-red-600")}>{i.ncm || "sem NCM"}</td>
                    <td className="px-2 py-1.5"><Chip tom={TOM[sit]}>{ROTULO_SITUACAO[sit]}</Chip></td>
                    <td className="px-2 py-1.5">{r?.sucesso && r.totalDivergencias > 0 ? r.totalDivergencias : ""}</td>
                    <td className="px-2 py-1.5">{r?.validado ? "✓" : ""}</td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </div>
    </section>
  );
}

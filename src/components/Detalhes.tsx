"use client";
import clsx from "clsx";
import { Check } from "lucide-react";
import { useMemo, useState } from "react";
import type { ValidacaoFiscalCtl } from "@/hooks/useValidacaoFiscal";
import { extrairDetalhes, type CampoDetalhe, type GrupoCampos } from "@/lib/detalhes";
import { rotuloOrigem } from "@/lib/lookups";
import { Botao, Chip } from "./ui";

type Aba = "resumo" | "comparativo" | "icms" | "ipi" | "pisCofins" | "reforma" | "produtoNcm" | "json";
const ABAS: { id: Aba; rotulo: string }[] = [
  { id: "resumo", rotulo: "Resumo" }, { id: "comparativo", rotulo: "Comparativo RAD × API" }, { id: "icms", rotulo: "ICMS" },
  { id: "ipi", rotulo: "IPI" }, { id: "pisCofins", rotulo: "PIS/COFINS" }, { id: "reforma", rotulo: "Reforma (IBS/CBS)" },
  { id: "produtoNcm", rotulo: "Produto/NCM" }, { id: "json", rotulo: "JSON" },
];

function Cartao({ c }: { c: CampoDetalhe }) {
  return (
    <div className={clsx("rounded-lg border p-2", c.largo ? "col-span-2 w-full" : "", c.alerta ? "border-amber-200 bg-amber-50" : "border-slate-200 bg-slate-50")}>
      <p className="text-[10px] font-semibold tracking-wide text-slate-500 uppercase">{c.titulo}</p>
      <p className={clsx("break-words", c.largo ? "text-xs text-slate-700" : "text-[13px] font-semibold", !c.valor && "font-normal text-slate-400", c.alerta && "text-amber-800")}>{c.valor || "—"}</p>
    </div>
  );
}

function Grupos({ grupos, vazio }: { grupos: GrupoCampos[]; vazio: string }) {
  if (grupos.length === 0) return <p className="p-4 text-slate-500">{vazio}</p>;
  return (
    <div className="space-y-3 p-4">
      {grupos.map((g) => (
        <div key={g.titulo}>
          <p className="mb-1.5 text-[11px] font-bold tracking-wide text-slate-500 uppercase">{g.titulo}</p>
          <div className="grid grid-cols-[repeat(auto-fill,minmax(170px,1fr))] gap-2">{g.campos.map((c) => <Cartao key={c.titulo} c={c} />)}</div>
        </div>
      ))}
    </div>
  );
}

export function Detalhes({ ctl }: { ctl: ValidacaoFiscalCtl }) {
  const [aba, setAba] = useState<Aba>("resumo");
  const item = ctl.itemSelecionado;
  const r = item ? ctl.resultados[item.numeroItem] : undefined;
  const det = useMemo(
    () => (item && r?.retorno ? extrairDetalhes(r.retorno, { ncm: item.ncm, barra1: item.barra1, origem: item.origem }) : null),
    [item, r],
  );

  if (!item) {
    return <section className="rounded-xl border border-slate-200 bg-white p-6 text-slate-500">Selecione um item para ver os detalhes.</section>;
  }
  const semResposta = !r ? "Item ainda não consultado. Clique em Validar na Busca.Legal." : null;

  return (
    <section className="flex min-h-0 flex-col rounded-xl border border-slate-200 bg-white">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-200 px-4 py-2.5">
        <div className="min-w-0">
          <h2 className="truncate text-sm font-semibold text-slate-900">{item.numeroItem} — {item.descricao}</h2>
          <p className="text-xs text-slate-500">
            NCM {item.ncm || "—"} · Origem {rotuloOrigem(item.origem || "0")}
            {r?.dataEnvio && ` · enviado em ${new Date(r.dataEnvio).toLocaleString("pt-BR")}`}
          </p>
        </div>
        <Botao
          variante={r?.validado ? "sucesso" : "primario"}
          disabled={!r?.registroId}
          onClick={() => void ctl.alternarValidado(item.numeroItem)}
        >
          <Check className="h-4 w-4" /> {r?.validado ? "Validado — desfazer" : "Marcar como validado"}
        </Botao>
      </div>

      <div role="tablist" className="flex gap-1 overflow-x-auto border-b border-slate-200 px-3">
        {ABAS.map((a) => (
          <button
            key={a.id}
            role="tab"
            type="button"
            aria-selected={aba === a.id}
            onClick={() => setAba(a.id)}
            className={clsx("border-b-2 px-3 py-2 text-xs font-semibold whitespace-nowrap", aba === a.id ? "border-primary text-primary" : "border-transparent text-slate-500 hover:text-slate-800")}
          >
            {a.rotulo}
          </button>
        ))}
      </div>

      <div className="min-h-0 flex-1 overflow-auto">
        {r && !r.sucesso && (
          <div className="m-4 rounded-lg border border-red-200 bg-red-50 p-3 text-[13px] text-red-700">{r.erro ?? "Falha na consulta."}</div>
        )}
        {semResposta && <p className="p-4 text-slate-500">{semResposta}</p>}
        {r && (
          <>
            {aba === "resumo" && (
              <div className="space-y-3 p-4">
                <div className="flex flex-wrap gap-2">
                  {r.creditos != null && <Chip tom="neutro">{r.creditos} crédito(s)</Chip>}
                  {r.duracaoMs != null && <Chip tom="neutro">{r.duracaoMs} ms</Chip>}
                  {r.httpStatus != null && <Chip tom="neutro">HTTP {r.httpStatus}</Chip>}
                  {r.totalDivergencias > 0 && <Chip tom="aviso">{r.totalDivergencias} divergência(s) no cadastro</Chip>}
                </div>
                {det ? <div className="grid grid-cols-[repeat(auto-fill,minmax(170px,1fr))] gap-2">{det.resumo.map((c) => <Cartao key={c.titulo} c={c} />)}</div> : null}
              </div>
            )}
            {aba === "comparativo" && (
              r.comparativo.length === 0 ? <p className="p-4 text-slate-500">Sem comparativo para este item.</p> : (
                <table className="w-full text-left text-xs">
                  <thead className="bg-slate-50 text-[11px] text-slate-500 uppercase"><tr><th className="p-2">Campo</th><th className="p-2">RAD</th><th className="p-2">Busca.Legal</th><th className="p-2">Situação</th></tr></thead>
                  <tbody>
                    {r.comparativo.map((l) => (
                      <tr key={l.campo} className="border-b border-slate-100">
                        <td className="p-2 font-semibold">{l.rotulo}</td>
                        <td className="p-2">{l.rad || "—"}<div className="text-slate-500">{l.radDescricao}</div></td>
                        <td className="p-2">{l.api || "—"}<div className="text-slate-500">{l.apiDescricao}</div></td>
                        <td className="p-2"><Chip tom={l.situacao === "conforme" ? "ok" : l.situacao === "sem_retorno" ? "neutro" : "aviso"}>{({ conforme: "Conforme", divergente: "Divergente", sem_cadastro: "Sem cadastro no RAD", sem_retorno: "Sem retorno" })[l.situacao]}</Chip></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )
            )}
            {det && aba === "icms" && <Grupos grupos={det.icms} vazio="Sem dados de ICMS no retorno." />}
            {det && aba === "ipi" && <Grupos grupos={det.ipi} vazio="Sem dados de IPI no retorno." />}
            {det && aba === "pisCofins" && <Grupos grupos={det.pisCofins} vazio="Sem dados de PIS/COFINS no retorno." />}
            {det && aba === "reforma" && (
              <>
                {det.mensagemReforma && <p className="mx-4 mt-4 rounded-lg border border-sky-200 bg-sky-50 p-2 text-xs text-sky-800">{det.mensagemReforma}</p>}
                <Grupos grupos={det.reforma} vazio="Sem dados da reforma no retorno." />
              </>
            )}
            {det && aba === "produtoNcm" && <Grupos grupos={det.produtoNcm} vazio="Sem dados do produto no retorno." />}
            {!det && ["icms", "ipi", "pisCofins", "reforma", "produtoNcm"].includes(aba) && <p className="p-4 text-slate-500">Sem retorno da API para este item.</p>}
            {aba === "json" && (
              <div className="grid gap-3 p-4">
                {[["Envio (token oculto)", r.request], ["Retorno", r.retorno]].map(([t, v]) => (
                  <div key={t as string}>
                    <p className="mb-1 text-[11px] font-bold tracking-wide text-slate-500 uppercase">{t as string}</p>
                    <pre className="max-h-80 overflow-auto rounded-lg border border-slate-200 bg-slate-50 p-2 font-mono text-xs text-slate-700">{v ? JSON.stringify(v, null, 2) : "—"}</pre>
                  </div>
                ))}
              </div>
            )}
          </>
        )}
      </div>
    </section>
  );
}

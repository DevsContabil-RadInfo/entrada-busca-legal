"use client";
import { Search, Send, Square } from "lucide-react";
import type { ValidacaoFiscalCtl } from "@/hooks/useValidacaoFiscal";
import { DESTINATARIOS, ENTRADA_SAIDA, FINALIDADES, NATUREZAS_OPERACAO, REMETENTES, UFS } from "@/lib/lookups";
import { Botao, inputClasse, Rotulo, Select } from "./ui";

export function Filtros({ ctl }: { ctl: ValidacaoFiscalCtl }) {
  const { parametros: p, ocupado, notaFixa } = ctl;
  const lojaSel = ctl.lojas.map((l) => ({ valor: String(l.codLoja), rotulo: `${l.codLoja} — ${l.empresa}`, mostrarCodigo: false }));
  const ufs = [{ valor: "", rotulo: "—", mostrarCodigo: false }, ...UFS];
  const ehEntrada = p.entradaSaida === 1;

  return (
    <section className="border-b border-slate-200 bg-white px-6 py-3">
      <div className="flex flex-wrap items-end gap-4">
        <div className="w-72">
          <Rotulo>Loja</Rotulo>
          <Select
            opcoes={lojaSel}
            value={ctl.codLoja == null ? "" : String(ctl.codLoja)}
            disabled={ocupado || notaFixa}
            title={notaFixa ? "Loja definida na abertura (não editável)" : undefined}
            onChange={(e) => ctl.selecionarLoja(Number(e.target.value))}
          />
        </div>
        <div>
          <Rotulo>
            Número da nota de entrada <span className="font-normal text-slate-400">{notaFixa ? "(definida na abertura)" : "(Enter para carregar)"}</span>
          </Rotulo>
          <div className="flex gap-2">
            <input
              className={`${inputClasse} w-40 font-semibold`}
              placeholder="Nº NF ou cód. entrada"
              value={ctl.numero}
              readOnly={notaFixa}
              disabled={ocupado && !notaFixa}
              onChange={(e) => ctl.alterarNumero(e.target.value)}
              onKeyDown={(e) => e.key === "Enter" && !notaFixa && ctl.buscarNota()}
            />
            {!notaFixa && (
              <Botao aria-label="Carregar itens da nota" title="Carregar itens da nota" disabled={ocupado} onClick={ctl.buscarNota}>
                <Search className="h-4 w-4" />
              </Botao>
            )}
          </div>
        </div>
        <div className="min-w-48 flex-1">
          <Rotulo>Fornecedor</Rotulo>
          <p className="h-8 truncate leading-8 font-semibold text-slate-800">{ctl.nota?.fornecedor || "—"}</p>
        </div>
      </div>

      <p className="mt-3 mb-2 text-[11px] font-bold tracking-wide text-slate-500 uppercase">Parâmetros da consulta Busca.Legal</p>
      <div className="flex flex-wrap items-end gap-3">
        <div className="w-24"><Rotulo>UF origem</Rotulo><Select opcoes={ufs} value={p.ufOrigem} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ ufOrigem: e.target.value })} /></div>
        <div className="w-24"><Rotulo>UF destino</Rotulo><Select opcoes={ufs} value={p.ufDestino} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ ufDestino: e.target.value })} /></div>
        <div className="w-28"><Rotulo>Entrada / Saída</Rotulo><Select opcoes={ENTRADA_SAIDA} value={String(p.entradaSaida)} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ entradaSaida: Number(e.target.value) as 0 | 1 })} /></div>
        <div className="w-60"><Rotulo>Natureza da operação</Rotulo><Select opcoes={NATUREZAS_OPERACAO} value={p.natOp} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ natOp: e.target.value })} /></div>
        <div className="w-40"><Rotulo>Remetente</Rotulo><Select opcoes={REMETENTES} value={p.remetente} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ remetente: e.target.value })} /></div>
        <div className="w-52"><Rotulo>Destinatário</Rotulo><Select opcoes={DESTINATARIOS} value={p.destinatario} disabled={ocupado} onChange={(e) => ctl.alterarParametros({ destinatario: e.target.value })} /></div>
        <div className="w-60"><Rotulo>Finalidade</Rotulo><Select opcoes={FINALIDADES} value={p.finalidade} disabled={ocupado || !ehEntrada} onChange={(e) => ctl.alterarParametros({ finalidade: e.target.value })} /></div>
        <div className="flex gap-2">
          <Botao variante="primario" disabled={ocupado || !ctl.nota} onClick={() => void ctl.consultar()}>
            <Send className="h-4 w-4" /> Validar na Busca.Legal
          </Botao>
          {ctl.jobId && (
            <Botao variante="perigo" onClick={() => void ctl.cancelar()}>
              <Square className="h-3.5 w-3.5" /> Cancelar
            </Botao>
          )}
        </div>
      </div>

      <div className="mt-2 min-h-5 space-y-0.5" aria-live="polite">
        {ctl.progresso && <p className="text-xs font-medium text-primary">{ctl.progresso}</p>}
        {ctl.erro && <p className="text-[13px] text-red-600">{ctl.erro}</p>}
        {ctl.info && <p className="text-[13px] text-slate-600">{ctl.info}</p>}
      </div>
    </section>
  );
}

"use client";
import { Settings } from "lucide-react";
import { useState } from "react";
import { useValidacaoFiscal } from "@/hooks/useValidacaoFiscal";
import { ConfigDialog } from "./ConfigDialog";
import { Detalhes } from "./Detalhes";
import { Filtros } from "./Filtros";
import { ItensGrid } from "./ItensGrid";
import { Chip } from "./ui";

export function ValidacaoFiscal() {
  const ctl = useValidacaoFiscal();
  const [config, setConfig] = useState(false);
  const emUso = ctl.chaves.find((c) => c.idToken === ctl.chaveEmUso);

  return (
    <div className="flex h-screen min-h-0 flex-col">
      <header className="flex items-center justify-between border-b border-slate-200 bg-white px-6 py-3 shadow-sm">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary text-sm font-bold text-white">BL</div>
          <div>
            <h1 className="text-base font-semibold text-slate-900">Validação Fiscal de Itens</h1>
            <p className="text-xs text-slate-500">Nota fiscal de entrada · integração Busca.Legal</p>
          </div>
        </div>
        <div className="flex items-center gap-2">
          {ctl.simulado && <Chip tom="aviso">Demonstração</Chip>}
          {emUso && <Chip tom={emUso.ambiente === 1 ? "ok" : "info"}>{emUso.ambiente === 1 ? "Produção" : "Homologação"} · {emUso.tokenMascarado}</Chip>}
          <button
            type="button"
            className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-200 text-slate-700 hover:bg-slate-50"
            title={`Configurações — chave de API Busca.Legal (em uso: ${emUso?.tokenMascarado ?? "nenhuma"})`}
            aria-label="Configurações — chave de API Busca.Legal"
            onClick={() => setConfig(true)}
          >
            <Settings className="h-4 w-4" />
          </button>
        </div>
      </header>

      {ctl.ocupado && <div className="h-1 w-full animate-pulse bg-primary" role="progressbar" aria-label="Processando" />}

      <Filtros ctl={ctl} />

      <main className="grid min-h-0 flex-1 grid-cols-1 gap-4 p-4 lg:grid-cols-[minmax(420px,5fr)_7fr]">
        <ItensGrid ctl={ctl} />
        <Detalhes ctl={ctl} />
      </main>

      <ConfigDialog ctl={ctl} aberto={config} aoFechar={() => setConfig(false)} />
    </div>
  );
}

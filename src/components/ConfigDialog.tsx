"use client";
import { useState } from "react";
import type { ValidacaoFiscalCtl } from "@/hooks/useValidacaoFiscal";
import { BridgeError, type Ambiente } from "@/lib/bridge";
import { Botao, Chip, Dialogo, inputClasse, Rotulo, Select } from "./ui";

const AMBIENTES = [
  { valor: "1", rotulo: "Produção", mostrarCodigo: false },
  { valor: "2", rotulo: "Homologação", mostrarCodigo: false },
];

export function ConfigDialog({ ctl, aberto, aoFechar }: { ctl: ValidacaoFiscalCtl; aberto: boolean; aoFechar: () => void }) {
  const [token, setToken] = useState("");
  const [ambiente, setAmbiente] = useState<Ambiente>(1);
  const [erro, setErro] = useState("");
  const [salvando, setSalvando] = useState(false);

  const salvar = async () => {
    setErro("");
    setSalvando(true);
    try {
      await ctl.salvarChave(token.trim(), ambiente);
      setToken("");
    } catch (e) {
      setErro(e instanceof BridgeError ? e.message : String(e));
    } finally {
      setSalvando(false);
    }
  };

  return (
    <Dialogo titulo="Configurações — chave de API Busca.Legal" aberto={aberto} aoFechar={aoFechar}>
      <p className="mb-2 text-[11px] font-bold tracking-wide text-slate-500 uppercase">Chaves cadastradas</p>
      <ul className="mb-4 divide-y divide-slate-100 rounded-lg border border-slate-200">
        {ctl.chaves.length === 0 && <li className="p-3 text-slate-500">Nenhuma chave cadastrada.</li>}
        {ctl.chaves.map((c) => (
          <li key={c.idToken} className="flex items-center justify-between p-2.5">
            <span className="flex items-center gap-2">
              <span className="font-mono text-xs">{c.tokenMascarado}</span>
              <Chip tom={c.ambiente === 1 ? "ok" : "info"}>{c.ambiente === 1 ? "Produção" : "Homologação"}</Chip>
              {c.idToken === ctl.chaveEmUso && <Chip tom="neutro">em uso</Chip>}
            </span>
            <Botao disabled={c.idToken === ctl.chaveEmUso} onClick={() => void ctl.usarChave(c.idToken)}>Usar</Botao>
          </li>
        ))}
      </ul>

      <p className="mb-2 text-[11px] font-bold tracking-wide text-slate-500 uppercase">Nova chave</p>
      <div className="flex flex-wrap items-end gap-3">
        <div className="min-w-60 flex-1">
          <Rotulo>Token</Rotulo>
          <input className={inputClasse} type="password" autoComplete="off" value={token} onChange={(e) => setToken(e.target.value)} />
        </div>
        <div className="w-36">
          <Rotulo>Ambiente</Rotulo>
          <Select opcoes={AMBIENTES} value={String(ambiente)} onChange={(e) => setAmbiente(Number(e.target.value) as Ambiente)} />
        </div>
        <Botao variante="primario" disabled={salvando || token.trim().length === 0} onClick={() => void salvar()}>Salvar e usar</Botao>
      </div>
      {erro && <p className="mt-2 text-[13px] text-red-600">{erro}</p>}
      <p className="mt-3 text-xs text-slate-500">O token completo é guardado pelo RAD e nunca volta para esta tela.</p>
    </Dialogo>
  );
}

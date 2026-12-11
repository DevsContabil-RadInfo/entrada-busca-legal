"use client";
import clsx from "clsx";
import { X } from "lucide-react";
import { useEffect, type ButtonHTMLAttributes, type ReactNode, type SelectHTMLAttributes } from "react";
import { exibirOpcao, type OpcaoLookup } from "@/lib/lookups";

export function Rotulo({ children }: { children: ReactNode }) {
  return <label className="mb-1 block text-[11px] font-semibold text-slate-600">{children}</label>;
}

const campo =
  "h-8 w-full rounded-lg border border-slate-300 bg-white px-2 text-[13px] text-slate-800 outline-none focus:border-primary focus:ring-2 focus:ring-primary/20 disabled:bg-slate-50 disabled:text-slate-500";

export function Select({ opcoes, className, ...p }: { opcoes: OpcaoLookup[] } & SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <select className={clsx(campo, className)} {...p}>
      {opcoes.map((o) => (
        <option key={o.valor || "_"} value={o.valor}>
          {exibirOpcao(o)}
        </option>
      ))}
    </select>
  );
}

export const inputClasse = campo;

type Variante = "primario" | "secundario" | "perigo" | "sucesso";
const variantes: Record<Variante, string> = {
  primario: "bg-primary text-white hover:bg-primary-dark border-transparent",
  secundario: "bg-white text-slate-700 hover:bg-slate-50 border-slate-300",
  perigo: "bg-red-50 text-red-700 hover:bg-red-100 border-red-200",
  sucesso: "bg-emerald-50 text-emerald-800 hover:bg-emerald-100 border-emerald-200",
};

export function Botao({ variante = "secundario", className, ...p }: { variante?: Variante } & ButtonHTMLAttributes<HTMLButtonElement>) {
  return (
    <button
      type="button"
      className={clsx(
        "inline-flex h-8 items-center justify-center gap-1.5 rounded-lg border px-3 text-[13px] font-medium transition disabled:cursor-not-allowed disabled:opacity-50",
        variantes[variante],
        className,
      )}
      {...p}
    />
  );
}

export function Chip({ tom, children }: { tom: "ok" | "aviso" | "erro" | "info" | "neutro"; children: ReactNode }) {
  const t = {
    ok: "bg-emerald-50 text-emerald-800 border-emerald-200",
    aviso: "bg-amber-50 text-amber-800 border-amber-200",
    erro: "bg-red-50 text-red-700 border-red-200",
    info: "bg-sky-50 text-sky-800 border-sky-200",
    neutro: "bg-slate-100 text-slate-600 border-slate-200",
  }[tom];
  return <span className={clsx("inline-flex items-center rounded-full border px-2 py-0.5 text-[11px] font-semibold", t)}>{children}</span>;
}

export function Dialogo({ titulo, aberto, aoFechar, children }: { titulo: string; aberto: boolean; aoFechar: () => void; children: ReactNode }) {
  useEffect(() => {
    if (!aberto) return;
    const f = (e: KeyboardEvent) => e.key === "Escape" && aoFechar();
    window.addEventListener("keydown", f);
    return () => window.removeEventListener("keydown", f);
  }, [aberto, aoFechar]);
  if (!aberto) return null;
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4" onMouseDown={aoFechar}>
      <div role="dialog" aria-modal="true" aria-label={titulo} className="w-full max-w-xl rounded-xl bg-white shadow-xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
          <h2 className="text-sm font-semibold text-slate-900">{titulo}</h2>
          <button type="button" aria-label="Fechar" className="rounded p-1 text-slate-500 hover:bg-slate-100" onClick={aoFechar}>
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="p-4">{children}</div>
      </div>
    </div>
  );
}

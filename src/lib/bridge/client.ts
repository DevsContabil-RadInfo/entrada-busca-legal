/**
 * Cliente da ponte JS <-> Delphi (WebView2), mensagens `buscalegal.*` (v1).
 * Sem WebView2: usa o mock (dev no navegador) se NEXT_PUBLIC_BRIDGE_MOCK=1; senao falha com HOST_INDISPONIVEL.
 * Regra de negocio, SQL e token ficam no Delphi; aqui so envelope, timeout e eventos.
 */
import type {
  BuscaLegalEvento,
  BuscaLegalMensagens,
  BuscaLegalTipo,
  ErroBridge,
} from "./contrato";
import { BridgeError } from "./erros";
import { mockEnviar, mockAssinar } from "./mock";

export { BridgeError };

declare global {
  interface Window {
    chrome?: {
      webview?: {
        postMessage: (aMessage: unknown) => void;
        addEventListener: (aType: "message", aListener: (aEvent: MessageEvent<unknown>) => void) => void;
        removeEventListener: (aType: "message", aListener: (aEvent: MessageEvent<unknown>) => void) => void;
      };
    };
  }
}

const TIMEOUT_PADRAO_MS = 60_000;

type Pendente = {
  resolve: (aValor: Record<string, unknown>) => void;
  reject: (aErro: Error) => void;
  timer: ReturnType<typeof setTimeout>;
};

const gPendentes = new Map<string, Pendente>();
const gOuvintes = new Set<(aEvento: BuscaLegalEvento) => void>();
let gAnexado = false;

export function bridgeDisponivel(): boolean {
  return typeof window !== "undefined" && Boolean(window.chrome?.webview?.postMessage);
}

function usarMock(): boolean {
  return !bridgeDisponivel() && process.env.NEXT_PUBLIC_BRIDGE_MOCK === "1";
}

function interpretar(aDados: unknown): Record<string, unknown> | null {
  let raw = aDados;
  if (typeof raw === "string") {
    try {
      raw = JSON.parse(raw);
    } catch {
      return null;
    }
  }
  if (!raw || typeof raw !== "object") return null;
  const obj = raw as Record<string, unknown>;
  return obj.v === 1 ? obj : null;
}

function aoReceber(aEvt: MessageEvent<unknown>): void {
  const msg = interpretar(aEvt.data);
  if (!msg) return;
  if (typeof msg.event === "string") {
    gOuvintes.forEach((l) => l(msg as unknown as BuscaLegalEvento));
    return;
  }
  if (typeof msg.id !== "string") return;
  const pend = gPendentes.get(msg.id);
  if (!pend) return;
  gPendentes.delete(msg.id);
  clearTimeout(pend.timer);
  if (msg.ok === true) pend.resolve(msg);
  else pend.reject(new BridgeError((msg.error as ErroBridge) ?? { code: "UNKNOWN", message: "Erro desconhecido do host." }));
}

function anexar(): void {
  if (gAnexado || !bridgeDisponivel()) return;
  window.chrome!.webview!.addEventListener("message", aoReceber);
  gAnexado = true;
}

function novoId(): string {
  return typeof crypto !== "undefined" && "randomUUID" in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

/** Envia uma mensagem de dominio e devolve a resposta tipada (sem o envelope). */
export function enviar<T extends BuscaLegalTipo>(
  aTipo: T,
  aPedido: BuscaLegalMensagens[T]["pedido"],
  aTimeoutMs: number = TIMEOUT_PADRAO_MS,
): Promise<BuscaLegalMensagens[T]["resposta"]> {
  if (usarMock()) return mockEnviar(aTipo, aPedido);
  if (!bridgeDisponivel()) {
    return Promise.reject(
      new BridgeError({ code: "HOST_INDISPONIVEL", message: "Esta tela deve ser aberta pelo RAD (host Delphi indisponivel)." }),
    );
  }
  anexar();
  const id = novoId();
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => {
      gPendentes.delete(id);
      reject(new BridgeError({ code: "TIMEOUT", message: `Sem resposta do host em ${Math.round(aTimeoutMs / 1000)}s.` }));
    }, aTimeoutMs);
    gPendentes.set(id, {
      resolve: (aMsg) => {
        const { v: _v, id: _id, ok: _ok, ...corpo } = aMsg;
        void _v; void _id; void _ok;
        resolve(corpo as BuscaLegalMensagens[T]["resposta"]);
      },
      reject,
      timer,
    });
    window.chrome!.webview!.postMessage(JSON.stringify({ v: 1, id, type: aTipo, ...aPedido }));
  });
}

/** Assina eventos do host (`buscalegal.progresso` / `buscalegal.concluido`). Devolve a funcao de cancelar. */
export function assinarEventos(aOuvinte: (aEvento: BuscaLegalEvento) => void): () => void {
  if (usarMock()) return mockAssinar(aOuvinte);
  anexar();
  gOuvintes.add(aOuvinte);
  return () => {
    gOuvintes.delete(aOuvinte);
  };
}

export function ambienteSimulado(): boolean {
  return usarMock();
}

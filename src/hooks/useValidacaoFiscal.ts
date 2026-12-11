"use client";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  ambienteSimulado,
  assinarEventos,
  BridgeError,
  enviar,
  type Ambiente,
  type ChaveApi,
  type ItemNota,
  type Loja,
  type NotaEntrada,
  type Parametros,
  type ResultadoItem,
} from "@/lib/bridge";
import { DESTINATARIOS } from "@/lib/lookups";
import { itemSemNcm, resumir } from "@/lib/situacao";

const msgErro = (e: unknown): string => {
  if (e instanceof BridgeError) return e.detalhes?.length ? `${e.message} Faltam: ${e.detalhes.join(", ")}.` : e.message;
  return e instanceof Error ? e.message : String(e);
};

/** Nota fixa quando aberta por outro sistema: /?codloja=X&numeronota=Y. */
function lerNotaFixa(): { codLoja: number; numero: string } | null {
  if (typeof window === "undefined") return null;
  const q = new URLSearchParams(window.location.search);
  const loja = Number(q.get("codloja"));
  const numero = (q.get("numeronota") ?? "").trim();
  return Number.isFinite(loja) && loja > 0 && numero ? { codLoja: loja, numero } : null;
}

const PARAMETROS_INICIAIS: Parametros = {
  ufOrigem: "", ufDestino: "", entradaSaida: 1, natOp: "121", remetente: "2", destinatario: "140", finalidade: "202",
};

export function useValidacaoFiscal() {
  const [lojas, setLojas] = useState<Loja[]>([]);
  const [codLoja, setCodLoja] = useState<number | null>(null);
  const [numero, setNumero] = useState("");
  const [notaFixa, setNotaFixa] = useState(false);
  const [nota, setNota] = useState<NotaEntrada | null>(null);
  const [itens, setItens] = useState<ItemNota[]>([]);
  const [resultados, setResultados] = useState<Record<string, ResultadoItem>>({});
  const [consultando, setConsultando] = useState<Set<string>>(new Set());
  const [selecionado, setSelecionado] = useState<string | null>(null);
  const [parametros, setParametros] = useState<Parametros>(PARAMETROS_INICIAIS);
  const [chaves, setChaves] = useState<ChaveApi[]>([]);
  const [chaveEmUso, setChaveEmUso] = useState<number | null>(null);
  const [ocupado, setOcupado] = useState(false);
  const [progresso, setProgresso] = useState("");
  const [erro, setErro] = useState("");
  const [info, setInfo] = useState("");
  const [jobId, setJobId] = useState<string | null>(null);
  const jobRef = useRef<string | null>(null);
  const fixaRef = useRef<{ codLoja: number; numero: string } | null>(null);

  const limparMensagens = () => { setErro(""); setInfo(""); };
  const limparNota = useCallback(() => {
    setNota(null); setItens([]); setResultados({}); setConsultando(new Set()); setSelecionado(null);
  }, []);

  const alterarParametros = useCallback((p: Partial<Parametros>) => {
    setParametros((atual) => {
      const novo = { ...atual, ...p };
      if (p.entradaSaida !== undefined) {
        if (novo.entradaSaida === 0) novo.finalidade = "";
        else if (!novo.finalidade) novo.finalidade = "202";
      }
      return novo;
    });
  }, []);

  const carregarChaves = useCallback(async () => {
    const r = await enviar("buscalegal.chaves.listar", {});
    setChaves(r.chaves);
    setChaveEmUso(r.emUso);
    if (r.aviso) setErro(r.aviso);
  }, []);

  const carregarNota = useCallback(async (aLoja: number, aNumero: string) => {
    limparMensagens();
    if (!aNumero.trim()) { setErro("Informe o número da nota de entrada."); return; }
    setOcupado(true);
    setProgresso("Buscando nota de entrada…");
    try {
      const r = await enviar("buscalegal.nota.carregar", { codLoja: aLoja, numero: aNumero.trim() });
      limparNota();
      setNota(r.nota);
      setItens(r.itens);
      const hist: Record<string, ResultadoItem> = {};
      for (const i of r.itens) if (i.historico) hist[i.numeroItem] = i.historico;
      setResultados(hist);
      setSelecionado(r.itens[0]?.numeroItem ?? null);
      setParametros((p) => ({
        ...p,
        ufOrigem: r.nota.ufOrigem || p.ufOrigem,
        ufDestino: r.nota.ufDestino || p.ufDestino,
        destinatario: DESTINATARIOS.some((d) => d.valor && d.valor === r.nota.segmento) ? r.nota.segmento : p.destinatario,
      }));
      const restaurados = Object.keys(hist).length;
      setInfo(
        `Nota ${r.nota.numeroNf} (cód. entrada ${r.nota.codEntrada}) carregada com ${r.itens.length} item(ns). ` +
          (restaurados > 0
            ? `${restaurados} item(ns) já consultado(s): exibindo o último retorno gravado. Clique em Validar na Busca.Legal para consultar de novo.`
            : "Confira os parâmetros e clique em Validar na Busca.Legal."),
      );
      if (r.avisoHistorico) setErro(r.avisoHistorico);
    } catch (e) {
      limparNota();
      setErro(msgErro(e));
    } finally {
      setProgresso("");
      setOcupado(false);
    }
  }, [limparNota]);

  // Inicializacao: lojas, chaves e (se houver) nota fixa.
  useEffect(() => {
    let vivo = true;
    (async () => {
      setOcupado(true);
      setProgresso("Carregando lojas…");
      try {
        const { lojas: ls } = await enviar("buscalegal.lojas", {});
        if (!vivo) return;
        setLojas(ls);
        const fixa = lerNotaFixa();
        fixaRef.current = fixa;
        const loja = fixa ? ls.find((l) => l.codLoja === fixa.codLoja) : ls[0];
        if (fixa && !loja) { setErro(`Loja ${fixa.codLoja} informada na abertura não foi encontrada.`); return; }
        if (loja) {
          setCodLoja(loja.codLoja);
          if (loja.uf) setParametros((p) => ({ ...p, ufDestino: loja.uf }));
        }
        setProgresso("Carregando chave de API…");
        await carregarChaves();
        if (fixa && loja) {
          setNotaFixa(true);
          setNumero(fixa.numero);
          setOcupado(false);
          await carregarNota(loja.codLoja, fixa.numero);
        }
      } catch (e) {
        if (vivo) setErro(`Não foi possível carregar os dados iniciais: ${msgErro(e)}`);
      } finally {
        if (vivo) { setProgresso(""); setOcupado(false); }
      }
    })();
    return () => { vivo = false; };
  }, [carregarChaves, carregarNota]);

  // Eventos do job.
  useEffect(() => {
    return assinarEventos((ev) => {
      if (ev.jobId !== jobRef.current) return;
      if (ev.event === "buscalegal.progresso") {
        setResultados((r) => ({ ...r, [ev.item.numeroItem]: ev.item }));
        setConsultando((c) => { const n = new Set(c); n.delete(ev.item.numeroItem); return n; });
        setProgresso(`Consultando… ${ev.feitos} de ${ev.total}`);
        return;
      }
      const r = ev.resumo;
      jobRef.current = null;
      setJobId(null);
      setConsultando(new Set());
      setProgresso("");
      setOcupado(false);
      if (ev.cancelado) setErro("Envio cancelado. Os itens que já tinham retorno foram mantidos.");
      else if (r.comErro > 0 && r.comSucesso === 0) setErro("Todas as consultas falharam. Veja o erro de cada item.");
      setInfo(
        `${r.enviados} item(ns) enviado(s) à Busca.Legal · ${r.comSucesso} com retorno` +
          (r.creditos > 0 ? ` · ${r.creditos} crédito(s) consumido(s)` : "") +
          (r.comErro > 0 ? ` · ${r.comErro} com erro` : "") +
          (r.gravados > 0 ? ` · ${r.gravados} registro(s) gravado(s) no histórico` : ""),
      );
      if (r.avisoHistorico) setErro((e) => e || r.avisoHistorico!);
    });
  }, []);

  const selecionarLoja = useCallback((aCod: number) => {
    setCodLoja(aCod);
    limparNota();
    const l = lojas.find((x) => x.codLoja === aCod);
    if (l?.uf) alterarParametros({ ufDestino: l.uf });
  }, [lojas, limparNota, alterarParametros]);

  const alterarNumero = useCallback((aValor: string) => {
    setNumero(aValor);
    if (nota && nota.numeroNf !== aValor.trim()) limparNota();
  }, [nota, limparNota]);

  const buscarNota = useCallback(() => { if (codLoja != null) void carregarNota(codLoja, numero); }, [codLoja, numero, carregarNota]);

  const validarConsulta = (): boolean => {
    if (codLoja == null) { setErro("Selecione a loja."); return false; }
    if (!numero.trim()) { setErro("Informe o número da nota de entrada."); return false; }
    return true;
  };

  const consultar = useCallback(async () => {
    limparMensagens();
    if (!validarConsulta() || !nota || jobRef.current) {
      if (!nota && codLoja != null && numero.trim()) setErro("Carregue a nota antes de consultar.");
      return;
    }
    if (chaveEmUso == null) { setErro("Nenhuma chave de API selecionada. Informe ou escolha uma chave na engrenagem (⚙)."); return; }
    setOcupado(true);
    setProgresso("Enviando itens à Busca.Legal…");
    try {
      const { jobId: id } = await enviar("buscalegal.consultar", { codLoja: nota.codLoja, codEntrada: nota.codEntrada, parametros });
      jobRef.current = id;
      setJobId(id);
      setConsultando(new Set(itens.filter((i) => !itemSemNcm(i)).map((i) => i.numeroItem)));
    } catch (e) {
      setErro(msgErro(e));
      setProgresso("");
      setOcupado(false);
    }
  }, [nota, codLoja, numero, chaveEmUso, parametros, itens]); // eslint-disable-line react-hooks/exhaustive-deps

  const cancelar = useCallback(async () => {
    const id = jobRef.current;
    if (!id) return;
    setProgresso("Cancelando…");
    try { await enviar("buscalegal.cancelar", { jobId: id }); } catch (e) { setErro(msgErro(e)); }
  }, []);

  const alternarValidado = useCallback(async (aNumeroItem: string) => {
    const r = resultados[aNumeroItem];
    if (!r?.registroId) return;
    try {
      const { validado } = await enviar("buscalegal.validar", { registroId: r.registroId, validado: !r.validado });
      setResultados((x) => ({ ...x, [aNumeroItem]: { ...x[aNumeroItem], validado } }));
    } catch (e) { setErro(msgErro(e)); }
  }, [resultados]);

  const navegar = useCallback((aDelta: number) => {
    if (itens.length === 0) return;
    const i = Math.max(0, itens.findIndex((x) => x.numeroItem === selecionado));
    setSelecionado(itens[(i + aDelta + itens.length) % itens.length].numeroItem);
  }, [itens, selecionado]);

  const usarChave = useCallback(async (aId: number) => {
    const r = await enviar("buscalegal.chaves.usar", { idToken: aId });
    setChaveEmUso(r.emUso);
  }, []);

  const salvarChave = useCallback(async (aToken: string, aAmbiente: Ambiente) => {
    const r = await enviar("buscalegal.chaves.salvar", { token: aToken, ambiente: aAmbiente });
    await carregarChaves();
    setChaveEmUso(r.emUso);
  }, [carregarChaves]);

  const resumo = useMemo(() => resumir(itens, resultados), [itens, resultados]);
  const itemSelecionado = itens.find((i) => i.numeroItem === selecionado) ?? null;

  return {
    simulado: ambienteSimulado(),
    lojas, codLoja, numero, notaFixa, nota, itens, resultados, consultando, selecionado, itemSelecionado, parametros, chaves, chaveEmUso,
    ocupado, progresso, erro, info, jobId, resumo,
    setSelecionado, selecionarLoja, alterarNumero, alterarParametros, buscarNota, consultar, cancelar, alternarValidado, navegar,
    usarChave, salvarChave, limparErro: () => setErro(""),
  };
}
export type ValidacaoFiscalCtl = ReturnType<typeof useValidacaoFiscal>;

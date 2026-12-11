/**
 * Ponte simulada (so dev no navegador). Dados fficticios; imita o contrato do host Delphi, incluindo
 * erros, o job assincrono e os eventos de progresso.
 */
import type {
  Ambiente,
  BuscaLegalEvento,
  BuscaLegalMensagens,
  BuscaLegalTipo,
  ChaveApi,
  ItemNota,
  LinhaComparativo,
  Parametros,
  ResultadoItem,
} from "./contrato";

import { BridgeError } from "./erros";

const ouvintes = new Set<(aEvento: BuscaLegalEvento) => void>();
const emitir = (e: BuscaLegalEvento) => ouvintes.forEach((l) => l(e));
const esperar = (ms: number) => new Promise((r) => setTimeout(r, ms));

export function mockAssinar(aOuvinte: (aEvento: BuscaLegalEvento) => void): () => void {
  ouvintes.add(aOuvinte);
  return () => {
    ouvintes.delete(aOuvinte);
  };
}

function erro(code: string, message: string, detalhes?: string[]): never {
  throw new BridgeError({ code, message, detalhes });
}

let chaves: ChaveApi[] = [{ idToken: 1, tokenMascarado: "a1b2...9z8y", ambiente: 2 }];
let emUso: number | null = 1;
let jobAtual: { id: string; cancelado: boolean } | null = null;
let proxRegistro = 1000;
const validados = new Map<number, boolean>();

function itensDemo(): ItemNota[] {
  const base = (n: number, desc: string, ncm: string, cst: string, cclass: string): ItemNota => ({
    numeroItem: String(n),
    codProd: String(100 + n),
    barra1: n === 1 ? "7891234567895" : String(n),
    descricao: desc,
    ncm,
    origem: "0",
    rad: { cClassTrib: cclass, cst, descCst: cst ? "Tributacao integral" : "", descricaoRt: cclass ? "Aliquota padrao" : "" },
    historico: null,
  });
  return [
    base(1, "AGUA MINERAL 500ML", "22021000", "000", "000001"),
    base(2, "ARROZ TIPO 1 5KG", "10063021", "200", "200003"),
    base(3, "PRODUTO SEM NCM", "", "000", "000001"),
    base(4, "REFRIGERANTE COLA 2L", "22021000", "", ""),
  ];
}

function comparar(item: ItemNota, i: number): LinhaComparativo[] {
  const apiNcm = item.ncm.replace(/\D/g, "");
  const apiCst = i === 1 ? "200" : "000";
  const apiClass = i === 1 ? "200003" : "000001";
  const sit = (rad: string, api: string): LinhaComparativo["situacao"] =>
    !rad ? "sem_cadastro" : rad === api ? "conforme" : "divergente";
  return [
    { campo: "ncm", rotulo: "NCM", rad: apiNcm, api: apiNcm, situacao: "conforme", radDescricao: "", apiDescricao: "" },
    { campo: "cst", rotulo: "CST IBS/CBS", rad: item.rad.cst, api: apiCst, situacao: sit(item.rad.cst, apiCst), radDescricao: item.rad.descCst, apiDescricao: "Tributacao integral" },
    { campo: "cclasstrib", rotulo: "cClassTrib", rad: item.rad.cClassTrib, api: apiClass, situacao: sit(item.rad.cClassTrib, apiClass), radDescricao: item.rad.descricaoRt, apiDescricao: "Aliquota padrao" },
  ];
}

function resultado(item: ItemNota, i: number, p: Parametros, amb: Ambiente): ResultadoItem {
  const semNcm = !item.ncm;
  if (semNcm) {
    return { numeroItem: item.numeroItem, registroId: null, dataEnvio: null, ambiente: amb, enviado: false, sucesso: false, httpStatus: null, erro: "Item sem NCM: nao enviado.", creditos: null, duracaoMs: null, validado: false, request: null, retorno: null, comparativo: [], totalDivergencias: 0 };
  }
  const comp = comparar(item, i);
  const id = proxRegistro++;
  return {
    numeroItem: item.numeroItem,
    registroId: id,
    dataEnvio: new Date().toISOString(),
    ambiente: amb,
    enviado: true,
    sucesso: true,
    httpStatus: 200,
    erro: null,
    creditos: 1,
    duracaoMs: 300 + i * 120,
    validado: false,
    request: { token: "***", ncm: item.ncm, uf_origem: p.ufOrigem, uf_destino: p.ufDestino, consulta: 3 },
    retorno: { data: { creditos_consumidos: 1, regra_reforma: { CBS: { cst: "000 - Tributacao integral", cClassTrib: "000001 - Aliquota padrao" } } } },
    comparativo: comp,
    totalDivergencias: comp.filter((l) => l.situacao === "divergente" || l.situacao === "sem_cadastro").length,
  };
}

async function rodarJob(jobId: string, itens: ItemNota[], p: Parametros, amb: Ambiente): Promise<void> {
  let feitos = 0;
  let comSucesso = 0;
  let creditos = 0;
  let gravados = 0;
  for (let i = 0; i < itens.length; i++) {
    await esperar(500);
    if (jobAtual?.cancelado) break;
    const r = resultado(itens[i], i, p, amb);
    feitos++;
    if (r.sucesso) { comSucesso++; creditos += r.creditos ?? 0; }
    if (r.registroId) gravados++;
    emitir({ v: 1, event: "buscalegal.progresso", jobId, feitos, total: itens.length, item: r });
  }
  const cancelado = !!jobAtual?.cancelado;
  jobAtual = null;
  emitir({ v: 1, event: "buscalegal.concluido", jobId, cancelado, resumo: { total: itens.length, enviados: comSucesso, comSucesso, comErro: feitos - comSucesso, creditos, gravados, avisoHistorico: null } });
}

export async function mockEnviar<T extends BuscaLegalTipo>(
  aTipo: T,
  aPedido: BuscaLegalMensagens[T]["pedido"],
): Promise<BuscaLegalMensagens[T]["resposta"]> {
  await esperar(150);
  const p = aPedido as unknown as {
    codLoja: number; numero: string; token: string; ambiente: Ambiente; idToken: number;
    parametros: Parametros; itens?: string[]; jobId: string; registroId: number; validado: boolean;
  };
  let r: unknown;
  switch (aTipo as BuscaLegalTipo) {
    case "buscalegal.lojas":
      r = { lojas: [{ codLoja: 1, empresa: "LOJA MATRIZ", uf: "SP" }, { codLoja: 2, empresa: "FILIAL MG", uf: "MG" }] };
      break;
    case "buscalegal.nota.carregar":
      if (String(p.numero) === "0") erro("NOTA_NAO_ENCONTRADA", "Nota de entrada nao encontrada.");
      r = {
        nota: { codEntrada: "5001", codLoja: p.codLoja, numeroNf: String(p.numero), fornecedor: "DISTRIBUIDORA EXEMPLO LTDA", ufOrigem: "SP", ufDestino: "MG", segmento: "Supermercado" },
        itens: itensDemo(),
        avisoHistorico: null,
      };
      break;
    case "buscalegal.chaves.listar":
      r = { chaves: chaves, emUso, aviso: null };
      break;
    case "buscalegal.chaves.salvar": {
      const t = String(p.token ?? "").trim();
      if (t.length < 12) erro("CHAVE_INVALIDA", "Informe o token completo.");
      const c: ChaveApi = { idToken: chaves.length + 1, tokenMascarado: `${t.slice(0, 4)}...${t.slice(-4)}`, ambiente: p.ambiente };
      chaves = [...chaves, c];
      emUso = c.idToken;
      r = { chave: c, emUso };
      break;
    }
    case "buscalegal.chaves.usar":
      if (!chaves.some((c) => c.idToken === p.idToken)) erro("CHAVE_INVALIDA", "Chave nao encontrada.");
      emUso = p.idToken;
      r = { emUso };
      break;
    case "buscalegal.consultar": {
      if (jobAtual) erro("JOB_EM_ANDAMENTO", "Ja existe uma consulta em andamento.");
      if (emUso == null) erro("CHAVE_NAO_SELECIONADA", "Selecione uma chave de API.");
      const par = p.parametros as Parametros;
      const falta: string[] = [];
      if (!par.ufOrigem) falta.push("UF origem");
      if (!par.ufDestino) falta.push("UF destino");
      if (!par.natOp) falta.push("Natureza da operacao");
      if (par.entradaSaida === 1 && !par.finalidade) falta.push("Finalidade");
      if (falta.length) erro("PARAMETROS_INVALIDOS", "Preencha os parametros obrigatorios.", falta);
      const todos = itensDemo();
      const sel = p.itens?.length ? todos.filter((i) => p.itens?.includes(i.numeroItem)) : todos;
      const amb = chaves.find((c) => c.idToken === emUso)!.ambiente;
      const jobId = `mock-${Date.now()}`;
      jobAtual = { id: jobId, cancelado: false };
      void rodarJob(jobId, sel, par, amb);
      r = { jobId };
      break;
    }
    case "buscalegal.cancelar":
      if (!jobAtual || jobAtual.id !== p.jobId) erro("JOB_NAO_ENCONTRADO", "Consulta nao encontrada.");
      jobAtual.cancelado = true;
      r = { cancelando: true };
      break;
    case "buscalegal.validar":
      validados.set(p.registroId, p.validado);
      r = { registroId: p.registroId, validado: p.validado };
      break;
    default:
      erro("UNKNOWN_TYPE", "Mensagem desconhecida.");
  }
  return r as BuscaLegalMensagens[T]["resposta"];
}

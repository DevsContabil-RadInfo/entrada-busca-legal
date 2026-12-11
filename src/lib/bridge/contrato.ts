/**
 * Contrato da ponte RadBuscaLegal <-> EntradaBuscaLegal (mensagens `buscalegal.*`, v1).
 * Documento de referencia: docs/CONTRATO_BRIDGE.md (secao 3.1). Copiar para `src/types/` do web.
 * Espelho no Delphi: Rules/uRadBuscaLegalContrato.pas.
 */

// ---------- Convencoes ----------

/** 1 = producao, 2 = homologacao. */
export type Ambiente = 1 | 2;
/** 0 = Saida, 1 = Entrada. */
export type EntradaSaida = 0 | 1;

export interface ErroBridge {
  code: ErroCodigo;
  message: string;
  /** Presente em PARAMETROS_INVALIDOS: o que falta preencher. */
  detalhes?: string[];
}

export type ErroCodigo =
  | 'NOTA_NAO_ENCONTRADA'
  | 'NOTA_SEM_ITENS'
  | 'LOJA_NAO_ENCONTRADA'
  | 'CHAVE_NAO_SELECIONADA'
  | 'CHAVE_INVALIDA'
  | 'PARAMETROS_INVALIDOS'
  | 'JOB_EM_ANDAMENTO'
  | 'JOB_NAO_ENCONTRADO'
  | 'REGISTRO_NAO_ENCONTRADO'
  | 'NAO_PERMITIDO'
  | 'SQL_ERROR'
  | 'VALIDATION_ERROR'
  | 'UNKNOWN_TYPE';

// ---------- Entidades ----------

export interface Loja {
  codLoja: number;
  empresa: string;
  uf: string;
}

export interface NotaEntrada {
  codEntrada: string;
  codLoja: number;
  numeroNf: string;
  fornecedor: string;
  ufOrigem: string;
  ufDestino: string;
  /** Parametro SEGMENTO BUSCA.LEGAL da loja; "" se nao cadastrado. */
  segmento: string;
}

/** Cadastro fiscal do produto no RAD (para o comparativo). */
export interface CadastroRad {
  cClassTrib: string;
  cst: string;
  descCst: string;
  descricaoRt: string;
}

export interface ItemNota {
  numeroItem: string;
  codProd: string;
  barra1: string;
  descricao: string;
  /** Como cadastrado (pode ter pontos). Vazio = item sem NCM, nao sera enviado. */
  ncm: string;
  /** ItensEntrada.OrigemMercadoria; vazio = 0 no envio. */
  origem: string;
  rad: CadastroRad;
  /** Ultimo envio gravado deste item, ou null. */
  historico: ResultadoItem | null;
}

export interface ChaveApi {
  idToken: number;
  /** Opaco: so para exibir. O token completo nunca sai do Delphi. */
  tokenMascarado: string;
  ambiente: Ambiente;
}

export interface Parametros {
  ufOrigem: string;
  ufDestino: string;
  entradaSaida: EntradaSaida;
  natOp: string;
  remetente: string;
  destinatario: string;
  /** Obrigatorio na Entrada; "" na Saida (o host ignora). */
  finalidade: string;
}

export type SituacaoComparativo = 'conforme' | 'divergente' | 'sem_cadastro' | 'sem_retorno';

export interface LinhaComparativo {
  campo: 'ncm' | 'cst' | 'cclasstrib';
  rotulo: string;
  rad: string;
  api: string;
  situacao: SituacaoComparativo;
  radDescricao: string;
  apiDescricao: string;
}

/** Um envio de um item (ou o ultimo gravado, quando vem em `ItemNota.historico`). */
export interface ResultadoItem {
  numeroItem: string;
  /** Id em BL_JSON_ENTRADAS; null se nao foi gravado (ex.: item sem NCM). */
  registroId: number | null;
  dataEnvio: string | null;
  ambiente: Ambiente;
  /** false = nao saiu para a Busca.Legal (sem NCM). */
  enviado: boolean;
  sucesso: boolean;
  httpStatus: number | null;
  erro: string | null;
  creditos: number | null;
  duracaoMs: number | null;
  validado: boolean;
  /** Payload enviado, com token "***". */
  request: Record<string, unknown> | null;
  /** Retorno da API, com token "***". null se nao veio JSON. */
  retorno: Record<string, unknown> | null;
  comparativo: LinhaComparativo[];
  /** Linhas `divergente` + `sem_cadastro`. */
  totalDivergencias: number;
}

export interface ResumoJob {
  total: number;
  enviados: number;
  comSucesso: number;
  comErro: number;
  creditos: number;
  gravados: number;
  /** Preenchido se a gravacao do historico falhou (a consulta foi feita). */
  avisoHistorico: string | null;
}

// ---------- Mensagens: pedido / resposta ----------

export interface BuscaLegalMensagens {
  'buscalegal.lojas': {
    pedido: Record<string, never>;
    resposta: { lojas: Loja[] };
  };
  'buscalegal.nota.carregar': {
    pedido: { codLoja: number; numero: string };
    resposta: { nota: NotaEntrada; itens: ItemNota[]; avisoHistorico: string | null };
  };
  'buscalegal.chaves.listar': {
    pedido: Record<string, never>;
    resposta: { chaves: ChaveApi[]; emUso: number | null; aviso: string | null };
  };
  'buscalegal.chaves.salvar': {
    pedido: { token: string; ambiente: Ambiente };
    resposta: { chave: ChaveApi; emUso: number };
  };
  'buscalegal.chaves.usar': {
    pedido: { idToken: number };
    resposta: { emUso: number };
  };
  'buscalegal.consultar': {
    pedido: {
      codLoja: number;
      codEntrada: string;
      parametros: Parametros;
      /** numeroItem a enviar; omitido ou vazio = todos. */
      itens?: string[];
    };
    resposta: { jobId: string };
  };
  'buscalegal.cancelar': {
    pedido: { jobId: string };
    resposta: { cancelando: true };
  };
  'buscalegal.validar': {
    pedido: { registroId: number; validado: boolean };
    resposta: { registroId: number; validado: boolean };
  };
}

export type BuscaLegalTipo = keyof BuscaLegalMensagens;

// ---------- Eventos (host -> web, sem `id`) ----------

export interface EventoProgresso {
  v: 1;
  event: 'buscalegal.progresso';
  jobId: string;
  feitos: number;
  total: number;
  item: ResultadoItem;
}

export interface EventoConcluido {
  v: 1;
  event: 'buscalegal.concluido';
  jobId: string;
  cancelado: boolean;
  resumo: ResumoJob;
}

export type BuscaLegalEvento = EventoProgresso | EventoConcluido;

// ---------- Envelopes ----------

export type RespostaOk<T extends BuscaLegalTipo> = { v: 1; id: string; ok: true } & BuscaLegalMensagens[T]['resposta'];
export interface RespostaErro {
  v: 1;
  id: string;
  ok: false;
  error: ErroBridge;
}

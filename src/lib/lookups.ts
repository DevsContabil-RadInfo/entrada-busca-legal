/** Listas fixas dos parametros da consulta Busca.Legal (espelho do Data/Lookups.cs do WPF). */
export interface OpcaoLookup {
  valor: string;
  rotulo: string;
  /** false = exibe so o rotulo (sem "codigo — "). */
  mostrarCodigo: boolean;
}

const op = (valor: string, rotulo: string, mostrarCodigo = true): OpcaoLookup => ({ valor, rotulo, mostrarCodigo });

export const exibirOpcao = (o: OpcaoLookup): string => (!o.valor || !o.mostrarCodigo ? o.rotulo : `${o.valor} — ${o.rotulo}`);

export const UFS: OpcaoLookup[] = (
  "AC AL AP AM BA CE DF ES GO MA MT MS MG PA PB PR PE PI RJ RN RS RO RR SC SP SE TO".split(" ")
).map((uf) => op(uf, uf, false));

export const ORIGENS_PRODUTO: OpcaoLookup[] = [
  op("0", "Nacional, exceto códigos 3, 4, 5 e 8"),
  op("1", "Estrangeira — Importação direta, exceto código 6"),
  op("2", "Estrangeira — Adquirida no mercado interno, exceto código 7"),
  op("3", "Nacional, conteúdo importação > 40% e ≤ 70%"),
  op("4", "Nacional, processos produtivos básicos (DL 288/67 etc.)"),
  op("5", "Nacional, conteúdo importação ≤ 40%"),
  op("6", "Estrangeira — Importação direta, sem similar nacional (CAMEX)"),
  op("7", "Estrangeira — Mercado interno, sem similar nacional (CAMEX)"),
  op("8", "Nacional, conteúdo importação > 70%"),
];

export const ENTRADA_SAIDA: OpcaoLookup[] = [op("0", "Saída", false), op("1", "Entrada", false)];

const SELECIONE = op("", "Selecione", false);

export const NATUREZAS_OPERACAO: OpcaoLookup[] = [
  SELECIONE,
  op("94", "Remessa de mercadoria recebida de terceiro em doação"),
  op("107", "Saída em transferência de produção do estabelecimento"),
  op("108", "Saída em transferência de mercadoria adquirida ou recebida de terceiros"),
  op("120", "Venda de produção do estabelecimento"),
  op("121", "Venda de mercadoria adquirida ou recebida de terceiros"),
  op("686", "Remessa de produção em doação"),
];

export const FINALIDADES: OpcaoLookup[] = [
  op("43", "Compra de material para uso ou consumo"),
  op("174", "Recebimento em transferência para industrialização ou produção rural"),
  op("175", "Recebimento em transferência para comercialização"),
  op("202", "Compra para insumo"),
  op("220", "Compra de bem para o ativo imobilizado"),
  op("354", "Entrada de doação"),
  op("569", "Compra para comercialização"),
];

export const REMETENTES: OpcaoLookup[] = [
  SELECIONE,
  op("1", "Indústria"),
  op("2", "Atacadista"),
  op("3", "Varejista"),
  op("23", "Extrativista"),
  op("24", "Importador"),
  op("178", "Produtor rural"),
];

/** Segmento do destinatario (parametro SEGMENTO BUSCA.LEGAL da loja). */
export const DESTINATARIOS: OpcaoLookup[] = [
  SELECIONE,
  op("1", "Indústria"),
  op("3", "Consumidor final contribuinte"),
  op("6", "Consumidor final não contribuinte"),
  op("138", "Atacadista"),
  op("140", "Varejista"),
  op("827", "Outro estabelecimento da mesma empresa onde se tiver processado a industrialização"),
];

export const rotuloOrigem = (codigo: string): string => {
  const o = ORIGENS_PRODUTO.find((x) => x.valor === codigo);
  return o ? exibirOpcao(o) : codigo;
};

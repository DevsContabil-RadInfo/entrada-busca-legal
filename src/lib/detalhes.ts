/**
 * Organiza o retorno do t2_direto (consulta 3: regra_atual + regra_reforma) em grupos por aba.
 * Porte fiel de Services/BuscaLegalRespostaParser.cs: campos na ordem da API; vazios e hash_retorno omitidos,
 * entao campo novo devolvido pela Busca.Legal aparece sozinho.
 */
export interface CampoDetalhe {
  titulo: string;
  valor: string;
  largo: boolean;
  alerta: boolean;
}
export interface GrupoCampos {
  titulo: string;
  campos: CampoDetalhe[];
}
export interface DetalhesItem {
  resumo: CampoDetalhe[];
  icms: GrupoCampos[];
  ipi: GrupoCampos[];
  pisCofins: GrupoCampos[];
  reforma: GrupoCampos[];
  produtoNcm: GrupoCampos[];
  mensagemReforma: string;
  cClassTrib: string;
  ncmDivergente: boolean;
}
/** Dados da nota usados na conferencia. */
export interface ItemConferencia {
  ncm: string;
  barra1: string;
  origem: string;
}

type Json = unknown;
type Obj = Record<string, unknown>;
const ehObj = (v: Json): v is Obj => typeof v === "object" && v !== null && !Array.isArray(v);
const nn = (...v: Json[]): Json => v.find((x) => x !== null && x !== undefined);

const ROTULOS: Record<string, string> = {
  cfop: "CFOP", cfop_entrada: "CFOP entrada", cest: "CEST", cst: "CST", cst_entrada: "CST entrada",
  aliquota: "Alíquota (%)", aliquota_cf: "Alíq. cons. final (%)", vigencia_de: "Vigência de", vigencia_ate: "Vigência até",
  dispositivo_legal: "Dispositivo legal", inf_adicionais: "Informações adicionais", observacoes: "Observações",
  generico: "Genérico", indicador_credito: "Indicador de crédito", percentual_credito: "Crédito (%)",
  bc_composicao: "Composição da BC", p_red_bc: "Redução da BC (%)", percentual_diferimento: "Diferimento (%)",
  cBenef: "cBenef", cenq: "Enquadramento (cEnq)", natureza_receita: "Natureza da receita", cClassTrib: "cClassTrib",
  pIBSUF: "Alíquota IBS UF (%)", pIBSMun: "Alíquota IBS Mun. (%)", pCBS: "Alíquota CBS (%)", pIS: "Alíquota IS (%)",
  pIPI: "Alíquota IPI (%)", adRemIBSUF: "Ad rem IBS UF", adRemIBSMun: "Ad rem IBS Município", adRemCBS: "Ad rem CBS",
  adRemIS: "Ad rem IS", unidade: "Unidade", pCredPres: "Crédito presumido (%)", pDif: "Diferimento (%)",
  pRedAliq: "Redução da alíquota (%)", pAliqEfet: "Alíquota efetiva (%)", CST_trib: "CST tributado",
  cClassTrib_trib: "cClassTrib tributado", pAliq: "Alíquota (%)", cod_prod: "Código do produto", NCM: "NCM",
  ex_tipi: "Ex TIPI", EAN: "EAN", cean14: "cEAN 14", cean14_med: "cEAN 14 (medicamento)", flag_medicamento: "Medicamento",
};
const LARGOS = new Set(["dispositivo_legal", "inf_adicionais", "observacoes", "generico", "bc_composicao", "cClassTrib", "cClassTrib_trib"]);
const PERCENTUAIS = new Set([
  "aliquota", "aliquota_cf", "percentual_credito", "p_red_bc", "percentual_diferimento", "pIBSUF", "pIBSMun", "pCBS",
  "pIS", "pIPI", "pCredPres", "pDif", "pRedAliq", "pAliqEfet", "pAliq",
]);
const TRIBUTOS_REFORMA: [string, string][] = [
  ["IBSUF", "IBS — UF"], ["IBSMun", "IBS — Município"], ["CBS", "CBS"], ["IS", "Imposto Seletivo"], ["IPI", "IPI (reforma)"],
];

/** Conversao tolerante de no JSON para texto (fnTexto). */
export function texto(v: Json): string {
  if (v === null || v === undefined) return "";
  if (typeof v === "string") return v;
  if (Array.isArray(v)) return v.map(texto).filter((t) => t.length > 0).join(", ");
  if (ehObj(v)) return "";
  return String(v);
}
const t = (v: Json) => texto(v).trim();
const digitos = (s: string) => s.replace(/\D/g, "");

function formatar(chave: string, valor: string): string {
  if (chave === "indicador_credito") return valor === "1" ? "1 — Com crédito" : valor === "0" ? "0 — Sem crédito" : valor;
  if (PERCENTUAIS.has(chave) && /^[+-]?\d+(\.\d+)?$/.test(valor.trim())) {
    const n = Number(valor);
    // formato pt-BR "0.00##": minimo 2 e maximo 4 casas.
    return n.toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 4 });
  }
  return valor;
}

/** Campos escalares nao vazios do bloco; sub-objetos viram grupos proprios (ignorados aqui). */
function grupo(titulo: string, node: Json, ...ignorar: string[]): GrupoCampos | null {
  if (!ehObj(node)) return null;
  const campos: CampoDetalhe[] = [];
  for (const [chave, valor] of Object.entries(node)) {
    if (chave === "hash_retorno" || ignorar.includes(chave) || ehObj(valor)) continue;
    const tx = t(valor);
    if (tx.length === 0) continue;
    const exibido = formatar(chave, tx);
    campos.push({ titulo: ROTULOS[chave] ?? chave, valor: exibido, largo: LARGOS.has(chave) || exibido.length > 28, alerta: false });
  }
  return campos.length === 0 ? null : { titulo, campos };
}

const campo = (titulo: string, valor: string, alerta = false): CampoDetalhe => ({ titulo, valor, largo: false, alerta });
const lista = (...g: (GrupoCampos | null)[]): GrupoCampos[] => g.filter((x): x is GrupoCampos => x !== null);

export function extrairCodigoClassTrib(valor: string): string {
  const tx = valor.trim();
  if (!tx) return "";
  const m = /^(\d{6})/.exec(tx);
  if (m) return m[1];
  const d = digitos(tx.split(" - ")[0]);
  return d ? d.padStart(6, "0").slice(-6) : "";
}

/** `retorno` = JSON devolvido pela API ({data:{...}} ou regras na raiz). */
export function regrasDoRetorno(retorno: Json): { atual: Obj | null; reforma: Obj | null } {
  if (!ehObj(retorno)) return { atual: null, reforma: null };
  const data = ehObj(retorno.data) ? retorno.data : retorno;
  return { atual: ehObj(data.regra_atual) ? data.regra_atual : null, reforma: ehObj(data.regra_reforma) ? data.regra_reforma : null };
}

export function extrairDetalhes(retorno: Json, item: ItemConferencia): DetalhesItem {
  const { atual, reforma } = regrasDoRetorno(retorno);
  const A = (k: string): Json => atual?.[k];
  const R = (k: string): Json => reforma?.[k];
  const sub = (o: Obj | null, a: string, b: string): Json => (ehObj(o?.[a]) ? (o![a] as Obj)[b] : undefined);

  const icms = lista(grupo("ICMS", A("icms")), grupo("Crédito de ICMS (entrada)", A("credito_icms")));
  const ipi = lista(
    grupo("IPI", nn(A("ipi"), A("IPI"))),
    grupo("Crédito de IPI (entrada)", nn(A("credito_ipi"), A("credito_IPI"))),
  );
  const pisCofins = lista(
    grupo("PIS", A("pis")), grupo("Crédito de PIS (entrada)", A("credito_pis")),
    grupo("COFINS", A("cofins")), grupo("Crédito de COFINS (entrada)", A("credito_cofins")),
  );

  const gruposReforma: GrupoCampos[] = [];
  for (const [chave, rotulo] of TRIBUTOS_REFORMA) {
    const bloco = R(chave);
    if (!ehObj(bloco)) continue;
    const codigo = extrairCodigoClassTrib(t(bloco.cClassTrib));
    const g1 = grupo(codigo ? `${rotulo} · ${codigo}` : rotulo, bloco);
    if (g1) gruposReforma.push(g1);
    const g2 = grupo(`${rotulo} · Desoneração (gDeson)`, bloco.gDeson);
    if (g2) gruposReforma.push(g2);
  }
  const g3 = grupo("Dados do produto (reforma)", reforma, "mensagem");
  if (g3) gruposReforma.push(g3);

  const ncmRetornado = digitos(t(nn(A("NCM"), A("ncm"), R("NCM"), R("ncm"))));
  const ncmDivergente = ncmRetornado.length > 0 && ncmRetornado !== digitos(item.ncm);
  const conferencia: GrupoCampos = {
    titulo: "Conferência com a nota",
    campos: [
      campo("NCM da nota", item.ncm),
      campo("NCM Busca.Legal", ncmRetornado, ncmDivergente),
      campo("Barra1 da nota", item.barra1),
      campo("EAN Busca.Legal", t(A("EAN"))),
      campo("Origem enviada", item.origem.length > 0 ? item.origem : "0"),
    ],
  };
  const produtoNcm = lista(conferencia, grupo("Produto identificado (regra atual)", atual));

  let cClassTrib = "";
  for (const k of ["IBSUF", "CBS", "IBSMun"]) {
    const c = extrairCodigoClassTrib(t(sub(reforma, k, "cClassTrib")));
    if (c) { cClassTrib = c; break; }
  }

  const resumo: CampoDetalhe[] = [
    campo("CFOP entrada", t(sub(atual, "icms", "cfop_entrada"))),
    campo("CST ICMS entrada", t(sub(atual, "credito_icms", "cst_entrada"))),
    campo("Alíq. ICMS (%)", formatar("aliquota", t(nn(sub(atual, "icms", "aliquota"), sub(atual, "icms", "aliquota_cf"))))),
    campo("CST IPI entrada", t(sub(atual, "credito_ipi", "cst_entrada"))),
    campo("CST PIS entrada", t(sub(atual, "credito_pis", "cst_entrada"))),
    campo("CST COFINS entrada", t(sub(atual, "credito_cofins", "cst_entrada"))),
    campo("CEST", t(nn(sub(atual, "icms", "cest"), A("cest")))),
    campo("cClassTrib", cClassTrib),
  ];

  return { resumo, icms, ipi, pisCofins, reforma: gruposReforma, produtoNcm, mensagemReforma: t(R("mensagem")), cClassTrib, ncmDivergente };
}

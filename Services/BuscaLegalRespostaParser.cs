using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;
using EntradaBuscaLegal.Models.Detalhes;

namespace EntradaBuscaLegal.Services;

/// <summary>Conversão tolerante de nós JSON para texto (equivalente a fnTexto do projeto web).</summary>
public static class JsonTexto
{
    public static string De(JsonNode? node) => node switch
    {
        null => "",
        JsonValue v => v.GetValueKind() switch
        {
            JsonValueKind.String => v.GetValue<string>(),
            JsonValueKind.Null or JsonValueKind.Undefined => "",
            _ => v.ToJsonString(),
        },
        JsonArray a => string.Join(", ", a.Select(De).Where(t => t.Length > 0)),
        _ => "",
    };

    /// <summary>Primeiro nó não nulo (semântica do operador ?? do TypeScript).</summary>
    public static JsonNode? Primeiro(params JsonNode?[] nodes) => nodes.FirstOrDefault(n => n is not null);

    public static string Campo(params JsonNode?[] nodes) => De(Primeiro(nodes)).Trim();
}

/// <summary>
/// Organiza o retorno do t2_direto (consulta 3: regra_atual + regra_reforma) em grupos por aba.
/// Os campos são lidos na ordem em que a API devolve; campos vazios e hash_retorno são omitidos,
/// então qualquer campo novo que a Busca.Legal passar a devolver aparece automaticamente.
/// </summary>
public static class BuscaLegalRespostaParser
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    private static readonly Dictionary<string, string> Rotulos = new(StringComparer.Ordinal)
    {
        ["cfop"] = "CFOP", ["cfop_entrada"] = "CFOP entrada", ["cest"] = "CEST", ["cst"] = "CST",
        ["cst_entrada"] = "CST entrada", ["aliquota"] = "Alíquota (%)", ["aliquota_cf"] = "Alíq. cons. final (%)",
        ["vigencia_de"] = "Vigência de", ["vigencia_ate"] = "Vigência até", ["dispositivo_legal"] = "Dispositivo legal",
        ["inf_adicionais"] = "Informações adicionais", ["observacoes"] = "Observações", ["generico"] = "Genérico",
        ["indicador_credito"] = "Indicador de crédito", ["percentual_credito"] = "Crédito (%)",
        ["bc_composicao"] = "Composição da BC", ["p_red_bc"] = "Redução da BC (%)", ["percentual_diferimento"] = "Diferimento (%)",
        ["cBenef"] = "cBenef", ["cenq"] = "Enquadramento (cEnq)", ["natureza_receita"] = "Natureza da receita",
        ["cClassTrib"] = "cClassTrib", ["pIBSUF"] = "Alíquota IBS UF (%)", ["pIBSMun"] = "Alíquota IBS Mun. (%)",
        ["pCBS"] = "Alíquota CBS (%)", ["pIS"] = "Alíquota IS (%)", ["pIPI"] = "Alíquota IPI (%)",
        ["adRemIBSUF"] = "Ad rem IBS UF", ["adRemIBSMun"] = "Ad rem IBS Município", ["adRemCBS"] = "Ad rem CBS", ["adRemIS"] = "Ad rem IS",
        ["unidade"] = "Unidade", ["pCredPres"] = "Crédito presumido (%)", ["pDif"] = "Diferimento (%)",
        ["pRedAliq"] = "Redução da alíquota (%)", ["pAliqEfet"] = "Alíquota efetiva (%)",
        ["CST_trib"] = "CST tributado", ["cClassTrib_trib"] = "cClassTrib tributado", ["pAliq"] = "Alíquota (%)",
        ["cod_prod"] = "Código do produto", ["NCM"] = "NCM", ["ex_tipi"] = "Ex TIPI", ["EAN"] = "EAN",
        ["cean14"] = "cEAN 14", ["cean14_med"] = "cEAN 14 (medicamento)", ["flag_medicamento"] = "Medicamento",
    };

    private static readonly HashSet<string> CamposLargos = new(StringComparer.Ordinal)
    {
        "dispositivo_legal", "inf_adicionais", "observacoes", "generico", "bc_composicao", "cClassTrib", "cClassTrib_trib",
    };

    private static readonly HashSet<string> CamposPercentuais = new(StringComparer.Ordinal)
    {
        "aliquota", "aliquota_cf", "percentual_credito", "p_red_bc", "percentual_diferimento", "pIBSUF", "pIBSMun", "pCBS",
        "pIS", "pIPI", "pCredPres", "pDif", "pRedAliq", "pAliqEfet", "pAliq",
    };

    private static readonly (string Chave, string Rotulo)[] TributosReforma =
    {
        ("IBSUF", "IBS — UF"), ("IBSMun", "IBS — Município"), ("CBS", "CBS"), ("IS", "Imposto Seletivo"), ("IPI", "IPI (reforma)"),
    };

    public static DetalhesItem Extrair(BuscaLegalResponse r, ItemNota item)
    {
        var atual = r.RegraAtual;
        var reforma = r.RegraReforma;

        var icms = Lista(Grupo("ICMS", atual?["icms"]), Grupo("Crédito de ICMS (entrada)", atual?["credito_icms"]));
        var ipi = Lista(
            Grupo("IPI", atual?["ipi"] ?? atual?["IPI"]),
            Grupo("Crédito de IPI (entrada)", atual?["credito_ipi"] ?? atual?["credito_IPI"]));
        var pisCofins = Lista(
            Grupo("PIS", atual?["pis"]), Grupo("Crédito de PIS (entrada)", atual?["credito_pis"]),
            Grupo("COFINS", atual?["cofins"]), Grupo("Crédito de COFINS (entrada)", atual?["credito_cofins"]));

        var gruposReforma = new List<GrupoCampos>();
        foreach (var (chave, rotulo) in TributosReforma)
        {
            if (reforma?[chave] is not JsonObject bloco) continue;
            var codigo = ExtrairCodigoClassTrib(Texto(bloco["cClassTrib"]));
            Adicionar(gruposReforma, Grupo(codigo.Length > 0 ? $"{rotulo} · {codigo}" : rotulo, bloco));
            Adicionar(gruposReforma, Grupo($"{rotulo} · Desoneração (gDeson)", bloco["gDeson"]));
        }
        Adicionar(gruposReforma, Grupo("Dados do produto (reforma)", reforma, "mensagem"));

        // Conferência com a nota + dados do produto que a Busca.Legal identificou.
        var ncmRetornado = SomenteDigitos(Texto(atual?["NCM"] ?? atual?["ncm"] ?? reforma?["NCM"] ?? reforma?["ncm"]));
        var ncmDivergente = ncmRetornado.Length > 0 && ncmRetornado != item.NcmDigitos;
        var conferencia = new GrupoCampos("Conferência com a nota", new[]
        {
            new CampoDetalhe("NCM da nota", item.Ncm),
            new CampoDetalhe("NCM Busca.Legal", ncmRetornado, Alerta: ncmDivergente),
            new CampoDetalhe("Barra1 da nota", item.Barra1),
            new CampoDetalhe("EAN Busca.Legal", Texto(atual?["EAN"])),
            new CampoDetalhe("Origem enviada", item.Origem.Length > 0 ? item.Origem : "0"),
        });
        var produtoNcm = Lista(conferencia, Grupo("Produto identificado (regra atual)", atual));

        var cClassTrib = new[] { "IBSUF", "CBS", "IBSMun" }
            .Select(k => ExtrairCodigoClassTrib(Texto(reforma?[k]?["cClassTrib"])))
            .FirstOrDefault(c => c.Length > 0) ?? "";

        var resumo = new List<CampoDetalhe>
        {
            new("CFOP entrada", Texto(atual?["icms"]?["cfop_entrada"])),
            new("CST ICMS entrada", Texto(atual?["credito_icms"]?["cst_entrada"])),
            new("Alíq. ICMS (%)", Formatar("aliquota", Texto(atual?["icms"]?["aliquota"] ?? atual?["icms"]?["aliquota_cf"]))),
            new("CST IPI entrada", Texto(atual?["credito_ipi"]?["cst_entrada"])),
            new("CST PIS entrada", Texto(atual?["credito_pis"]?["cst_entrada"])),
            new("CST COFINS entrada", Texto(atual?["credito_cofins"]?["cst_entrada"])),
            new("CEST", Texto(atual?["icms"]?["cest"] ?? atual?["cest"])),
            new("cClassTrib", cClassTrib),
        };

        return new DetalhesItem(resumo, icms, ipi, pisCofins, gruposReforma, produtoNcm,
            Texto(reforma?["mensagem"]), cClassTrib, ncmDivergente);
    }

    /// <summary>Campos escalares não vazios do bloco, na ordem da API. Sub-objetos são ignorados (viram grupos próprios).</summary>
    private static GrupoCampos? Grupo(string titulo, JsonNode? node, params string[] ignorar)
    {
        if (node is not JsonObject obj) return null;
        var campos = new List<CampoDetalhe>();
        foreach (var (chave, valor) in obj)
        {
            if (chave == "hash_retorno" || ignorar.Contains(chave) || valor is JsonObject) continue;
            var texto = Texto(valor);
            if (texto.Length == 0) continue;
            var exibido = Formatar(chave, texto);
            campos.Add(new CampoDetalhe(
                Rotulos.TryGetValue(chave, out var rotulo) ? rotulo : chave,
                exibido,
                Largo: CamposLargos.Contains(chave) || exibido.Length > 28));
        }
        return campos.Count == 0 ? null : new GrupoCampos(titulo, campos);
    }

    private static string Formatar(string chave, string valor)
    {
        if (chave == "indicador_credito")
            return valor switch { "1" => "1 — Com crédito", "0" => "0 — Sem crédito", _ => valor };
        if (CamposPercentuais.Contains(chave) && decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var n))
            return n.ToString("0.00##", PtBr);
        return valor;
    }

    public static string ExtrairCodigoClassTrib(string valor)
    {
        var texto = valor.Trim();
        if (texto.Length == 0) return "";
        var match = Regex.Match(texto, @"^(\d{6})");
        if (match.Success) return match.Groups[1].Value;
        var digitos = SomenteDigitos(texto.Split(" - ")[0]);
        return digitos.Length == 0 ? "" : digitos.PadLeft(6, '0')[^6..];
    }

    private static List<GrupoCampos> Lista(params GrupoCampos?[] grupos) => grupos.OfType<GrupoCampos>().ToList();
    private static void Adicionar(List<GrupoCampos> lista, GrupoCampos? grupo) { if (grupo is not null) lista.Add(grupo); }
    private static string Texto(JsonNode? node) => JsonTexto.De(node).Trim();
    private static string SomenteDigitos(string valor) => new(valor.Where(char.IsDigit).ToArray());
}

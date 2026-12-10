using System.Text.Json.Nodes;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;

namespace EntradaBuscaLegal.Services;

/// <summary>conforme | divergente | sem_cadastro (RAD vazio) | sem_retorno (API não trouxe o campo).</summary>
public sealed record LinhaComparativo(string Tributo, string Rad, string Api, string Situacao, string RadDescricao = "", string ApiDescricao = "")
{
    public bool IsDivergencia => Situacao is "divergente" or "sem_cadastro";

    public string SituacaoTexto => Situacao switch
    {
        "conforme" => "Conforme",
        "divergente" => "Divergente",
        "sem_cadastro" => "Sem cadastro",
        _ => "Sem retorno",
    };
}

/// <summary>
/// Cadastro do RAD × retorno da Busca.Legal. Só NCM e Reforma (CST e cClassTrib de IBS/CBS) contam como divergência:
/// ICMS, IPI e PIS/COFINS variam por tipo de cliente no RAD, então não há um valor único para comparar.
/// </summary>
public static class ComparativoFiscal
{
    /// <summary>Blocos da reforma que trazem CST/cClassTrib de IBS e CBS, em ordem de preferência.</summary>
    private static readonly string[] BlocosIbsCbs = { "IBSUF", "CBS", "IBSMun" };

    /// <summary>
    /// NCM (TabelaNCM do produto), CST IBS/CBS (perfil padrão da loja em TabRTImpostoPerfil) e cClassTrib (TabRTImposto)
    /// × Busca.Legal, com o código e a descrição de cada lado.
    /// </summary>
    public static IReadOnlyList<LinhaComparativo> Comparar(ItemNota item, BuscaLegalResponse r)
    {
        var atual = r.RegraAtual;
        var reforma = r.RegraReforma;
        var rad = item.Rad;
        string Primeiro(string campo) => BlocosIbsCbs.Select(k => T(reforma?[k]?[campo])).FirstOrDefault(v => v.Length > 0) ?? "";

        var ncmApi = Digitos(T(atual?["NCM"] ?? atual?["ncm"] ?? reforma?["NCM"] ?? reforma?["ncm"]));
        var (cstApi, cstApiDesc) = Separar(Primeiro("cst"));
        var (ctApi, ctApiDesc) = Separar(Primeiro("cClassTrib"));
        var ctRadDesc = rad.DescricaoRt;
        var fim = ctRadDesc.LastIndexOf(" - ", StringComparison.Ordinal);
        if (fim >= 0 && Digitos(ctRadDesc[(fim + 3)..]).Length >= 6) ctRadDesc = ctRadDesc[..fim].Trim();

        return new[]
        {
            Simples("NCM", item.NcmDigitos, ncmApi),
            Simples("IBS/CBS · CST", Cst3(rad.CstRt), Cst3(cstApi)) with { RadDescricao = rad.DescCstRt, ApiDescricao = cstApiDesc },
            Simples("cClassTrib", ClassTrib(rad.CClassTrib), ClassTrib(ctApi)) with { RadDescricao = ctRadDesc, ApiDescricao = ctApiDesc },
        };
    }

    private static LinhaComparativo Simples(string tributo, string rad, string api)
    {
        if (api.Length == 0) return new(tributo, rad, "", "sem_retorno");
        if (rad.Length == 0) return new(tributo, "", api, "sem_cadastro");
        return new(tributo, rad, api, rad == api ? "conforme" : "divergente");
    }

    /// <summary>"53 - Saída Não Tributada" → "53".</summary>
    private static string CodigoCst(string valor) => valor.Split(" - ")[0].Trim();

    /// <summary>"000 - Operação Tributável…" → ("000", "Operação Tributável…").</summary>
    private static (string Codigo, string Descricao) Separar(string valor)
    {
        var i = valor.IndexOf(" - ", StringComparison.Ordinal);
        return i < 0 ? (valor.Trim(), "") : (valor[..i].Trim(), valor[(i + 3)..].Trim());
    }

    private static string Cst3(string valor)
    {
        var d = Digitos(CodigoCst(valor));
        return d.Length == 0 ? "" : d.PadLeft(3, '0');
    }

    private static string ClassTrib(string valor)
    {
        var d = Digitos(valor.Split(" - ")[0]);
        return d.Length == 0 ? "" : d.PadLeft(6, '0')[^6..];
    }

    private static string T(JsonNode? node) => JsonTexto.De(node).Trim();
    private static string Digitos(string valor) => new(valor.Where(char.IsDigit).ToArray());
}

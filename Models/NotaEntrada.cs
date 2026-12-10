namespace EntradaBuscaLegal.Models;

public sealed record Loja(string CodLoja, string Empresa, string Uf)
{
    public string Display => string.IsNullOrWhiteSpace(Empresa) ? CodLoja : $"{CodLoja} — {Empresa}";
}

/// <summary>Item da nota de entrada (colunas itemnota, codprod, barra1, descricao, ncm + origem da mercadoria).</summary>
public sealed record ItemNota(
    string NumeroItem,
    string CodProd,
    string Barra1,
    string Descricao,
    string Ncm,
    string Origem)
{
    public string NcmDigitos => new(Ncm.Where(char.IsDigit).ToArray());

    /// <summary>Cadastro fiscal do produto no RAD (para comparar com o retorno da Busca.Legal).</summary>
    public CadastroFiscalRad Rad { get; init; } = CadastroFiscalRad.Vazio;
}

/// <summary>
/// Cadastro da Reforma no RAD, com as mesmas fontes do api-busca-legal: TabRTImposto (cClassTrib e descrição)
/// e o perfil padrão da loja em TabRTImpostoPerfil (CST IBS/CBS e descrição do CST).
/// </summary>
public sealed record CadastroFiscalRad(string CClassTrib, string CstRt = "", string DescCstRt = "", string DescricaoRt = "")
{
    public static readonly CadastroFiscalRad Vazio = new("");
}

public sealed class NotaEntrada
{
    public required string CodEntrada { get; init; }
    public required string CodLoja { get; init; }
    public required string NumeroNf { get; init; }
    public string Fornecedor { get; init; } = "";
    public string UfOrigem { get; init; } = "";
    public string UfDestino { get; init; } = "";
    /// <summary>Parâmetro "SEGMENTO BUSCA.LEGAL" da loja, quando cadastrado.</summary>
    public string SegmentoDestinatario { get; init; } = "";
    public IReadOnlyList<ItemNota> Itens { get; init; } = Array.Empty<ItemNota>();
}

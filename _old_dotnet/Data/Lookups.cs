namespace EntradaBuscaLegal.Data;

public sealed record OpcaoLookup(string Valor, string Rotulo, bool MostrarCodigo = true)
{
    public string Display => string.IsNullOrEmpty(Valor) || !MostrarCodigo ? Rotulo : $"{Valor} — {Rotulo}";
}

/// <summary>Espelho de lib/lookups.ts do projeto api-busca-legal (parâmetros da consulta Busca.Legal).</summary>
public static class Lookups
{
    private static readonly OpcaoLookup Selecione = new("", "Selecione", false);

    public static readonly IReadOnlyList<OpcaoLookup> Ufs = new[]
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG",
        "PA", "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    }.Select(uf => new OpcaoLookup(uf, uf, false)).ToList();

    public static readonly IReadOnlyList<OpcaoLookup> OrigensProduto = new OpcaoLookup[]
    {
        new("0", "Nacional, exceto códigos 3, 4, 5 e 8"),
        new("1", "Estrangeira — Importação direta, exceto código 6"),
        new("2", "Estrangeira — Adquirida no mercado interno, exceto código 7"),
        new("3", "Nacional, conteúdo importação > 40% e ≤ 70%"),
        new("4", "Nacional, processos produtivos básicos (DL 288/67 etc.)"),
        new("5", "Nacional, conteúdo importação ≤ 40%"),
        new("6", "Estrangeira — Importação direta, sem similar nacional (CAMEX)"),
        new("7", "Estrangeira — Mercado interno, sem similar nacional (CAMEX)"),
        new("8", "Nacional, conteúdo importação > 70%"),
    };

    public static readonly IReadOnlyList<OpcaoLookup> EntradaSaida = new OpcaoLookup[]
    {
        new("0", "Saída", false),
        new("1", "Entrada", false),
    };

    public static readonly IReadOnlyList<OpcaoLookup> NaturezasOperacao = new OpcaoLookup[]
    {
        Selecione,
        new("94", "Remessa de mercadoria recebida de terceiro em doação"),
        new("107", "Saída em transferência de produção do estabelecimento"),
        new("108", "Saída em transferência de mercadoria adquirida ou recebida de terceiros"),
        new("120", "Venda de produção do estabelecimento"),
        new("121", "Venda de mercadoria adquirida ou recebida de terceiros"),
        new("686", "Remessa de produção em doação"),
    };

    public static readonly IReadOnlyList<OpcaoLookup> Finalidades = new OpcaoLookup[]
    {
        new("43", "Compra de material para uso ou consumo"),
        new("174", "Recebimento em transferência para industrialização ou produção rural"),
        new("175", "Recebimento em transferência para comercialização"),
        new("202", "Compra para insumo"),
        new("220", "Compra de bem para o ativo imobilizado"),
        new("354", "Entrada de doação"),
        new("569", "Compra para comercialização"),
    };

    public static readonly IReadOnlyList<OpcaoLookup> Remetentes = new OpcaoLookup[]
    {
        Selecione,
        new("1", "Indústria"),
        new("2", "Atacadista"),
        new("3", "Varejista"),
        new("23", "Extrativista"),
        new("24", "Importador"),
        new("178", "Produtor rural"),
    };

    /// <summary>Segmento do destinatário (parâmetro SEGMENTO BUSCA.LEGAL).</summary>
    public static readonly IReadOnlyList<OpcaoLookup> Destinatarios = new OpcaoLookup[]
    {
        Selecione,
        new("1", "Indústria"),
        new("3", "Consumidor final contribuinte"),
        new("6", "Consumidor final não contribuinte"),
        new("138", "Atacadista"),
        new("140", "Varejista"),
        new("827", "Outro estabelecimento da mesma empresa onde se tiver processado a industrialização"),
    };

    public static string RotuloOrigem(string codigo) =>
        OrigensProduto.FirstOrDefault(o => o.Valor == codigo)?.Display ?? codigo;
}

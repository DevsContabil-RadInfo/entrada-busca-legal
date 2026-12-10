namespace EntradaBuscaLegal.Models.Detalhes;

/// <summary>Um campo exibido nos cards das abas de detalhe.</summary>
public sealed record CampoDetalhe(string Titulo, string Valor, bool Largo = false, bool Alerta = false)
{
    public bool IsVazio => string.IsNullOrWhiteSpace(Valor);
    public string ValorExibicao => IsVazio ? "—" : Valor;
}

/// <summary>Um bloco do retorno (ex.: "ICMS", "Crédito de ICMS", "IBS — UF").</summary>
public sealed record GrupoCampos(string Titulo, IReadOnlyList<CampoDetalhe> Campos);

/// <summary>Tudo o que o painel direito mostra de um item, já organizado por aba.</summary>
public sealed record DetalhesItem(
    IReadOnlyList<CampoDetalhe> Resumo,
    IReadOnlyList<GrupoCampos> Icms,
    IReadOnlyList<GrupoCampos> Ipi,
    IReadOnlyList<GrupoCampos> PisCofins,
    IReadOnlyList<GrupoCampos> Reforma,
    IReadOnlyList<GrupoCampos> ProdutoNcm,
    string MensagemReforma,
    string CClassTrib,
    bool NcmDivergente);

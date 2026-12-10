using EntradaBuscaLegal.Data;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;
using EntradaBuscaLegal.Models.Detalhes;
using EntradaBuscaLegal.Services;

namespace EntradaBuscaLegal.ViewModels;

public enum SituacaoItem { Pendente, Consultando, Consultado, Erro }

/// <summary>Uma linha do grid + o conteúdo do painel de detalhe (abas) desse item.</summary>
public sealed class ItemValidacaoViewModel : ObservableObject
{
    private SituacaoItem _situacao = SituacaoItem.Pendente;
    private bool _validado;
    private string _mensagemErro = "";
    private bool _ncmDivergente;
    private string _cClassTrib = "";
    private IReadOnlyList<GrupoCampos> _gruposIcms = Array.Empty<GrupoCampos>();
    private IReadOnlyList<GrupoCampos> _gruposIpi = Array.Empty<GrupoCampos>();
    private IReadOnlyList<GrupoCampos> _gruposPisCofins = Array.Empty<GrupoCampos>();
    private IReadOnlyList<GrupoCampos> _gruposNcm = Array.Empty<GrupoCampos>();
    private string _mensagemReforma = "";
    private IReadOnlyList<GrupoCampos> _gruposReforma = Array.Empty<GrupoCampos>();
    private IReadOnlyList<CampoDetalhe> _resumo = Array.Empty<CampoDetalhe>();
    private int _creditosConsumidos;
    private long _registroId;
    private IReadOnlyList<LinhaComparativo> _comparativo = Array.Empty<LinhaComparativo>();
    private DateTime? _dataConsulta;
    private string _jsonEnviado = "";
    private string _jsonRetorno = "";

    public ItemValidacaoViewModel(ItemNota item) => Item = item;

    public ItemNota Item { get; }
    public string NumeroItem => Item.NumeroItem;
    public string CodProd => Item.CodProd;
    public string Barra1 => Item.Barra1;
    public string Descricao => Item.Descricao;
    public string Ncm => string.IsNullOrWhiteSpace(Item.Ncm) ? "—" : Item.Ncm;
    public string OrigemRotulo => string.IsNullOrWhiteSpace(Item.Origem) ? "—" : Lookups.RotuloOrigem(Item.Origem);

    public SituacaoItem Situacao
    {
        get => _situacao;
        private set { if (Set(ref _situacao, value)) NotificarStatus(); }
    }

    public bool Validado
    {
        get => _validado;
        set { if (Set(ref _validado, value)) NotificarStatus(); }
    }

    public bool PodeValidar => Situacao is SituacaoItem.Consultado or SituacaoItem.Erro;
    public bool TemRetorno => Situacao is SituacaoItem.Consultado;
    public bool TemDetalhes => TemRetorno || JsonRetorno.Length > 0 || JsonEnviado.Length > 0;
    public bool IsAguardando => Situacao is SituacaoItem.Pendente or SituacaoItem.Consultando;

    /// <summary>pendente | consultando | consultado | erro | validado | divergente — usado pelos estilos de chip.</summary>
    public string StatusTipo => Validado ? "validado"
        : Situacao == SituacaoItem.Consultado && TotalDivergencias > 0 ? "divergente"
        : Situacao.ToString().ToLowerInvariant();

    public string StatusTexto => StatusTipo switch
    {
        "validado" => "Validado",
        "divergente" => TotalDivergencias == 1 ? "1 divergência" : $"{TotalDivergencias} divergências",
        "consultado" => "Consultado",
        "consultando" => "Consultando…",
        "erro" => "Erro",
        _ => "Pendente",
    };

    public string MensagemErro { get => _mensagemErro; private set => Set(ref _mensagemErro, value); }
    public bool NcmDivergente { get => _ncmDivergente; private set => Set(ref _ncmDivergente, value); }

    /// <summary>Cadastro do RAD × Busca.Legal, uma linha por tributo.</summary>
    public IReadOnlyList<LinhaComparativo> Comparativo
    {
        get => _comparativo;
        private set
        {
            if (!Set(ref _comparativo, value)) return;
            OnPropertyChanged(nameof(TotalDivergencias));
            NotificarStatus();
        }
    }
    public int TotalDivergencias => Comparativo.Count(l => l.IsDivergencia);
    public string CClassTrib { get => _cClassTrib; private set => Set(ref _cClassTrib, value); }
    public IReadOnlyList<GrupoCampos> GruposIcms { get => _gruposIcms; private set => Set(ref _gruposIcms, value); }
    public IReadOnlyList<GrupoCampos> GruposIpi { get => _gruposIpi; private set => Set(ref _gruposIpi, value); }
    public IReadOnlyList<GrupoCampos> GruposPisCofins { get => _gruposPisCofins; private set => Set(ref _gruposPisCofins, value); }
    public IReadOnlyList<GrupoCampos> GruposNcm { get => _gruposNcm; private set => Set(ref _gruposNcm, value); }
    public string MensagemReforma { get => _mensagemReforma; private set => Set(ref _mensagemReforma, value); }
    public IReadOnlyList<GrupoCampos> GruposReforma { get => _gruposReforma; private set => Set(ref _gruposReforma, value); }
    /// <summary>Principais códigos de entrada para conferência rápida (topo do painel direito).</summary>
    public IReadOnlyList<CampoDetalhe> Resumo { get => _resumo; private set => Set(ref _resumo, value); }
    public int CreditosConsumidos { get => _creditosConsumidos; private set => Set(ref _creditosConsumidos, value); }

    /// <summary>Id em BL_JSON_ENTRADAS do envio exibido (0 = ainda não gravado).</summary>
    public long RegistroId { get => _registroId; private set { if (Set(ref _registroId, value)) OnPropertyChanged(nameof(HistoricoTexto)); } }
    public DateTime? DataConsulta { get => _dataConsulta; private set { if (Set(ref _dataConsulta, value)) OnPropertyChanged(nameof(HistoricoTexto)); } }
    public string HistoricoTexto => RegistroId <= 0 ? ""
        : $"Último envio{(DataConsulta is { } d ? $" em {d:dd/MM/yyyy HH:mm}" : "")} · registro #{RegistroId}";

    public void DefinirRegistro(long id, DateTime dataConsulta)
    {
        RegistroId = id;
        DataConsulta = dataConsulta;
    }
    public string JsonEnviado { get => _jsonEnviado; private set { if (Set(ref _jsonEnviado, value)) OnPropertyChanged(nameof(TemDetalhes)); } }
    public string JsonRetorno { get => _jsonRetorno; private set { if (Set(ref _jsonRetorno, value)) OnPropertyChanged(nameof(TemDetalhes)); } }

    public void MarcarConsultando()
    {
        Validado = false;
        MensagemErro = "";
        Situacao = SituacaoItem.Consultando;
    }

    public void MarcarErro(string mensagem)
    {
        LimparDetalhes();
        MensagemErro = mensagem;
        Situacao = SituacaoItem.Erro;
    }

    public void AplicarResultado(ResultadoConsultaNcm resultado)
    {
        JsonEnviado = resultado.Request is null ? "" : JsonSeguro.Envio(resultado.Request);
        JsonRetorno = JsonSeguro.Retorno(resultado.Response) ?? "";

        if (!resultado.Sucesso || resultado.Response is null)
        {
            var json = (JsonEnviado, JsonRetorno);
            MarcarErro(resultado.Erro ?? "Falha na consulta.");
            (JsonEnviado, JsonRetorno) = json;
            return;
        }

        var d = BuscaLegalRespostaParser.Extrair(resultado.Response, Item);
        Resumo = d.Resumo;
        GruposIcms = d.Icms;
        GruposIpi = d.Ipi;
        GruposPisCofins = d.PisCofins;
        GruposNcm = d.ProdutoNcm;
        GruposReforma = d.Reforma;
        NcmDivergente = d.NcmDivergente;
        Comparativo = ComparativoFiscal.Comparar(Item, resultado.Response);
        MensagemReforma = d.MensagemReforma;
        CClassTrib = d.CClassTrib;
        CreditosConsumidos = resultado.Response.CreditosConsumidos;
        MensagemErro = "";
        Situacao = SituacaoItem.Consultado;
    }

    private void LimparDetalhes()
    {
        GruposIcms = GruposIpi = GruposPisCofins = GruposNcm = GruposReforma = Array.Empty<GrupoCampos>();
        Resumo = Array.Empty<CampoDetalhe>();
        CreditosConsumidos = 0;
        RegistroId = 0;
        DataConsulta = null;
        MensagemReforma = CClassTrib = JsonEnviado = JsonRetorno = "";
        NcmDivergente = false;
        Comparativo = Array.Empty<LinhaComparativo>();
    }

    private void NotificarStatus()
    {
        OnPropertyChanged(nameof(StatusTipo));
        OnPropertyChanged(nameof(StatusTexto));
        OnPropertyChanged(nameof(PodeValidar));
        OnPropertyChanged(nameof(TemRetorno));
        OnPropertyChanged(nameof(TemDetalhes));
        OnPropertyChanged(nameof(IsAguardando));
    }
}

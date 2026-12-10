using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Input;
using EntradaBuscaLegal.Data;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;
using EntradaBuscaLegal.Services;

namespace EntradaBuscaLegal.ViewModels;

public sealed class ValidacaoFiscalViewModel : ObservableObject
{
    private readonly INotaEntradaRepository _repositorio;
    private readonly IBuscaLegalService _buscaLegal;
    private readonly IHistoricoConsultaRepository _historico;
    private readonly ChaveApiAtual _chaveAtual;
    private readonly Models.ChaveApi? _chavePadrao;
    private CancellationTokenSource? _cts;
    private NotaEntrada? _nota;
    private string _avisoHistorico = "";
    private int _itensRestaurados;

    private Loja? _lojaSelecionada;
    private string _numeroNota = "";
    private string _ufOrigem = "";
    private string _ufDestino = "";
    private string _entradaSaida = "1";
    private string _natOp = "121";
    private string _remetente = "2";
    private string _destinatario = "140";
    private string _finalidade = "202";
    private string _fornecedor = "—";
    private bool _isOcupado;
    private string _progresso = "";
    private string _mensagemErro = "";
    private string _mensagemInfo = "";
    private ItemValidacaoViewModel? _itemSelecionado;

    public ValidacaoFiscalViewModel(
        INotaEntradaRepository repositorio,
        IBuscaLegalService buscaLegal,
        IChaveApiRepository chaves,
        IHistoricoConsultaRepository historico,
        ChaveApiAtual chaveAtual,
        Models.ChaveApi? chavePadrao,
        bool modoDemonstracao = false)
    {
        _repositorio = repositorio;
        _buscaLegal = buscaLegal;
        _historico = historico;
        _chaveAtual = chaveAtual;
        _chavePadrao = chavePadrao;
        ModoDemonstracao = modoDemonstracao;
        Configuracoes = new ConfiguracoesViewModel(chaves, chaveAtual, lembrarEscolha: !modoDemonstracao);
        _chaveAtual.Alterada += (_, _) => OnPropertyChanged(nameof(DicaEngrenagem));

        BuscarNotaCommand = new AsyncRelayCommand(BuscarNotaAsync, () => !IsOcupado);
        EnviarCommand = new AsyncRelayCommand(EnviarAsync, () => !IsOcupado);
        CancelarCommand = new RelayCommand(_ => _cts?.Cancel(), _ => IsOcupado);
        AlternarValidadoCommand = new RelayCommand(_ => AlternarValidado(), _ => ItemSelecionado?.PodeValidar == true);
        ProximoItemCommand = new RelayCommand(_ => Navegar(+1), _ => Itens.Count > 0);
        ItemAnteriorCommand = new RelayCommand(_ => Navegar(-1), _ => Itens.Count > 0);
    }

    // ---------- Lookups ----------
    public IReadOnlyList<OpcaoLookup> Ufs => Lookups.Ufs;
    public IReadOnlyList<OpcaoLookup> OpcoesEntradaSaida => Lookups.EntradaSaida;
    public IReadOnlyList<OpcaoLookup> NaturezasOperacao => Lookups.NaturezasOperacao;
    public IReadOnlyList<OpcaoLookup> Remetentes => Lookups.Remetentes;
    public IReadOnlyList<OpcaoLookup> Destinatarios => Lookups.Destinatarios;
    public IReadOnlyList<OpcaoLookup> Finalidades => Lookups.Finalidades;

    public bool ModoDemonstracao { get; }

    /// <summary>Aberta pelo launcher para uma nota só: loja e número ficam travados e a nota carrega sozinha.</summary>
    public bool NotaFixa { get; private set; }
    public string DicaNumeroNota => NotaFixa ? " (definida na abertura)" : " (Enter para carregar)";
    private string _codLojaFixa = "";

    public void DefinirNotaFixa(string codLoja, string numeroNota)
    {
        if (codLoja.Trim().Length == 0 || numeroNota.Trim().Length == 0) return;
        _codLojaFixa = codLoja.Trim();
        _numeroNota = numeroNota.Trim();
        NotaFixa = true;
        OnPropertyChanged(nameof(NotaFixa));
        OnPropertyChanged(nameof(DicaNumeroNota));
        OnPropertyChanged(nameof(NumeroNota));
    }
    public ConfiguracoesViewModel Configuracoes { get; }
    public string DicaEngrenagem => $"Configurações — chave de API Busca.Legal (em uso: {Configuracoes.ChaveEmUso})";

    // ---------- Filtros ----------
    public ObservableCollection<Loja> Lojas { get; } = new();

    public Loja? LojaSelecionada
    {
        get => _lojaSelecionada;
        set
        {
            if (!Set(ref _lojaSelecionada, value)) return;
            LimparNota();
            if (value is not null && value.Uf.Length > 0) UfDestino = value.Uf;
        }
    }

    public string NumeroNota
    {
        get => _numeroNota;
        set
        {
            if (Set(ref _numeroNota, value) && _nota is not null && _nota.NumeroNf != value.Trim()) LimparNota();
        }
    }

    public string Fornecedor { get => _fornecedor; private set => Set(ref _fornecedor, value); }

    // ---------- Parâmetros ----------
    public string UfOrigem { get => _ufOrigem; set => Set(ref _ufOrigem, value); }
    public string UfDestino { get => _ufDestino; set => Set(ref _ufDestino, value); }
    public string NatOp { get => _natOp; set => Set(ref _natOp, value); }
    public string Remetente { get => _remetente; set => Set(ref _remetente, value); }
    public string Destinatario { get => _destinatario; set => Set(ref _destinatario, value); }
    public string Finalidade { get => _finalidade; set => Set(ref _finalidade, value); }

    public string EntradaSaida
    {
        get => _entradaSaida;
        set
        {
            if (!Set(ref _entradaSaida, value)) return;
            OnPropertyChanged(nameof(FinalidadeHabilitada));
            if (!FinalidadeHabilitada) Finalidade = "";
            else if (string.IsNullOrEmpty(Finalidade)) Finalidade = "202";
        }
    }

    public bool FinalidadeHabilitada => EntradaSaida == "1";

    // ---------- Estado ----------
    public bool IsOcupado
    {
        get => _isOcupado;
        private set { if (Set(ref _isOcupado, value)) CommandManager.InvalidateRequerySuggested(); }
    }

    public string Progresso { get => _progresso; private set => Set(ref _progresso, value); }
    public string MensagemErro { get => _mensagemErro; private set => Set(ref _mensagemErro, value); }
    public string MensagemInfo { get => _mensagemInfo; private set => Set(ref _mensagemInfo, value); }

    // ---------- Resultados ----------
    public ObservableCollection<ItemValidacaoViewModel> Itens { get; } = new();
    public bool TemItens => Itens.Count > 0;

    public ItemValidacaoViewModel? ItemSelecionado
    {
        get => _itemSelecionado;
        set { if (Set(ref _itemSelecionado, value)) OnPropertyChanged(nameof(PosicaoItem)); }
    }

    public string PosicaoItem => ItemSelecionado is null ? "" : $"{Itens.IndexOf(ItemSelecionado) + 1} de {Itens.Count}";
    public int TotalValidados => Itens.Count(i => i.Validado);
    public int TotalErros => Itens.Count(i => i.Situacao == SituacaoItem.Erro);
    public int TotalDivergentes => Itens.Count(i => i.TotalDivergencias > 0);
    public double PercentualValidado => Itens.Count == 0 ? 0 : 100.0 * TotalValidados / Itens.Count;
    public string ResumoValidacao => Itens.Count == 0 ? "" : $"{TotalValidados} de {Itens.Count} itens validados";

    public ICommand BuscarNotaCommand { get; }
    public ICommand EnviarCommand { get; }
    public ICommand CancelarCommand { get; }
    public ICommand AlternarValidadoCommand { get; }
    public ICommand ProximoItemCommand { get; }
    public ICommand ItemAnteriorCommand { get; }

    public async Task InicializarAsync()
    {
        try
        {
            IsOcupado = true;
            Progresso = "Carregando lojas…";
            var lojas = await _repositorio.ListarLojasAsync(CancellationToken.None);
            Lojas.Clear();
            foreach (var loja in lojas) Lojas.Add(loja);
            if (NotaFixa)
            {
                var loja = Lojas.FirstOrDefault(l => l.CodLoja.Trim() == _codLojaFixa);
                if (loja is null)
                {
                    MensagemErro = $"Loja {_codLojaFixa} informada no INI não foi encontrada.";
                    return;
                }
                var numero = _numeroNota;
                LojaSelecionada = loja;
                _numeroNota = numero;   // a troca de loja limpa a nota; mantém o número fixo
                OnPropertyChanged(nameof(NumeroNota));
            }
            LojaSelecionada ??= Lojas.FirstOrDefault();

            Progresso = "Carregando chave de API…";
            var aviso = await Configuracoes.RestaurarChaveAsync(_chavePadrao);
            if (aviso is not null) MensagemErro = aviso;
        }
        catch (Exception ex)
        {
            MensagemErro = $"Não foi possível carregar as lojas: {ex.Message}";
        }
        finally
        {
            Progresso = "";
            IsOcupado = false;
        }

        if (NotaFixa && LojaSelecionada?.CodLoja.Trim() == _codLojaFixa && MensagemErro.Length == 0)
            await BuscarNotaAsync();
    }

    private async Task BuscarNotaAsync()
    {
        LimparMensagens();
        if (!ValidarFiltros()) return;
        await ExecutarAsync(async ct =>
        {
            await CarregarNotaAsync(ct);
            if (_nota is null) return;
            MensagemInfo = $"Nota {_nota.NumeroNf} (cód. entrada {_nota.CodEntrada}) carregada com {_nota.Itens.Count} item(ns). "
                + (_itensRestaurados > 0
                    ? $"{_itensRestaurados} item(ns) já consultado(s): exibindo o último retorno gravado. Clique em Validar na Busca.Legal para consultar de novo."
                    : "Confira os parâmetros e clique em Validar na Busca.Legal.");
            if (_avisoHistorico.Length > 0) MensagemErro = _avisoHistorico;
        });
    }

    private async Task EnviarAsync()
    {
        LimparMensagens();
        if (!ValidarFiltros()) return;
        if (!ModoDemonstracao && !_chaveAtual.Definida)
        {
            MensagemErro = "Nenhuma chave de API selecionada. Informe ou escolha uma chave na engrenagem (⚙).";
            Configuracoes.Abrir();
            return;
        }

        await ExecutarAsync(async ct =>
        {
            if (_nota is null || _nota.CodLoja != LojaSelecionada!.CodLoja || _nota.NumeroNf != NumeroNota.Trim())
            {
                await CarregarNotaAsync(ct);
                if (_nota is null) return;
            }
            if (!ValidarParametros()) return;

            var parametros = MontarParametros();
            foreach (var item in Itens)
            {
                if (item.Item.NcmDigitos.Length == 0) item.MarcarErro("Item sem NCM cadastrado no produto — não enviado à Busca.Legal.");
                else item.MarcarConsultando();
            }
            AtualizarResumo();

            var progresso = new Progress<string>(texto => Progresso = texto);
            var resultados = await _buscaLegal.ConsultarAsync(_nota!.Itens, parametros, progresso, ct);
            var porChave = resultados.ToDictionary(r => r.Chave);
            var registros = new List<(ItemValidacaoViewModel Item, RegistroConsulta Registro)>();

            foreach (var item in Itens.Where(i => i.Situacao == SituacaoItem.Consultando).ToList())
            {
                if (!porChave.TryGetValue(BuscaLegalService.ChaveGrupo(item.Item, parametros), out var resultado))
                {
                    item.MarcarErro("Sem retorno para este item.");
                    continue;
                }
                item.AplicarResultado(resultado);
                if (!resultado.Cancelado) registros.Add((item, MontarRegistro(item, resultado)));
            }

            // Todo envio é gravado como um registro novo em BL_JSON_ENTRADAS (reconsultas não substituem nada).
            var gravados = await GravarHistoricoAsync(registros);

            AtualizarResumo();
            ItemSelecionado ??= Itens.FirstOrDefault();
            var falhas = resultados.Count(r => !r.Sucesso);
            var creditos = Itens.Sum(i => i.CreditosConsumidos);
            MensagemInfo = $"{resultados.Count} item(ns) enviado(s) à Busca.Legal · {Itens.Count - TotalErros} com retorno"
                           + (creditos > 0 ? $" · {creditos} crédito(s) consumido(s)" : "")
                           + (TotalErros > 0 ? $" · {TotalErros} com erro" : "")
                           + (TotalDivergentes > 0 ? $" · {TotalDivergentes} com divergência no cadastro" : "");
            if (gravados > 0) MensagemInfo += $" · {gravados} registro(s) gravado(s) no histórico";
            if (resultados.Any(r => r.Cancelado))
                MensagemErro = $"Envio cancelado. Os {registros.Count} item(ns) que já tinham retorno foram mantidos.";
            else if (falhas > 0 && falhas == resultados.Count && MensagemErro.Length == 0)
                MensagemErro = resultados.First(r => !r.Sucesso).Erro ?? "Todas as consultas falharam.";
        });
    }

    private async Task CarregarNotaAsync(CancellationToken ct)
    {
        Progresso = "Buscando nota de entrada…";
        _avisoHistorico = "";
        _itensRestaurados = 0;
        var nota = await _repositorio.BuscarNotaAsync(LojaSelecionada!.CodLoja, NumeroNota.Trim(), ct);
        LimparNota();
        if (nota is null)
        {
            MensagemErro = $"Nota {NumeroNota.Trim()} não encontrada na loja {LojaSelecionada.Display}.";
            return;
        }
        if (nota.Itens.Count == 0)
        {
            MensagemErro = "Nenhum item encontrado para esta nota.";
            return;
        }

        _nota = nota;
        Fornecedor = string.IsNullOrWhiteSpace(nota.Fornecedor) ? "—" : nota.Fornecedor;
        if (nota.UfOrigem.Length > 0) UfOrigem = nota.UfOrigem;
        if (nota.UfDestino.Length > 0) UfDestino = nota.UfDestino;
        if (Lookups.Destinatarios.Any(d => d.Valor == nota.SegmentoDestinatario && d.Valor.Length > 0))
            Destinatario = nota.SegmentoDestinatario;

        foreach (var item in nota.Itens) Itens.Add(new ItemValidacaoViewModel(item));
        ItemSelecionado = Itens.FirstOrDefault();
        await RestaurarHistoricoAsync(nota, ct);
        AtualizarResumo();
    }

    /// <summary>Mostra o último envio gravado de cada item (a nota já consultada abre com os retornos e as validações).</summary>
    private async Task RestaurarHistoricoAsync(NotaEntrada nota, CancellationToken ct)
    {
        IReadOnlyDictionary<string, RegistroConsulta> ultimos;
        try
        {
            Progresso = "Buscando consultas anteriores…";
            ultimos = await _historico.UltimosPorNotaAsync(nota.CodLoja, nota.CodEntrada, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _avisoHistorico = $"Não foi possível ler o histórico em BL_JSON_ENTRADAS: {ex.Message}";
            return;
        }

        var porItem = ultimos.Values.GroupBy(r => ChaveItem(r.ItemNota)).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Id)!);
        foreach (var item in Itens)
        {
            if (!porItem.TryGetValue(ChaveItem(item.NumeroItem), out var registro)) continue;
            item.AplicarResultado(ResultadoDoRegistro(registro));
            item.DefinirRegistro(registro.Id, registro.DataEnvio);
            item.Validado = registro.Validado;
        }
        _itensRestaurados = Itens.Count(i => i.RegistroId > 0);
    }

    /// <summary>ItemNota é INT no banco: "001" e "1" são o mesmo item.</summary>
    private static string ChaveItem(string itemNota) =>
        long.TryParse(itemNota.Trim(), out var n) ? n.ToString() : itemNota.Trim();

    private static ResultadoConsultaNcm ResultadoDoRegistro(RegistroConsulta r)
    {
        BuscaLegalRequest? request = null;
        try { request = JsonSerializer.Deserialize<BuscaLegalRequest>(r.JsonEnvio); } catch (JsonException) { }

        BuscaLegalResponse? response = null;
        if (r.JsonRetorno is { Length: > 0 } retorno)
        {
            JsonNode? json = null;
            try { json = JsonNode.Parse(retorno); } catch (JsonException) { }
            var status = r.HttpStatus ?? 200;
            response = new BuscaLegalResponse { HttpStatus = status, HttpOk = status is >= 200 and < 300, Raw = retorno, Json = json };
        }

        return new ResultadoConsultaNcm
        {
            Chave = r.ItemNota, Ncm = r.Ncm, Origem = request?.Origem.ToString() ?? "", Request = request, Response = response,
            Erro = r.Sucesso ? null : r.MensagemErro is { Length: > 0 } m ? m : "Falha na consulta.",
            DuracaoMs = r.DuracaoMs,
        };
    }

    private RegistroConsulta MontarRegistro(ItemValidacaoViewModel item, ResultadoConsultaNcm resultado)
    {
        var chave = _chaveAtual.Chave;
        return new RegistroConsulta
        {
            CodLoja = _nota!.CodLoja,
            CodEntrada = _nota.CodEntrada,
            ItemNota = item.NumeroItem.Trim(),
            CodProd = item.CodProd.Trim(),
            Ncm = item.Item.NcmDigitos,
            IdToken = chave?.IdToken,
            Ambiente = chave?.Ambiente ?? Models.ChaveApi.AmbienteProducao,
            DuracaoMs = resultado.DuracaoMs,
            HttpStatus = resultado.Response?.HttpStatus,
            Sucesso = resultado.Sucesso,
            MensagemErro = resultado.Erro,
            CreditosConsumidos = resultado.Response is null ? null : resultado.Response.CreditosConsumidos,
            JsonEnvio = resultado.Request is null ? "{}" : JsonSeguro.Envio(resultado.Request),
            JsonRetorno = JsonSeguro.Retorno(resultado.Response) is { } r && IsJson(r) ? r : null,
        };
    }

    private static bool IsJson(string texto)
    {
        try { JsonNode.Parse(texto); return true; } catch (JsonException) { return false; }
    }

    private async Task<int> GravarHistoricoAsync(List<(ItemValidacaoViewModel Item, RegistroConsulta Registro)> registros)
    {
        if (registros.Count == 0) return 0;
        try
        {
            Progresso = "Gravando histórico…";
            // Sem cancelamento: o que já foi consultado (e cobrado) precisa ficar gravado.
            await _historico.GravarAsync(registros.Select(r => r.Registro).ToList(), CancellationToken.None);
            foreach (var (item, registro) in registros) item.DefinirRegistro(registro.Id, DateTime.Now);
            return registros.Count;
        }
        catch (Exception ex)
        {
            MensagemErro = $"Consulta feita, mas não foi possível gravar em BL_JSON_ENTRADAS: {ex.Message}";
            return 0;
        }
    }

    private async Task ExecutarAsync(Func<CancellationToken, Task> acao)
    {
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        IsOcupado = true;
        try
        {
            await acao(_cts.Token);
        }
        catch (OperationCanceledException)
        {
            foreach (var item in Itens.Where(i => i.Situacao == SituacaoItem.Consultando)) item.MarcarErro("Consulta cancelada.");
            MensagemErro = "Operação cancelada.";
        }
        catch (InvalidOperationException ex)
        {
            foreach (var item in Itens.Where(i => i.Situacao == SituacaoItem.Consultando)) item.MarcarErro(ex.Message);
            MensagemErro = ex.Message;
        }
        catch (Exception ex)
        {
            foreach (var item in Itens.Where(i => i.Situacao == SituacaoItem.Consultando)) item.MarcarErro(ex.Message);
            MensagemErro = $"Falha inesperada: {ex.Message}";
        }
        finally
        {
            Progresso = "";
            IsOcupado = false;
            AtualizarResumo();
        }
    }

    private ParametrosConsulta MontarParametros() => new()
    {
        UfOrigem = UfOrigem,
        UfDestino = UfDestino,
        EntradaSaida = EntradaSaida,
        NatOp = NatOp,
        Remetente = Remetente,
        Destinatario = Destinatario,
        Finalidade = FinalidadeHabilitada ? Finalidade : "",
    };

    private bool ValidarFiltros()
    {
        if (LojaSelecionada is null) { MensagemErro = "Selecione a loja."; return false; }
        if (string.IsNullOrWhiteSpace(NumeroNota)) { MensagemErro = "Informe o número da nota de entrada."; return false; }
        return true;
    }

    private bool ValidarParametros()
    {
        var faltando = new List<string>();
        if (string.IsNullOrEmpty(UfOrigem)) faltando.Add("UF origem (UF do fornecedor não cadastrada)");
        if (string.IsNullOrEmpty(UfDestino)) faltando.Add("UF destino (UF da loja não cadastrada na Parametro2)");
        if (string.IsNullOrEmpty(NatOp)) faltando.Add("Natureza da operação");
        if (string.IsNullOrEmpty(Remetente)) faltando.Add("Remetente");
        if (string.IsNullOrEmpty(Destinatario)) faltando.Add("Destinatário");
        if (FinalidadeHabilitada && string.IsNullOrEmpty(Finalidade)) faltando.Add("Finalidade");
        if (faltando.Count == 0) return true;
        MensagemErro = $"Preencha os parâmetros: {string.Join(", ", faltando)}.";
        return false;
    }

    private void AlternarValidado()
    {
        if (ItemSelecionado is null) return;
        var item = ItemSelecionado;
        item.Validado = !item.Validado;
        AtualizarResumo();
        _ = GravarValidacaoAsync(item, item.Validado);
        if (item.Validado) SelecionarProximoPendente();
    }

    /// <summary>A marcação vale para o envio exibido (o registro mais recente do item).</summary>
    private async Task GravarValidacaoAsync(ItemValidacaoViewModel item, bool validado)
    {
        if (item.RegistroId <= 0) return;
        try
        {
            await _historico.MarcarValidadoAsync(item.RegistroId, validado, Environment.UserName, CancellationToken.None);
        }
        catch (Exception ex)
        {
            MensagemErro = $"Não foi possível gravar a validação do item {item.NumeroItem}: {ex.Message}";
        }
    }

    private void SelecionarProximoPendente()
    {
        if (ItemSelecionado is null) return;
        var inicio = Itens.IndexOf(ItemSelecionado);
        for (var passo = 1; passo < Itens.Count; passo++)
        {
            var candidato = Itens[(inicio + passo) % Itens.Count];
            if (!candidato.Validado && candidato.PodeValidar) { ItemSelecionado = candidato; return; }
        }
    }

    private void Navegar(int direcao)
    {
        if (Itens.Count == 0) return;
        var atual = ItemSelecionado is null ? -1 : Itens.IndexOf(ItemSelecionado);
        ItemSelecionado = Itens[(atual + direcao + Itens.Count) % Itens.Count];
    }

    private void LimparNota()
    {
        _nota = null;
        Itens.Clear();
        ItemSelecionado = null;
        Fornecedor = "—";
        AtualizarResumo();
    }

    private void LimparMensagens()
    {
        MensagemErro = "";
        MensagemInfo = "";
    }

    private void AtualizarResumo()
    {
        OnPropertyChanged(nameof(TemItens));
        OnPropertyChanged(nameof(TotalValidados));
        OnPropertyChanged(nameof(TotalErros));
        OnPropertyChanged(nameof(TotalDivergentes));
        OnPropertyChanged(nameof(PercentualValidado));
        OnPropertyChanged(nameof(ResumoValidacao));
        OnPropertyChanged(nameof(PosicaoItem));
    }
}

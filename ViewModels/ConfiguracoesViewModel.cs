using System.Collections.ObjectModel;
using System.Windows.Input;
using EntradaBuscaLegal.Data;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Services;

namespace EntradaBuscaLegal.ViewModels;

/// <summary>Modal da engrenagem: informar um token novo (grava em BL_CHAVE_API) ou escolher um já cadastrado.</summary>
public sealed class ConfiguracoesViewModel : ObservableObject
{
    private readonly IChaveApiRepository _repositorio;
    private readonly ChaveApiAtual _chaveAtual;
    private readonly bool _lembrarEscolha;
    private bool _isAberto;
    private bool _isModoLista;
    private bool _isOcupado;
    private string _tokenDigitado = "";
    private string _ambiente = "1";
    private string _mensagemErro = "";

    /// <param name="lembrarEscolha">Grava o IdToken escolhido em preferências locais (desligado no modo demonstração).</param>
    public ConfiguracoesViewModel(IChaveApiRepository repositorio, ChaveApiAtual chaveAtual, bool lembrarEscolha = true)
    {
        _lembrarEscolha = lembrarEscolha;
        _repositorio = repositorio;
        _chaveAtual = chaveAtual;
        _chaveAtual.Alterada += (_, _) =>
        {
            OnPropertyChanged(nameof(ChaveEmUso));
            OnPropertyChanged(nameof(TemChaveEmUso));
            foreach (var item in Chaves) item.AtualizarEmUso(_chaveAtual.Chave);
        };

        AbrirCommand = new RelayCommand(_ => Abrir());
        FecharCommand = new RelayCommand(_ => IsAberto = false, _ => !IsOcupado);
        SalvarCommand = new AsyncRelayCommand(SalvarAsync, () => !IsOcupado);
        VerChavesCommand = new AsyncRelayCommand(CarregarChavesAsync, () => !IsOcupado);
        VoltarCommand = new RelayCommand(_ => { IsModoLista = false; MensagemErro = ""; }, _ => !IsOcupado);
        UsarChaveCommand = new RelayCommand(p => { if (p is ChaveListaItem item) Usar(item.Chave); }, _ => !IsOcupado);
    }

    public IReadOnlyList<OpcaoLookup> Ambientes { get; } = new[]
    {
        new OpcaoLookup("1", "Produção", false),
        new OpcaoLookup("2", "Homologação", false),
    };

    public ObservableCollection<ChaveListaItem> Chaves { get; } = new();

    public bool IsAberto { get => _isAberto; set => Set(ref _isAberto, value); }
    public bool IsModoLista
    {
        get => _isModoLista;
        private set { if (Set(ref _isModoLista, value)) OnPropertyChanged(nameof(Titulo)); }
    }
    public bool IsOcupado
    {
        get => _isOcupado;
        private set { if (Set(ref _isOcupado, value)) CommandManager.InvalidateRequerySuggested(); }
    }
    public string Titulo => IsModoLista ? "Chaves cadastradas" : "Configurações";
    /// <summary>Preenchido pelo PasswordBox (code-behind), já que ele não aceita binding.</summary>
    public string TokenDigitado { get => _tokenDigitado; set => Set(ref _tokenDigitado, value); }
    public string Ambiente { get => _ambiente; set => Set(ref _ambiente, value); }
    public string MensagemErro { get => _mensagemErro; private set => Set(ref _mensagemErro, value); }
    public string ChaveEmUso => _chaveAtual.Chave?.Descricao ?? "Nenhuma chave selecionada";
    public bool TemChaveEmUso => _chaveAtual.Definida;

    public ICommand AbrirCommand { get; }
    public ICommand FecharCommand { get; }
    public ICommand SalvarCommand { get; }
    public ICommand VerChavesCommand { get; }
    public ICommand VoltarCommand { get; }
    public ICommand UsarChaveCommand { get; }

    /// <summary>Restaura a última chave escolhida (IdToken salvo localmente) ou usa a chave padrão do appsettings.</summary>
    public async Task<string?> RestaurarChaveAsync(ChaveApi? chavePadrao)
    {
        var id = _lembrarEscolha ? PreferenciasLocais.LerIdChave() : null;
        if (id is not null)
        {
            try
            {
                var chave = await _repositorio.BuscarPorIdAsync(id.Value, CancellationToken.None);
                if (chave is not null) { _chaveAtual.Definir(chave); return null; }
            }
            catch (Exception ex)
            {
                _chaveAtual.Definir(chavePadrao);
                return $"Não foi possível carregar a chave de API salva (BL_CHAVE_API): {ex.Message}";
            }
        }
        _chaveAtual.Definir(chavePadrao);
        return null;
    }

    public void Abrir()
    {
        TokenDigitado = "";
        Ambiente = _chaveAtual.IsHomologacao ? "2" : "1";
        MensagemErro = "";
        IsModoLista = false;
        IsAberto = true;
    }

    private async Task SalvarAsync()
    {
        MensagemErro = "";
        if (string.IsNullOrWhiteSpace(TokenDigitado))
        {
            MensagemErro = "Informe um token antes de salvá-lo.";
            return;
        }

        IsOcupado = true;
        try
        {
            var ambiente = Ambiente == "2" ? ChaveApi.AmbienteHomologacao : ChaveApi.AmbienteProducao;
            var chave = await _repositorio.GravarAsync(TokenDigitado, ambiente, CancellationToken.None);
            Usar(chave);
        }
        catch (Exception ex)
        {
            MensagemErro = $"Não foi possível gravar a chave em BL_CHAVE_API: {ex.Message}";
        }
        finally
        {
            IsOcupado = false;
        }
    }

    private async Task CarregarChavesAsync()
    {
        MensagemErro = "";
        IsModoLista = true;
        IsOcupado = true;
        try
        {
            var chaves = await _repositorio.ListarAsync(CancellationToken.None);
            Chaves.Clear();
            foreach (var chave in chaves) Chaves.Add(new ChaveListaItem(chave, _chaveAtual.Chave));
            OnPropertyChanged(nameof(Chaves));
        }
        catch (Exception ex)
        {
            Chaves.Clear();
            MensagemErro = $"Não foi possível carregar as chaves: {ex.Message}";
        }
        finally
        {
            IsOcupado = false;
        }
    }

    private void Usar(ChaveApi chave)
    {
        _chaveAtual.Definir(chave);
        if (_lembrarEscolha) PreferenciasLocais.GravarIdChave(chave.IdToken > 0 ? chave.IdToken : null);
        IsModoLista = false;
        IsAberto = false;
    }
}

public sealed class ChaveListaItem : ObservableObject
{
    private bool _emUso;

    public ChaveListaItem(ChaveApi chave, ChaveApi? atual)
    {
        Chave = chave;
        AtualizarEmUso(atual);
    }

    public ChaveApi Chave { get; }
    public string Titulo => $"#{Chave.IdToken} · {Chave.RotuloAmbiente}";
    public string TokenMascarado => Chave.TokenMascarado;
    public bool EmUso { get => _emUso; private set => Set(ref _emUso, value); }

    public void AtualizarEmUso(ChaveApi? atual) => EmUso = atual is not null && atual.IdToken == Chave.IdToken;
}

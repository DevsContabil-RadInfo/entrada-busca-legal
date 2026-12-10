using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Services;
using EntradaBuscaLegal.ViewModels;
using EntradaBuscaLegal.Views;

namespace EntradaBuscaLegal;

/// <summary>Ponto de entrada do módulo: monta o ViewModel com as dependências certas para a configuração.</summary>
public static class ValidacaoFiscalModulo
{
    public static ValidacaoFiscalViewModel CriarViewModel(AppSettings settings)
    {
        var vm = CriarViewModelBase(settings);
        if (settings.NotaFixa) vm.DefinirNotaFixa(settings.CodLojaInicial, settings.NumeroNotaInicial);
        return vm;
    }

    private static ValidacaoFiscalViewModel CriarViewModelBase(AppSettings settings)
    {
        var chave = new ChaveApiAtual();

        // Fallback: token do appsettings.json, usado só se nenhuma chave de BL_CHAVE_API tiver sido escolhida.
        var chavePadrao = string.IsNullOrWhiteSpace(settings.Token)
            ? null
            : new ChaveApi(0, settings.Token.Trim(), settings.IsHomologacao ? ChaveApi.AmbienteHomologacao : ChaveApi.AmbienteProducao);

        if (settings.ModoDemonstracao)
            return new ValidacaoFiscalViewModel(new DemoNotaEntradaRepository(), new DemoBuscaLegalService(),
                new DemoChaveApiRepository(), new DemoHistoricoConsultaRepository(), chave, chavePadrao, modoDemonstracao: true);

        return new ValidacaoFiscalViewModel(
            new SqlNotaEntradaRepository(settings.ConnectionString),
            new BuscaLegalService(settings, chave),
            new SqlChaveApiRepository(settings.ConnectionString, settings.BancoBuscaLegal),
            new SqlHistoricoConsultaRepository(settings.ConnectionString, settings.BancoBuscaLegal),
            chave, chavePadrao);
    }

    /// <summary>Abre a tela em uma janela própria (uso a partir de outro sistema WPF).</summary>
    public static ValidacaoFiscalWindow AbrirJanela(AppSettings? settings = null)
    {
        var janela = new ValidacaoFiscalWindow(CriarViewModel(settings ?? AppSettings.Carregar()));
        janela.Show();
        return janela;
    }
}

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using EntradaBuscaLegal.ViewModels;

namespace EntradaBuscaLegal.Views;

/// <summary>
/// Tela de validação fiscal por nota de entrada. É um UserControl para poder ser hospedada
/// em qualquer janela/aba do sistema; o DataContext deve ser um ValidacaoFiscalViewModel.
/// </summary>
public partial class ValidacaoFiscalView : UserControl
{
    private ConfiguracoesViewModel? _config;

    public ValidacaoFiscalView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ConectarConfiguracoes();
    }

    private void GridItens_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GridItens.SelectedItem is { } item) GridItens.ScrollIntoView(item);
    }

    // PasswordBox não aceita binding: repassa o texto ao ViewModel e limpa quando o modal abre.
    private void TxtToken_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_config is not null) _config.TokenDigitado = TxtToken.Password;
    }

    private void FundoModal_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_config?.FecharCommand.CanExecute(null) == true) _config.FecharCommand.Execute(null);
    }

    private void ConectarConfiguracoes()
    {
        if (_config is not null) _config.PropertyChanged -= Config_PropertyChanged;
        _config = (DataContext as ValidacaoFiscalViewModel)?.Configuracoes;
        if (_config is not null) _config.PropertyChanged += Config_PropertyChanged;
    }

    private void Config_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_config is null) return;
        if (e.PropertyName == nameof(ConfiguracoesViewModel.TokenDigitado) && _config.TokenDigitado.Length == 0 && TxtToken.Password.Length > 0)
            TxtToken.Clear();
        if (e.PropertyName == nameof(ConfiguracoesViewModel.IsAberto) && _config.IsAberto)
            Dispatcher.BeginInvoke(() => TxtToken.Focus(), DispatcherPriority.Input);
    }
}

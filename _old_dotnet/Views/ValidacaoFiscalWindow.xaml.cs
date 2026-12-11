using System.Windows;
using EntradaBuscaLegal.ViewModels;

namespace EntradaBuscaLegal.Views;

public partial class ValidacaoFiscalWindow : Window
{
    public ValidacaoFiscalWindow(ValidacaoFiscalViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InicializarAsync();
    }
}

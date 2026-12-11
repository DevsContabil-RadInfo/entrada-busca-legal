using System.Windows;

namespace EntradaBuscaLegal;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            MainWindow = ValidacaoFiscalModulo.AbrirJanela(AppSettings.DaLinhaDeComando(e.Args));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Não foi possível iniciar a tela: {ex.Message}", "Validação Fiscal — Busca.Legal",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}

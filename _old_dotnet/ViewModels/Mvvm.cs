using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace EntradaBuscaLegal.ViewModels;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? nome = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));

    protected bool Set<T>(ref T campo, T valor, [CallerMemberName] string? nome = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return false;
        campo = valor;
        OnPropertyChanged(nome);
        return true;
    }
}

public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _executar;
    private readonly Func<object?, bool>? _podeExecutar;

    public RelayCommand(Action<object?> executar, Func<object?, bool>? podeExecutar = null)
    {
        _executar = executar;
        _podeExecutar = podeExecutar;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _podeExecutar?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _executar(parameter);
}

/// <summary>Comando assíncrono: fica desabilitado enquanto executa e não deixa exceções escaparem para o dispatcher.</summary>
public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _executar;
    private readonly Func<bool>? _podeExecutar;
    private bool _executando;

    public AsyncRelayCommand(Func<Task> executar, Func<bool>? podeExecutar = null)
    {
        _executar = executar;
        _podeExecutar = podeExecutar;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => !_executando && (_podeExecutar?.Invoke() ?? true);

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        _executando = true;
        CommandManager.InvalidateRequerySuggested();
        try { await _executar(); }
        finally
        {
            _executando = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}

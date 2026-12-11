using EntradaBuscaLegal.Models;

namespace EntradaBuscaLegal.Services;

public interface INotaEntradaRepository
{
    Task<IReadOnlyList<Loja>> ListarLojasAsync(CancellationToken cancellationToken);

    /// <summary>Busca a nota pelo número (a mais recente, se houver mais de uma) e seus itens. Null se não existir.</summary>
    Task<NotaEntrada?> BuscarNotaAsync(string codLoja, string numeroNf, CancellationToken cancellationToken);
}

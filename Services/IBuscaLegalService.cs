using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;

namespace EntradaBuscaLegal.Services;

public interface IBuscaLegalService
{
    string AmbienteRotulo { get; }

    /// <summary>
    /// Envia os itens da nota à Busca.Legal (uma chamada por NCM + origem) e devolve um resultado por grupo.
    /// Use <see cref="BuscaLegalService.ChaveGrupo"/> para ligar cada item ao seu resultado.
    /// </summary>
    Task<IReadOnlyList<ResultadoConsultaNcm>> ConsultarAsync(
        IReadOnlyList<ItemNota> itens,
        ParametrosConsulta parametros,
        IProgress<string>? progresso,
        CancellationToken cancellationToken);
}

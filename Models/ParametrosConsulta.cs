namespace EntradaBuscaLegal.Models;

/// <summary>Parâmetros da consulta Busca.Legal (mesmos campos do painel "Parâmetros da consulta").</summary>
public sealed record ParametrosConsulta
{
    public required string UfOrigem { get; init; }
    public required string UfDestino { get; init; }
    /// <summary>"0" = Saída, "1" = Entrada.</summary>
    public required string EntradaSaida { get; init; }
    public required string NatOp { get; init; }
    public required string Remetente { get; init; }
    public required string Destinatario { get; init; }
    /// <summary>Só se aplica quando EntradaSaida = "1".</summary>
    public string Finalidade { get; init; } = "";
    public string DataCalculo { get; init; } = DateTime.Today.ToString("yyyy-MM-dd");
    public int Consulta { get; init; } = 3;
}

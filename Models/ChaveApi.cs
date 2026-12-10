namespace EntradaBuscaLegal.Models;

/// <summary>Linha de BL_CHAVE_API. Ambiente: 1 = produção, 2 = homologação (mesma regra do projeto web).</summary>
public sealed record ChaveApi(int IdToken, string Token, byte Ambiente)
{
    public const byte AmbienteProducao = 1;
    public const byte AmbienteHomologacao = 2;

    public bool IsHomologacao => Ambiente == AmbienteHomologacao;
    public string RotuloAmbiente => IsHomologacao ? "Homologação" : "Produção";
    public string TokenMascarado => Mascarar(Token);
    public string Descricao => IdToken > 0 ? $"#{IdToken} · {RotuloAmbiente} · {TokenMascarado}" : $"{RotuloAmbiente} · {TokenMascarado}";

    public static string Mascarar(string token)
    {
        var texto = token.Trim();
        if (texto.Length == 0) return "—";
        if (texto.Length <= 8) return "••••••••";
        return $"••••{texto[^4..]}";
    }
}

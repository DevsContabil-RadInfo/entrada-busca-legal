using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using EntradaBuscaLegal.Models.Api;

namespace EntradaBuscaLegal.Services;

/// <summary>JSON de envio/retorno sem o token da API (para tela e para BL_JSON_ENTRADAS).</summary>
public static class JsonSeguro
{
    public const string TokenOculto = "***";

    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Envio(BuscaLegalRequest request)
    {
        var node = JsonSerializer.SerializeToNode(request)!;
        return OcultarToken(node).ToJsonString(Opcoes);
    }

    /// <summary>Retorno da API com qualquer campo "token" mascarado (o t2_direto devolve o token dentro de "param").</summary>
    public static string? Retorno(BuscaLegalResponse? response)
    {
        if (response is null) return null;
        if (response.Json is null) return response.Raw.Length == 0 ? null : response.Raw;
        return OcultarToken(response.Json.DeepClone()).ToJsonString(Opcoes);
    }

    private static JsonNode OcultarToken(JsonNode node)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var chave in obj.Select(p => p.Key).ToList())
                {
                    if (string.Equals(chave, "token", StringComparison.OrdinalIgnoreCase)) obj[chave] = TokenOculto;
                    else if (obj[chave] is { } filho) OcultarToken(filho);
                }
                break;
            case JsonArray arr:
                foreach (var filho in arr) if (filho is not null) OcultarToken(filho);
                break;
        }
        return node;
    }
}

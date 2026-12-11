using System.Text.Json.Nodes;

namespace EntradaBuscaLegal.Models.Api;

/// <summary>
/// Retorno do t2_direto. O conteúdo varia por NCM/tributo, então os blocos
/// regra_atual / regra_reforma ficam como JsonObject e são lidos pelo BuscaLegalRespostaParser.
/// </summary>
public sealed class BuscaLegalResponse
{
    public int HttpStatus { get; init; }
    public bool HttpOk { get; init; }
    public string Raw { get; init; } = "";
    public JsonNode? Json { get; init; }

    /// <summary>Aceita tanto { data: { regra_atual } } quanto { regra_atual } na raiz.</summary>
    public JsonObject? Data => Json is JsonObject envelope ? envelope["data"] as JsonObject ?? envelope : null;
    public JsonObject? RegraAtual => Data?["regra_atual"] as JsonObject;
    public JsonObject? RegraReforma => Data?["regra_reforma"] as JsonObject;
    public bool TemRegras => RegraAtual is not null || RegraReforma is not null;
    public int CreditosConsumidos => int.TryParse(Services.JsonTexto.De(Data?["creditos_consumidos"]), out var n) ? n : 0;

    /// <summary>Mensagem de erro/aviso devolvida pela API, quando houver.</summary>
    public string Mensagem
    {
        get
        {
            foreach (var obj in new[] { Data, Json as JsonObject })
            {
                if (obj is null) continue;
                foreach (var chave in new[] { "erro", "error", "mensagem", "message", "detail", "msg" })
                {
                    var texto = Services.JsonTexto.De(obj[chave]).Trim();
                    if (texto.Length > 0) return texto;
                }
            }
            return Json is null ? Raw.Trim() : "";
        }
    }
}

/// <summary>Resultado da chamada de um item da nota.</summary>
public sealed class ResultadoConsultaNcm
{
    public required string Chave { get; init; }
    public required string Ncm { get; init; }
    public required string Origem { get; init; }
    public BuscaLegalRequest? Request { get; init; }
    public BuscaLegalResponse? Response { get; init; }
    public string? Erro { get; init; }
    /// <summary>Não chegou a ser consultado porque o usuário cancelou (não é gravado no histórico).</summary>
    public bool Cancelado { get; init; }
    public int? DuracaoMs { get; set; }
    public bool Sucesso => Erro is null && Response is { HttpOk: true, TemRegras: true };
}

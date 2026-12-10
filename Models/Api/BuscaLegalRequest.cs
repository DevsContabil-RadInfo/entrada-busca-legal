using System.Text.Json.Serialization;

namespace EntradaBuscaLegal.Models.Api;

/// <summary>Payload do endpoint t2_direto (espelho de BuscaLegalPayload em lib/busca-legal-payload.ts).</summary>
public sealed class BuscaLegalRequest
{
    [JsonPropertyName("token")] public string Token { get; set; } = "";
    [JsonPropertyName("cean")] public string Cean { get; set; } = "";
    [JsonPropertyName("ncm")] public string Ncm { get; set; } = "";
    [JsonPropertyName("ex_tipi")] public string ExTipi { get; set; } = "";
    [JsonPropertyName("origem")] public int Origem { get; set; }
    [JsonPropertyName("descricao")] public string Descricao { get; set; } = "";
    [JsonPropertyName("uf_origem")] public string UfOrigem { get; set; } = "";
    [JsonPropertyName("uf_destino")] public string UfDestino { get; set; } = "";
    [JsonPropertyName("entrada_saida")] public int EntradaSaida { get; set; }
    [JsonPropertyName("nat_op")] public int NatOp { get; set; }
    [JsonPropertyName("remetente")] public string Remetente { get; set; } = "";
    [JsonPropertyName("destinatario")] public string Destinatario { get; set; } = "";
    [JsonPropertyName("cest")] public string Cest { get; set; } = "";
    [JsonPropertyName("data_calculo")] public string DataCalculo { get; set; } = "";
    /// <summary>1 = busca automática do EAN/GTIN em bases externas e uso de IA na descrição (manual T2).</summary>
    [JsonPropertyName("autoconfig")] public int Autoconfig { get; set; } = 1;

    [JsonPropertyName("finalidade")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Finalidade { get; set; }

    [JsonPropertyName("consulta")] public int Consulta { get; set; } = 3;
}

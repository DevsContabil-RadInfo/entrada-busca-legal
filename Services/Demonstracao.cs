using System.Text.Json;
using System.Text.Json.Nodes;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;

namespace EntradaBuscaLegal.Services;

/// <summary>
/// Dados fictícios para abrir a tela sem banco nem token (appsettings: "ModoDemonstracao": true).
/// Não usar em produção: a tela mostra o selo "Demonstração" enquanto estiver ativo.
/// </summary>
public sealed class DemoNotaEntradaRepository : INotaEntradaRepository
{
    public Task<IReadOnlyList<Loja>> ListarLojasAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Loja>>(new[]
        {
            new Loja("1", "Loja Demonstração Centro", "SP"),
            new Loja("2", "Loja Demonstração Filial", "MG"),
        });

    public async Task<NotaEntrada?> BuscarNotaAsync(string codLoja, string numeroNf, CancellationToken ct)
    {
        await Task.Delay(350, ct);
        return new NotaEntrada
        {
            CodEntrada = "9001",
            CodLoja = codLoja,
            NumeroNf = numeroNf,
            Fornecedor = "Distribuidora Exemplo Ltda",
            UfOrigem = "PR",
            UfDestino = codLoja == "2" ? "MG" : "SP",
            SegmentoDestinatario = "140",
            Itens = new[]
            {
                new ItemNota("1", "1001", "7890000000017", "ARROZ TIPO 1 5KG", "10063021", "0") { Rad = new("000001", "000", "Tributação integral", "Tributação integral - 000001") },
                new ItemNota("2", "1002", "7890000000024", "FEIJAO CARIOCA 1KG", "07133399", "0") { Rad = new("200003", "200", "Alíquota reduzida", "Redução de 60% - 200003") },
                new ItemNota("3", "1003", "7890000000031", "AZEITE EXTRA VIRGEM 500ML", "15091000", "2") { Rad = new("") },
                new ItemNota("4", "1004", "7890000000048", "REFRIGERANTE COLA 2L", "22021000", "0") { Rad = new("000001", "000", "Tributação integral", "Tributação integral - 000001") },
                new ItemNota("5", "1005", "7890000000055", "SABAO EM PO 1KG", "34022000", "0") { Rad = new("000001", "000", "Tributação integral", "Tributação integral - 000001") },
                new ItemNota("6", "1006", "7890000000062", "ARROZ PARBOILIZADO 5KG", "10063021", "0") { Rad = new("000001", "000", "Tributação integral", "Tributação integral - 000001") },
                new ItemNota("7", "1007", "", "PRODUTO SEM NCM CADASTRADO", "", "0"),
            },
        };
    }
}

public sealed class DemoBuscaLegalService : IBuscaLegalService
{
    public string AmbienteRotulo => "Demonstração";

    public async Task<IReadOnlyList<ResultadoConsultaNcm>> ConsultarAsync(
        IReadOnlyList<ItemNota> itens, ParametrosConsulta parametros, IProgress<string>? progresso, CancellationToken ct)
    {
        var requisicoes = BuscaLegalService.MontarRequisicoes(itens, parametros, "DEMO");
        var resultados = new List<ResultadoConsultaNcm>();
        var i = 0;
        foreach (var (chave, request) in requisicoes)
        {
            progresso?.Report($"Enviando itens à Busca.Legal… {++i}/{requisicoes.Count}");
            try { await Task.Delay(220, ct); }
            catch (OperationCanceledException)
            {
                resultados.Add(new ResultadoConsultaNcm { Chave = chave, Ncm = request.Ncm, Origem = request.Origem.ToString(), Request = request, Erro = "Consulta cancelada.", Cancelado = true });
                continue;
            }
            var json = MontarRetorno(request);
            resultados.Add(new ResultadoConsultaNcm
            {
                Chave = chave, Ncm = request.Ncm, Origem = request.Origem.ToString(), Request = request,
                Response = new BuscaLegalResponse { HttpStatus = 200, HttpOk = true, Json = json, Raw = json.ToJsonString() }, DuracaoMs = 220,
            });
        }
        return resultados;
    }

    /// <summary>Retorno no formato real do t2_direto (consulta 3), baseado no exemplo do Swagger da Busca.Legal.</summary>
    private static JsonNode MontarRetorno(BuscaLegalRequest r)
    {
        // O NCM 22021000 volta "reclassificado" para exercitar o alerta de divergência na aba Produto / NCM.
        var ncm = r.Ncm == "22021000" ? "22021090" : r.Ncm;
        var texto = $$"""
        {
          "redirect": false, "url": "", "consulta": true,
          "regra_atual": {
            "icms": { "cfop": "5405", "cfop_entrada": "1401", "cest": "1706201", "cst": "60", "aliquota_cf": "18.0000",
                      "vigencia_de": "01/05/2026", "vigencia_ate": "31/03/2027", "dispositivo_legal": "RICMS/SP, art313W",
                      "inf_adicionais": "RICMS/SP, art313W", "hash_retorno": "demo" },
            "credito_icms": { "indicador_credito": "0", "cst_entrada": "60", "vigencia_de": "01/01/2001",
                              "dispositivo_legal": "RICMS/SP, art 59, art61, art272" },
            "ipi": { "cst": "53", "cenq": "999", "generico": "ipi_equiparado=1;ipi_cenq=999", "vigencia_de": "01/05/2015",
                     "dispositivo_legal": "LF 13097/2015, art18", "inf_adicionais": "LF 13097/2015, art18", "hash_retorno": "demo" },
            "credito_ipi": { "indicador_credito": "0", "cst_entrada": "49" },
            "pis": { "cst": "01", "bc_composicao": "2", "aliquota": "1.6500", "vigencia_de": "01/12/2002", "vigencia_ate": "31/12/2026",
                     "dispositivo_legal": "LF 10637/2002, art1. LF 10637/2002, art2", "hash_retorno": "demo" },
            "credito_pis": { "indicador_credito": "1", "cst_entrada": "50", "percentual_credito": "100.0000", "vigencia_de": "01/12/2002",
                             "vigencia_ate": "31/12/2026", "dispositivo_legal": "LF 10637/2002, art3, incI" },
            "cofins": { "cst": "01", "bc_composicao": "2", "aliquota": "7.6000", "vigencia_de": "01/02/2004", "vigencia_ate": "31/12/2026",
                        "dispositivo_legal": "LF 10833/2003, art1. LF 10833/2003, art2", "hash_retorno": "demo" },
            "credito_cofins": { "indicador_credito": "1", "cst_entrada": "50", "percentual_credito": "100.0000", "vigencia_de": "01/02/2004",
                                "vigencia_ate": "31/12/2026", "dispositivo_legal": "LF 10833/2003, art3, incI" },
            "cod_prod": "NCM_{{ncm}}-0", "NCM": "{{ncm}}", "ex_tipi": "", "EAN": "{{r.Cean}}", "cean14": "", "cean14_med": "", "flag_medicamento": ""
          },
          "regra_reforma": {
            "IBSUF": { "cst": "000 - Operação Tributável com Alíquota Básica", "cClassTrib": "000001 - Situações tributadas integralmente pelo IBS e CBS.",
                       "bc_composicao": "Valor da operação sem tributos:  vBC = (qTrib * vUnTrib) + vFrete + vSeg - vDesc + vOutro - vPIS - vCOFINS - vICMS",
                       "pIBSUF": "0.10", "adRemIBSUF": "", "unidade": "", "pCredPres": "", "pDif": "", "pRedAliq": "", "pAliqEfet": "",
                       "gDeson": { "CST_trib": "", "cClassTrib_trib": "", "pAliq": "" },
                       "vigencia_de": "2026-01-01", "vigencia_ate": "2026-12-31", "dispositivo_legal": "Art. 343 da LC 214/2025",
                       "inf_adicionais": "", "observacoes": "", "generico": "" },
            "IBSMun": { "cst": "000 - Operação Tributável com Alíquota Básica", "cClassTrib": "000001 - Situações tributadas integralmente pelo IBS e CBS.",
                        "pIBSMun": "0.00", "vigencia_de": "2026-01-01", "vigencia_ate": "2026-12-31", "dispositivo_legal": "Art. 344 da LC 214/2025",
                        "gDeson": { "CST_trib": "", "cClassTrib_trib": "", "pAliq": "" } },
            "CBS": { "cst": "000 - Operação Tributável com Alíquota Básica", "cClassTrib": "000001 - Situações tributadas integralmente pelo IBS e CBS.",
                     "pCBS": "0.90", "vigencia_de": "2026-01-01", "vigencia_ate": "2026-12-31", "dispositivo_legal": "Art. 346 da LC 214/2025",
                     "gDeson": { "CST_trib": "", "cClassTrib_trib": "", "pAliq": "" } },
            "IS": { "cst": "2 - Não ocorrência do Fato Gerador", "cClassTrib": "", "pIS": "" },
            "IPI": { "cst": "53 - Saída Não Tributada", "cenq": "", "pIPI": "" },
            "mensagem": "Sugestão de regra tributária (modo demonstração, valores do exemplo do Swagger).",
            "cfop": "", "cfop_entrada": "", "cest": "", "cod_prod": "", "NCM": "{{ncm}}", "ex_tipi": "", "EAN": "", "cean14": ""
          },
          "creditos_consumidos": 1
        }
        """;
        return JsonNode.Parse(texto)!;
    }
}

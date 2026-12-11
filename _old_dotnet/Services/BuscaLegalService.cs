using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using EntradaBuscaLegal.Models;
using EntradaBuscaLegal.Models.Api;

namespace EntradaBuscaLegal.Services;

/// <summary>Cliente do endpoint t2_direto (porta de lib/busca-legal-client.ts + busca-legal-payload.ts).</summary>
public sealed class BuscaLegalService : IBuscaLegalService
{
    public const string UrlProducao = "https://api.busca.legal/portal/t2/v2/t2_direto";
    public const string UrlHomologacao = "http://busca.legal/portal/t2/v2/t2_direto";

    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AppSettings _settings;
    private readonly ChaveApiAtual _chave;

    public BuscaLegalService(AppSettings settings, ChaveApiAtual chave)
    {
        _settings = settings;
        _chave = chave;
    }

    public string AmbienteRotulo => _chave.IsHomologacao ? "Homologação" : "Produção";
    private string Url => _chave.IsHomologacao ? UrlHomologacao : UrlProducao;

    /// <summary>Origem da mercadoria vem de cada item da nota (ItensEntrada.OrigemMercadoria); vazia ou inválida = 0 (Nacional).</summary>
    public static string OrigemDoItem(ItemNota item, ParametrosConsulta parametros)
    {
        var origem = item.Origem.Trim();
        return origem.Length == 1 && origem[0] is >= '0' and <= '8' ? origem : "0";
    }

    /// <summary>Identifica o item da nota ao qual o resultado pertence (uma requisição por item).</summary>
    public static string ChaveGrupo(ItemNota item, ParametrosConsulta parametros) => $"{item.NumeroItem}|{item.CodProd}";

    /// <summary>cean só é enviado quando Barra1 tem formato de GTIN (8, 12, 13 ou 14 dígitos); código interno vai vazio.</summary>
    public static string CeanDoItem(ItemNota item)
    {
        var barra = item.Barra1.Trim();
        return barra.All(char.IsDigit) && barra.Length is 8 or 12 or 13 or 14 ? barra : "";
    }

    /// <summary>Uma requisição por item da nota (itens sem NCM não são enviados).</summary>
    public static IReadOnlyList<(string Chave, BuscaLegalRequest Request)> MontarRequisicoes(
        IReadOnlyList<ItemNota> itens, ParametrosConsulta p, string token)
    {
        return itens
            .Where(i => i.NcmDigitos.Length > 0)
            .Select(item =>
            {
                var request = new BuscaLegalRequest
                {
                    Token = token,
                    Cean = CeanDoItem(item),
                    Ncm = item.NcmDigitos,
                    Descricao = item.Descricao.Trim(),
                    Origem = int.Parse(OrigemDoItem(item, p)),
                    UfOrigem = p.UfOrigem.Trim().ToUpperInvariant(),
                    UfDestino = p.UfDestino.Trim().ToUpperInvariant(),
                    EntradaSaida = int.TryParse(p.EntradaSaida, out var es) ? es : 1,
                    NatOp = int.TryParse(p.NatOp, out var nat) ? nat : 0,
                    Remetente = p.Remetente.Trim(),
                    Destinatario = p.Destinatario.Trim(),
                    DataCalculo = p.DataCalculo,
                    Finalidade = p.EntradaSaida == "1" && int.TryParse(p.Finalidade, out var fin) ? fin : null,
                    Consulta = p.Consulta,
                };
                return (ChaveGrupo(item, p), request);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<ResultadoConsultaNcm>> ConsultarAsync(
        IReadOnlyList<ItemNota> itens, ParametrosConsulta parametros,
        IProgress<string>? progresso, CancellationToken cancellationToken)
    {
        if (!_chave.Definida)
            throw new InvalidOperationException("Nenhuma chave de API selecionada. Clique na engrenagem (⚙) para informar ou escolher uma chave.");

        var requisicoes = MontarRequisicoes(itens, parametros, _chave.Token.Trim());
        var total = requisicoes.Count;
        var concluidas = 0;
        progresso?.Report($"Enviando itens à Busca.Legal… 0/{total}");

        using var semaforo = new SemaphoreSlim(_settings.ConsultasSimultaneas);
        var tarefas = requisicoes.Select(async r =>
        {
            try { await semaforo.WaitAsync(cancellationToken); }
            catch (OperationCanceledException) { return Cancelado(r.Chave, r.Request); }
            try
            {
                var cronometro = System.Diagnostics.Stopwatch.StartNew();
                var resultado = await EnviarAsync(r.Chave, r.Request, cancellationToken);
                resultado.DuracaoMs = (int)cronometro.ElapsedMilliseconds;
                return resultado;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return Cancelado(r.Chave, r.Request);
            }
            finally
            {
                semaforo.Release();
                progresso?.Report($"Enviando itens à Busca.Legal… {Interlocked.Increment(ref concluidas)}/{total}");
            }
        });

        return await Task.WhenAll(tarefas);
    }

    private async Task<ResultadoConsultaNcm> EnviarAsync(string chave, BuscaLegalRequest request, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(_settings.TimeoutSegundos));

        try
        {
            using var resposta = await Http.PostAsJsonAsync(Url, request, JsonOptions, cts.Token);
            var raw = await resposta.Content.ReadAsStringAsync(cts.Token);
            JsonNode? json = null;
            try { json = JsonNode.Parse(raw); } catch (JsonException) { /* retorno não-JSON: fica em Raw */ }

            var response = new BuscaLegalResponse
            {
                HttpStatus = (int)resposta.StatusCode,
                HttpOk = resposta.IsSuccessStatusCode,
                Raw = raw,
                Json = json,
            };

            string? erro = null;
            if (!response.HttpOk)
                erro = $"HTTP {response.HttpStatus}: {Resumir(response.Mensagem)}";
            else if (!response.TemRegras)
                erro = response.Mensagem.Length > 0 ? Resumir(response.Mensagem) : "Retorno sem regra_atual / regra_reforma.";

            return new ResultadoConsultaNcm { Chave = chave, Ncm = request.Ncm, Origem = request.Origem.ToString(), Request = request, Response = response, Erro = erro };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return Falha(chave, request, $"Tempo limite de {_settings.TimeoutSegundos}s excedido.");
        }
        catch (HttpRequestException ex)
        {
            return Falha(chave, request, $"Não foi possível conectar à Busca.Legal: {ex.Message}");
        }
    }

    private static ResultadoConsultaNcm Falha(string chave, BuscaLegalRequest request, string erro) =>
        new() { Chave = chave, Ncm = request.Ncm, Origem = request.Origem.ToString(), Request = request, Erro = erro };

    /// <summary>Cancelado pelo usuário: o que já voltou continua sendo devolvido (e gravado).</summary>
    private static ResultadoConsultaNcm Cancelado(string chave, BuscaLegalRequest request) =>
        new() { Chave = chave, Ncm = request.Ncm, Origem = request.Origem.ToString(), Request = request, Erro = "Consulta cancelada.", Cancelado = true };

    private static string Resumir(string texto) => texto.Length > 300 ? texto[..300] + "…" : texto;
}

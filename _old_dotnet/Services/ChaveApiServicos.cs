using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using EntradaBuscaLegal.Models;

namespace EntradaBuscaLegal.Services;

/// <summary>Chave de API em uso nesta execução (lida pelo BuscaLegalService a cada envio).</summary>
public sealed class ChaveApiAtual
{
    public ChaveApi? Chave { get; private set; }
    public string Token => Chave?.Token ?? "";
    public bool IsHomologacao => Chave?.IsHomologacao ?? false;
    public bool Definida => Token.Length > 0;

    public event EventHandler? Alterada;

    public void Definir(ChaveApi? chave)
    {
        Chave = chave;
        Alterada?.Invoke(this, EventArgs.Empty);
    }
}

public interface IChaveApiRepository
{
    Task<IReadOnlyList<ChaveApi>> ListarAsync(CancellationToken ct);
    Task<ChaveApi?> BuscarPorIdAsync(int idToken, CancellationToken ct);
    /// <summary>Grava a chave (ou devolve a existente, se o mesmo token/ambiente já estiver cadastrado).</summary>
    Task<ChaveApi> GravarAsync(string token, byte ambiente, CancellationToken ct);
}

/// <summary>Leitura/gravação em [banco].[dbo].[BL_CHAVE_API], usando a mesma conexão do RAD.</summary>
public sealed class SqlChaveApiRepository : IChaveApiRepository
{
    private readonly string _connectionString;
    private readonly string _tabela;

    public SqlChaveApiRepository(string connectionString, string bancoBuscaLegal)
    {
        if (!Regex.IsMatch(bancoBuscaLegal, "^[A-Za-z0-9_]+$"))
            throw new InvalidOperationException($"Nome de banco inválido em BancoBuscaLegal: '{bancoBuscaLegal}'.");
        _connectionString = connectionString;
        _tabela = $"[{bancoBuscaLegal}].[dbo].[BL_CHAVE_API]";
    }

    public async Task<IReadOnlyList<ChaveApi>> ListarAsync(CancellationToken ct)
    {
        await using var conn = await AbrirAsync(ct);
        await using var cmd = new SqlCommand($"SELECT IdToken, Token, Ambiente FROM {_tabela} ORDER BY IdToken DESC", conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var chaves = new List<ChaveApi>();
        while (await reader.ReadAsync(ct)) chaves.Add(Ler(reader));
        return chaves;
    }

    public async Task<ChaveApi?> BuscarPorIdAsync(int idToken, CancellationToken ct)
    {
        await using var conn = await AbrirAsync(ct);
        await using var cmd = new SqlCommand($"SELECT IdToken, Token, Ambiente FROM {_tabela} WHERE IdToken = @id", conn);
        cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = idToken;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Ler(reader) : null;
    }

    public async Task<ChaveApi> GravarAsync(string token, byte ambiente, CancellationToken ct)
    {
        token = token.Trim();
        if (token.Length == 0) throw new InvalidOperationException("Informe o token antes de salvar.");
        if (ambiente is not (ChaveApi.AmbienteProducao or ChaveApi.AmbienteHomologacao))
            throw new InvalidOperationException("Ambiente inválido. Use 1 (produção) ou 2 (homologação).");

        var sql = $"""
            DECLARE @id INT = (SELECT TOP 1 IdToken FROM {_tabela} WHERE Token = @token AND Ambiente = @ambiente ORDER BY IdToken DESC);
            IF @id IS NULL
            BEGIN
                INSERT INTO {_tabela} (Token, Ambiente) VALUES (@token, @ambiente);
                SET @id = CAST(SCOPE_IDENTITY() AS INT);
            END
            SELECT @id;
            """;

        await using var conn = await AbrirAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@token", System.Data.SqlDbType.VarChar, -1).Value = token;
        cmd.Parameters.Add("@ambiente", System.Data.SqlDbType.TinyInt).Value = ambiente;
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
        return new ChaveApi(id, token, ambiente);
    }

    private static ChaveApi Ler(SqlDataReader r) =>
        new(Convert.ToInt32(r["IdToken"]), Convert.ToString(r["Token"])?.Trim() ?? "",
            Convert.ToByte(r["Ambiente"]) == ChaveApi.AmbienteHomologacao ? ChaveApi.AmbienteHomologacao : ChaveApi.AmbienteProducao);

    private async Task<SqlConnection> AbrirAsync(CancellationToken ct)
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return conn;
    }
}

public sealed class DemoChaveApiRepository : IChaveApiRepository
{
    private readonly List<ChaveApi> _chaves = new()
    {
        new ChaveApi(2, "demo-homologacao-0000-9f2a", ChaveApi.AmbienteHomologacao),
        new ChaveApi(1, "demo-producao-0000-71bc", ChaveApi.AmbienteProducao),
    };

    public Task<IReadOnlyList<ChaveApi>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChaveApi>>(_chaves.OrderByDescending(c => c.IdToken).ToList());

    public Task<ChaveApi?> BuscarPorIdAsync(int idToken, CancellationToken ct) =>
        Task.FromResult(_chaves.FirstOrDefault(c => c.IdToken == idToken));

    public Task<ChaveApi> GravarAsync(string token, byte ambiente, CancellationToken ct)
    {
        token = token.Trim();
        if (token.Length == 0) throw new InvalidOperationException("Informe o token antes de salvar.");
        var existente = _chaves.FirstOrDefault(c => c.Token == token && c.Ambiente == ambiente);
        if (existente is not null) return Task.FromResult(existente);
        var nova = new ChaveApi(_chaves.Max(c => c.IdToken) + 1, token, ambiente);
        _chaves.Add(nova);
        return Task.FromResult(nova);
    }
}

/// <summary>Guarda só o IdToken escolhido (nunca o token) em %LocalAppData%\EntradaBuscaLegal\preferencias.json.</summary>
public static class PreferenciasLocais
{
    private static string Caminho => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EntradaBuscaLegal", "preferencias.json");

    public static int? LerIdChave()
    {
        try
        {
            if (!File.Exists(Caminho)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(Caminho));
            return doc.RootElement.TryGetProperty("IdChaveApi", out var id) && id.TryGetInt32(out var v) && v > 0 ? v : null;
        }
        catch (Exception) { return null; }
    }

    public static void GravarIdChave(int? idToken)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Caminho)!);
            File.WriteAllText(Caminho, JsonSerializer.Serialize(new { IdChaveApi = idToken }));
        }
        catch (Exception) { /* preferência é conveniência; falha não impede o uso */ }
    }
}

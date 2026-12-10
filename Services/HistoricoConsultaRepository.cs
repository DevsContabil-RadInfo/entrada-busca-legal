using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace EntradaBuscaLegal.Services;

/// <summary>Uma linha de BL_JSON_ENTRADAS (um envio de um item à Busca.Legal).</summary>
public sealed class RegistroConsulta
{
    public long Id { get; set; }
    public required string CodLoja { get; init; }
    public required string CodEntrada { get; init; }
    public required string ItemNota { get; init; }
    public string CodProd { get; init; } = "";
    public string Ncm { get; init; } = "";
    public int? IdToken { get; init; }
    public byte Ambiente { get; init; } = 1;
    public DateTime DataEnvio { get; init; } = DateTime.Now;
    public int? DuracaoMs { get; init; }
    public int? HttpStatus { get; init; }
    public bool Sucesso { get; init; }
    public string? MensagemErro { get; init; }
    public int? CreditosConsumidos { get; init; }
    /// <summary>Sempre com o token mascarado.</summary>
    public required string JsonEnvio { get; init; }
    public string? JsonRetorno { get; init; }
    public bool Validado { get; set; }
}

/// <summary>Histórico de envios: cada consulta gera um registro novo (nunca substitui o anterior).</summary>
public interface IHistoricoConsultaRepository
{
    /// <summary>Insere os registros e preenche o Id de cada um.</summary>
    Task GravarAsync(IReadOnlyList<RegistroConsulta> registros, CancellationToken ct);

    /// <summary>Último envio de cada item da nota (chave = ItemNota).</summary>
    Task<IReadOnlyDictionary<string, RegistroConsulta>> UltimosPorNotaAsync(string codLoja, string codEntrada, CancellationToken ct);

    Task MarcarValidadoAsync(long id, bool validado, string usuario, CancellationToken ct);
}

public sealed class SqlHistoricoConsultaRepository : IHistoricoConsultaRepository
{
    private readonly string _connectionString;
    private readonly string _tabela;

    public SqlHistoricoConsultaRepository(string connectionString, string bancoBuscaLegal)
    {
        if (!Regex.IsMatch(bancoBuscaLegal, "^[A-Za-z0-9_]+$"))
            throw new InvalidOperationException($"Nome de banco inválido em BancoBuscaLegal: '{bancoBuscaLegal}'.");
        _connectionString = connectionString;
        _tabela = $"[{bancoBuscaLegal}].[dbo].[BL_JSON_ENTRADAS]";
    }

    public async Task GravarAsync(IReadOnlyList<RegistroConsulta> registros, CancellationToken ct)
    {
        if (registros.Count == 0) return;
        var sql = $"""
            INSERT INTO {_tabela}
                (CodLoja, Cod_Entrada, ItemNota, CodProd, NCM, IdToken, Ambiente, DuracaoMs, HttpStatus,
                 Sucesso, MensagemErro, CreditosConsumidos, JsonEnvio, JsonRetorno)
            OUTPUT INSERTED.Id, INSERTED.DataEnvio
            VALUES
                (@CodLoja, @Cod_Entrada, @ItemNota, @CodProd, @NCM, @IdToken, @Ambiente, @DuracaoMs, @HttpStatus,
                 @Sucesso, @MensagemErro, @CreditosConsumidos, @JsonEnvio, @JsonRetorno);
            """;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        foreach (var r in registros)
        {
            await using var cmd = new SqlCommand(sql, conn, tx);
            // Ids do RAD vão como texto: o SQL Server converte para o tipo da coluna (INT ou VARCHAR).
            cmd.Parameters.Add("@CodLoja", SqlDbType.VarChar, 20).Value = r.CodLoja;
            cmd.Parameters.Add("@Cod_Entrada", SqlDbType.VarChar, 30).Value = r.CodEntrada;
            cmd.Parameters.Add("@ItemNota", SqlDbType.VarChar, 20).Value = r.ItemNota;
            cmd.Parameters.Add("@CodProd", SqlDbType.VarChar, 20).Value = Nulo(r.CodProd);
            cmd.Parameters.Add("@NCM", SqlDbType.VarChar, 10).Value = Nulo(r.Ncm);
            cmd.Parameters.Add("@IdToken", SqlDbType.Int).Value = r.IdToken is > 0 ? r.IdToken : DBNull.Value;
            cmd.Parameters.Add("@Ambiente", SqlDbType.TinyInt).Value = r.Ambiente;
            cmd.Parameters.Add("@DuracaoMs", SqlDbType.Int).Value = (object?)r.DuracaoMs ?? DBNull.Value;
            cmd.Parameters.Add("@HttpStatus", SqlDbType.SmallInt).Value = (object?)r.HttpStatus ?? DBNull.Value;
            cmd.Parameters.Add("@Sucesso", SqlDbType.Bit).Value = r.Sucesso;
            cmd.Parameters.Add("@MensagemErro", SqlDbType.NVarChar, 1000).Value = r.MensagemErro is { Length: > 0 } m ? (m.Length > 1000 ? m[..1000] : m) : DBNull.Value;
            cmd.Parameters.Add("@CreditosConsumidos", SqlDbType.Int).Value = (object?)r.CreditosConsumidos ?? DBNull.Value;
            cmd.Parameters.Add("@JsonEnvio", SqlDbType.NVarChar, -1).Value = r.JsonEnvio;
            cmd.Parameters.Add("@JsonRetorno", SqlDbType.NVarChar, -1).Value = Nulo(r.JsonRetorno);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct)) r.Id = Convert.ToInt64(reader[0]);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, RegistroConsulta>> UltimosPorNotaAsync(string codLoja, string codEntrada, CancellationToken ct)
    {
        var sql = $"""
            SELECT Id, CodLoja, Cod_Entrada, ItemNota, CodProd, NCM, IdToken, Ambiente, DataEnvio, DuracaoMs, HttpStatus,
                   Sucesso, MensagemErro, CreditosConsumidos, JsonEnvio, JsonRetorno, Validado
            FROM (
                SELECT *, ROW_NUMBER() OVER (PARTITION BY ItemNota ORDER BY Id DESC) AS rn
                FROM {_tabela}
                WHERE CodLoja = @CodLoja AND Cod_Entrada = @Cod_Entrada
            ) x
            WHERE x.rn = 1
            """;

        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@CodLoja", SqlDbType.VarChar, 20).Value = codLoja;
        cmd.Parameters.Add("@Cod_Entrada", SqlDbType.VarChar, 30).Value = codEntrada;
        await using var r = await cmd.ExecuteReaderAsync(ct);

        var ultimos = new Dictionary<string, RegistroConsulta>();
        while (await r.ReadAsync(ct))
        {
            var registro = new RegistroConsulta
            {
                Id = Convert.ToInt64(r["Id"]),
                CodLoja = Texto(r["CodLoja"]),
                CodEntrada = Texto(r["Cod_Entrada"]),
                ItemNota = Texto(r["ItemNota"]),
                CodProd = Texto(r["CodProd"]),
                Ncm = Texto(r["NCM"]),
                IdToken = r["IdToken"] is DBNull ? null : Convert.ToInt32(r["IdToken"]),
                Ambiente = Convert.ToByte(r["Ambiente"]),
                DataEnvio = Convert.ToDateTime(r["DataEnvio"]),
                DuracaoMs = r["DuracaoMs"] is DBNull ? null : Convert.ToInt32(r["DuracaoMs"]),
                HttpStatus = r["HttpStatus"] is DBNull ? null : Convert.ToInt32(r["HttpStatus"]),
                Sucesso = Convert.ToBoolean(r["Sucesso"]),
                MensagemErro = r["MensagemErro"] is DBNull ? null : Texto(r["MensagemErro"]),
                CreditosConsumidos = r["CreditosConsumidos"] is DBNull ? null : Convert.ToInt32(r["CreditosConsumidos"]),
                JsonEnvio = Texto(r["JsonEnvio"]),
                JsonRetorno = r["JsonRetorno"] is DBNull ? null : Convert.ToString(r["JsonRetorno"]),
                Validado = Convert.ToBoolean(r["Validado"]),
            };
            ultimos[registro.ItemNota] = registro;
        }
        return ultimos;
    }

    public async Task MarcarValidadoAsync(long id, bool validado, string usuario, CancellationToken ct)
    {
        var sql = $"""
            UPDATE {_tabela}
            SET Validado = @Validado,
                DataValidacao = CASE WHEN @Validado = 1 THEN SYSDATETIME() END,
                UsuarioValidacao = CASE WHEN @Validado = 1 THEN @Usuario END
            WHERE Id = @Id
            """;
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
        cmd.Parameters.Add("@Validado", SqlDbType.Bit).Value = validado;
        cmd.Parameters.Add("@Usuario", SqlDbType.VarChar, 50).Value = usuario.Length > 50 ? usuario[..50] : usuario;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static object Nulo(string? valor) => string.IsNullOrWhiteSpace(valor) ? DBNull.Value : valor;
    private static string Texto(object? valor) => valor is null or DBNull ? "" : Convert.ToString(valor)?.Trim() ?? "";
}

/// <summary>Histórico em memória para o modo demonstração.</summary>
public sealed class DemoHistoricoConsultaRepository : IHistoricoConsultaRepository
{
    private readonly List<RegistroConsulta> _registros = new();

    public Task GravarAsync(IReadOnlyList<RegistroConsulta> registros, CancellationToken ct)
    {
        foreach (var r in registros) { r.Id = _registros.Count + 1; _registros.Add(r); }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, RegistroConsulta>> UltimosPorNotaAsync(string codLoja, string codEntrada, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, RegistroConsulta>>(_registros
            .Where(r => r.CodLoja == codLoja && r.CodEntrada == codEntrada)
            .GroupBy(r => r.ItemNota)
            .ToDictionary(g => g.Key, g => g.MaxBy(r => r.Id)!));

    public Task MarcarValidadoAsync(long id, bool validado, string usuario, CancellationToken ct)
    {
        var r = _registros.FirstOrDefault(x => x.Id == id);
        if (r is not null) r.Validado = validado;
        return Task.CompletedTask;
    }
}

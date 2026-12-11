using Microsoft.Data.SqlClient;
using EntradaBuscaLegal.Models;

namespace EntradaBuscaLegal.Services;

/// <summary>Leitura somente das tabelas do RAD (parametro2, Entradas, ItensEntrada, Produtos, TabelaNCM).</summary>
public sealed class SqlNotaEntradaRepository : INotaEntradaRepository
{
    private readonly string _connectionString;

    public SqlNotaEntradaRepository(string connectionString) => _connectionString = connectionString;

    public async Task<IReadOnlyList<Loja>> ListarLojasAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT codloja, empresa, UF
            FROM parametro2
            WHERE ISNULL(desativada, 'N') <> 'S'
            ORDER BY codloja
            """;

        await using var conn = await AbrirAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);

        var lojas = new List<Loja>();
        while (await reader.ReadAsync(ct))
            lojas.Add(new Loja(Texto(reader["codloja"]), Texto(reader["empresa"]), Texto(reader["UF"]).ToUpperInvariant()));
        return lojas;
    }

    public async Task<NotaEntrada?> BuscarNotaAsync(string codLoja, string numeroNf, CancellationToken ct)
    {
        // Cabeçalho conforme os scripts: loja/empresa e UF destino (Parametro2), UF origem (Fornecedores),
        // NumeroNF e segmento do destinatário. O valor digitado é procurado primeiro como Cod_Entrada
        // e, se não existir, como NumeroNF (a entrada mais recente com esse número).
        const string sqlCabecalho = """
            SELECT TOP 1
                e.Cod_Entrada AS codEntrada,
                e.NumeroNF AS numeroNf,
                f.NomeFor AS fornecedor,
                f.UF AS ufOrigem,
                p.UF AS ufDestino,
                (
                    SELECT TOP 1 LTRIM(RTRIM(CAST(par.Valor AS VARCHAR(50))))
                    FROM Parametros par
                    WHERE par.CodLoja = e.CodLoja AND par.Campo = 'SEGMENTO BUSCA.LEGAL'
                ) AS segmento
            FROM Entradas e
            INNER JOIN Parametro2 p ON e.CodLoja = p.CodLoja
            INNER JOIN Fornecedores f ON e.CodFor = f.CodFor
            WHERE e.CodLoja = @codloja
              AND (
                    RTRIM(LTRIM(CAST(e.Cod_Entrada AS VARCHAR(50)))) = @numero_nf
                 OR RTRIM(LTRIM(CAST(e.NumeroNF AS VARCHAR(50)))) = @numero_nf
              )
            ORDER BY
                CASE WHEN RTRIM(LTRIM(CAST(e.Cod_Entrada AS VARCHAR(50)))) = @numero_nf THEN 0 ELSE 1 END,
                e.Cod_Entrada DESC
            """;

        // Itens conforme o script (ItensEntrada x Entradas x Produtos x TabelaNCM), acrescido de
        // Barra1 (coluna do grid) e OrigemMercadoria (origem enviada item a item à Busca.Legal).
        // LEFT JOIN em Produtos/TabelaNCM para o item sem NCM aparecer como "Erro" em vez de sumir.
        const string sqlItens = """
            SELECT
                ie.ItemNota AS itemNota,
                ie.CodProd AS codProd,
                LTRIM(RTRIM(CAST(p.Barra1 AS VARCHAR(50)))) AS barra1,
                ie.DescricaoProduto AS descricao,
                t.NCM AS ncm,
                ie.OrigemMercadoria AS origem,
                COALESCE(NULLIF(RIGHT(LTRIM(RTRIM(rt.Descricao)), 6), ''), perf.codClassTrib) AS cClassTrib,
                LTRIM(RTRIM(CAST(rt.Descricao AS VARCHAR(200)))) AS descricaoRt,
                perf.cst AS cstRt,
                perf.descCst AS descCstRt
            FROM ItensEntrada ie
            INNER JOIN Entradas e
                ON ie.Cod_Entrada = e.Cod_Entrada
               AND ie.CodLoja = e.CodLoja
            LEFT JOIN Produtos p ON ie.CodProd = p.CodProd
            LEFT JOIN TabelaNCM t ON p.CodNCM = t.CodNCM
            LEFT JOIN TabRTImposto rt ON p.IDImpostoRT = rt.IDImpostoRT
            OUTER APPLY (
                SELECT TOP 1
                    LTRIM(RTRIM(CAST(per2.CST AS VARCHAR(10)))) AS cst,
                    LTRIM(RTRIM(CAST(per2.DescCST AS VARCHAR(200)))) AS descCst,
                    LTRIM(RTRIM(CAST(per2.CodClassTrib AS VARCHAR(20)))) AS codClassTrib
                FROM TabRTPerfilImposto per
                INNER JOIN TabRTImpostoPerfil per2
                    ON per.ID = per2.ID
                   AND per.CodLoja = per2.CodLoja
                   AND per2.Padrao = 'S'
                WHERE per.IDImpostoRT = p.IDImpostoRT
                  AND per.CodLoja = @codloja
                ORDER BY per.Seq
            ) perf
            WHERE ie.Cod_Entrada = @cod_entrada
              AND ie.CodLoja = @codloja
            ORDER BY ie.ItemNota
            """;

        await using var conn = await AbrirAsync(ct);

        string codEntrada, numero, fornecedor, ufOrigem, ufDestino, segmento;
        await using (var cmd = new SqlCommand(sqlCabecalho, conn))
        {
            cmd.Parameters.Add("@codloja", System.Data.SqlDbType.VarChar, 20).Value = codLoja;
            cmd.Parameters.Add("@numero_nf", System.Data.SqlDbType.VarChar, 50).Value = numeroNf.Trim();
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;

            codEntrada = Texto(reader["codEntrada"]);
            numero = Texto(reader["numeroNf"]);
            fornecedor = Texto(reader["fornecedor"]);
            ufOrigem = Texto(reader["ufOrigem"]).ToUpperInvariant();
            ufDestino = Texto(reader["ufDestino"]).ToUpperInvariant();
            segmento = Texto(reader["segmento"]);
        }

        var itens = new List<ItemNota>();
        await using (var cmd = new SqlCommand(sqlItens, conn))
        {
            cmd.Parameters.Add("@cod_entrada", System.Data.SqlDbType.VarChar, 50).Value = codEntrada;
            cmd.Parameters.Add("@codloja", System.Data.SqlDbType.VarChar, 20).Value = codLoja;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                itens.Add(new ItemNota(
                    NumeroItem: Texto(reader["itemNota"]),
                    CodProd: Texto(reader["codProd"]),
                    Barra1: Texto(reader["barra1"]),
                    Descricao: Texto(reader["descricao"]),
                    Ncm: Texto(reader["ncm"]),
                    Origem: Texto(reader["origem"]))
                {
                    Rad = new CadastroFiscalRad(
                        Texto(reader["cClassTrib"]), Texto(reader["cstRt"]), Texto(reader["descCstRt"]), Texto(reader["descricaoRt"])),
                });
            }
        }

        return new NotaEntrada
        {
            CodEntrada = codEntrada,
            CodLoja = codLoja,
            NumeroNf = numero,
            Fornecedor = fornecedor,
            UfOrigem = ufOrigem,
            UfDestino = ufDestino,
            SegmentoDestinatario = segmento,
            Itens = itens,
        };
    }

    private async Task<SqlConnection> AbrirAsync(CancellationToken ct)
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return conn;
    }

    private static string Texto(object? valor) => valor is null or DBNull ? "" : Convert.ToString(valor)?.Trim() ?? "";
}

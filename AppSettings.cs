using System.IO;
using System.Text;
using Microsoft.Data.SqlClient;
using System.Text.Json.Nodes;

namespace EntradaBuscaLegal;

/// <summary>
/// Configuração do módulo, lida de appsettings.json (ao lado do executável). Quando o app é aberto pelo launcher
/// (Delphi) com <c>--ini</c>, o banco e a nota vêm do INI e sobrepõem o appsettings.json.
/// </summary>
public sealed record AppSettings
{
    public bool ModoDemonstracao { get; init; }
    public string ConnectionString { get; init; } = "";
    /// <summary>Banco onde fica a tabela BL_CHAVE_API (mesmo servidor da ConnectionString).</summary>
    public string BancoBuscaLegal { get; init; } = "DB_BUSCALEGAL_Sintegra";
    public string Token { get; init; } = "";
    /// <summary>"production" ou "homologation" (mesmos valores do projeto web).</summary>
    public string Ambiente { get; init; } = "production";
    public int TimeoutSegundos { get; init; } = 30;
    public int ConsultasSimultaneas { get; init; } = 4;

    /// <summary>Loja e nota a abrir direto, fixas (vindas do INI ou de --loja/--nota). Vazio = abertura normal.</summary>
    public string CodLojaInicial { get; init; } = "";
    public string NumeroNotaInicial { get; init; } = "";
    public bool NotaFixa => CodLojaInicial.Length > 0 && NumeroNotaInicial.Length > 0;

    public bool IsHomologacao => string.Equals(Ambiente, "homologation", StringComparison.OrdinalIgnoreCase);

    public static AppSettings Carregar(string? caminho = null)
    {
        caminho ??= Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(caminho)) return new AppSettings { ModoDemonstracao = true };

        JsonObject? raiz;
        try
        {
            raiz = JsonNode.Parse(File.ReadAllText(caminho), documentOptions: new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip }) as JsonObject;
        }
        catch (System.Text.Json.JsonException ex)
        {
            throw new InvalidOperationException(
                $"O arquivo appsettings.json está com formato inválido (linha {(ex.LineNumber ?? 0) + 1}). " +
                "Lembre que dentro do JSON a barra invertida precisa ser dobrada: SERVIDOR\\\\INSTANCIA. " +
                $"Arquivo: {caminho}", ex);
        }
        var bl = raiz?["BuscaLegal"] as JsonObject;

        return new AppSettings
        {
            ModoDemonstracao = raiz?["ModoDemonstracao"]?.GetValue<bool>() ?? false,
            ConnectionString = raiz?["ConnectionStrings"]?["Rad"]?.GetValue<string>() ?? "",
            BancoBuscaLegal = raiz?["BancoBuscaLegal"]?.GetValue<string>() is { Length: > 0 } banco ? banco : "DB_BUSCALEGAL_Sintegra",
            Token = bl?["Token"]?.GetValue<string>() ?? "",
            Ambiente = bl?["Ambiente"]?.GetValue<string>() ?? "production",
            TimeoutSegundos = bl?["TimeoutSegundos"]?.GetValue<int>() ?? 30,
            ConsultasSimultaneas = Math.Clamp(bl?["ConsultasSimultaneas"]?.GetValue<int>() ?? 4, 1, 16),
        };
    }

    /// <summary>
    /// Linha de comando do launcher: <c>--ini "caminho.ini"</c> e, opcionalmente, <c>--loja X --nota Y</c>
    /// (sobrepõem o [Nota] do INI). As credenciais nunca vão na linha de comando, só no INI.
    /// </summary>
    public static AppSettings DaLinhaDeComando(string[] args)
    {
        string? Valor(string nome)
        {
            var i = Array.FindIndex(args, a => string.Equals(a, nome, StringComparison.OrdinalIgnoreCase));
            return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : null;
        }

        var settings = Carregar();
        if (Valor("--ini") is { Length: > 0 } ini) settings = settings.ComIni(ini);
        if (Valor("--loja") is { Length: > 0 } loja) settings = settings with { CodLojaInicial = loja };
        if (Valor("--nota") is { Length: > 0 } nota) settings = settings with { NumeroNotaInicial = nota };
        return settings;
    }

    /// <summary>
    /// Lê o INI do launcher: [Banco] Servidor, Banco, Usuario, Senha (Usuario vazio = autenticação do Windows),
    /// BancoBuscaLegal; [Nota] CodLoja, NumeroNota.
    /// </summary>
    public AppSettings ComIni(string caminho)
    {
        caminho = Path.GetFullPath(caminho);
        if (!File.Exists(caminho)) throw new FileNotFoundException($"Arquivo INI não encontrado: {caminho}", caminho);
        var ini = LerIni(caminho);
        string V(string secao, string chave) => ini.TryGetValue($"{secao}.{chave}", out var v) ? v : "";

        var resultado = this;
        var servidor = V("Banco", "Servidor");
        if (servidor.Length > 0)
        {
            var banco = V("Banco", "Banco");
            if (banco.Length == 0) throw new InvalidOperationException($"Informe [Banco] Banco no arquivo {caminho}.");
            var csb = new SqlConnectionStringBuilder
            {
                DataSource = servidor,
                InitialCatalog = banco,
                TrustServerCertificate = true,
                ApplicationName = "EntradaBuscaLegal",
            };
            var usuario = V("Banco", "Usuario");
            if (usuario.Length == 0) csb.IntegratedSecurity = true;
            else { csb.UserID = usuario; csb.Password = V("Banco", "Senha"); }
            resultado = resultado with { ConnectionString = csb.ConnectionString, ModoDemonstracao = false };
        }
        if (V("Banco", "BancoBuscaLegal") is { Length: > 0 } bl) resultado = resultado with { BancoBuscaLegal = bl };

        return resultado with
        {
            CodLojaInicial = V("Nota", "CodLoja"),
            NumeroNotaInicial = V("Nota", "NumeroNota"),
        };
    }

    /// <summary>INI simples ("secao.chave" → valor). Aceita UTF-8 ou ANSI (o TIniFile do Delphi grava ANSI).</summary>
    private static Dictionary<string, string> LerIni(string caminho)
    {
        var bytes = File.ReadAllBytes(caminho);
        string texto;
        try { texto = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes); }
        catch (DecoderFallbackException) { texto = Encoding.Latin1.GetString(bytes); }

        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var secao = "";
        foreach (var bruta in texto.TrimStart('\uFEFF').Split('\n'))
        {
            var linha = bruta.Trim();
            if (linha.Length == 0 || linha[0] is ';' or '#') continue;
            if (linha[0] == '[' && linha[^1] == ']') { secao = linha[1..^1].Trim(); continue; }
            var igual = linha.IndexOf('=');
            if (igual <= 0) continue;
            valores[$"{secao}.{linha[..igual].Trim()}"] = linha[(igual + 1)..].Trim();
        }
        return valores;
    }
}

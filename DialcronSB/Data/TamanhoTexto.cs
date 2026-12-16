using DialcronSB.Data.DAO;
using SQLite;

namespace DialcronSB.Data;

public sealed class OpcaoTamanho
{
    public required string Codigo { get; init; }
    public required string Texto { get; init; }
}

public static class TamanhoTexto
{
    public const string Chave = "tamanho_fonte";

    public const string Padrao = "N";

    public static readonly OpcaoTamanho[] Opcoes =
    [
        new() { Codigo = "P", Texto = "Pequeno" },
        new() { Codigo = "N", Texto = "Normal" },
        new() { Codigo = "G", Texto = "Grande" },
        new() { Codigo = "X", Texto = "Muito Grande" }
    ];

    private static readonly Dictionary<string, double> Escalas = new()
    {
        ["P"] = 0.85,
        ["N"] = 1.0,
        ["G"] = 1.2,
        ["X"] = 1.4
    };

    private static readonly Dictionary<string, double> TamanhosBase = new()
    {
        ["FonteMini"] = 12,
        ["FonteP"] = 13,
        ["FonteBase"] = 14,
        ["FonteGrande"] = 18,
        ["FonteSub"] = 24,
        ["FonteTitulo"] = 32
    };

    public static async Task<string> CarregarAsync(SQLiteAsyncConnection connection)
    {
        var valor = await new ParametroDAO(connection).GetValorAsync(Chave);
        return valor is not null && Opcoes.Any(o => o.Codigo == valor) ? valor : Padrao;
    }

    public static async Task AplicarAsync(SQLiteAsyncConnection connection)
    {
        Aplicar(await CarregarAsync(connection));
    }

    public static async Task DefinirAsync(SQLiteAsyncConnection connection, string opcao)
    {
        await new ParametroDAO(connection).SetValorAsync(Chave, opcao);
        Aplicar(opcao);
    }

    public static void Aplicar(string opcao)
    {
        var escala = Escalas.GetValueOrDefault(opcao, 1.0);

        foreach (var (chave, tamanho) in TamanhosBase)
            Application.Current!.Resources[chave] = tamanho * escala;
    }
}

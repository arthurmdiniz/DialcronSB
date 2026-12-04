using Microsoft.Maui.Storage;

namespace DialcronSB.Data;

public static class TamanhoTexto
{
    private const string Chave = "tamanho_texto";

    public static readonly string[] Opcoes = ["Normal", "Grande", "Muito grande"];

    private static readonly Dictionary<string, double> Escalas = new()
    {
        ["Normal"] = 1.0,
        ["Grande"] = 1.2,
        ["Muito grande"] = 1.4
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

    public static string Atual => Preferences.Default.Get(Chave, Opcoes[0]);

    public static void Definir(string opcao)
    {
        Preferences.Default.Set(Chave, opcao);
        Aplicar();
    }

    public static void Aplicar()
    {
        var escala = Escalas.GetValueOrDefault(Atual, 1.0);

        foreach (var (chave, tamanho) in TamanhosBase)
            Application.Current!.Resources[chave] = tamanho * escala;
    }
}

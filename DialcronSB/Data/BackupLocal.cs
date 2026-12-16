namespace DialcronSB.Data;

public static partial class BackupLocal
{
	public static partial Task<string> SalvarAsync(string caminhoOrigem, string nomeArquivo);
}

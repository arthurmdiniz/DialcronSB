namespace DialcronSB.Data;

public static partial class BackupLocal
{
	public static partial Task<string> SalvarAsync(string caminhoOrigem, string nomeArquivo)
	{
		var pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DialcronSB", "Backup");
		Directory.CreateDirectory(pasta);

		var destino = Path.Combine(pasta, nomeArquivo);
		File.Copy(caminhoOrigem, destino, true);

		return Task.FromResult(destino);
	}
}

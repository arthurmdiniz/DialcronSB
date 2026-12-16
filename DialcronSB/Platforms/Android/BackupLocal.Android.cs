using Android.Content;
using Android.Provider;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace DialcronSB.Data;

public static partial class BackupLocal
{
	private const string SubpastaDownloads = "Download/DialcronSB/Backup";

	public static partial async Task<string> SalvarAsync(string caminhoOrigem, string nomeArquivo)
	{
		if (OperatingSystem.IsAndroidVersionAtLeast(29))
			return await SalvarPorMediaStoreAsync(caminhoOrigem, nomeArquivo);

		return await SalvarEmPastaAsync(caminhoOrigem, nomeArquivo);
	}

	private static async Task<string> SalvarPorMediaStoreAsync(string caminhoOrigem, string nomeArquivo)
	{
		var resolver = Platform.AppContext.ContentResolver
			?? throw new InvalidOperationException("Armazenamento Android indisponível.");

		resolver.Delete(
			MediaStore.Downloads.ExternalContentUri,
			$"{MediaStore.IMediaColumns.DisplayName} = ? AND {MediaStore.IMediaColumns.RelativePath} = ?",
			[nomeArquivo, SubpastaDownloads + "/"]);

		var valores = new ContentValues();
		valores.Put(MediaStore.IMediaColumns.DisplayName, nomeArquivo);
		valores.Put(MediaStore.IMediaColumns.MimeType, "application/octet-stream");
		valores.Put(MediaStore.IMediaColumns.RelativePath, SubpastaDownloads);

		var uri = resolver.Insert(MediaStore.Downloads.ExternalContentUri, valores)
			?? throw new InvalidOperationException("Não foi possível criar o arquivo de backup.");

		using var destino = resolver.OpenOutputStream(uri)
			?? throw new InvalidOperationException("Não foi possível gravar o arquivo de backup.");
		using var origem = File.OpenRead(caminhoOrigem);
		await origem.CopyToAsync(destino);

		return $"{SubpastaDownloads}/{nomeArquivo}";
	}

	private static async Task<string> SalvarEmPastaAsync(string caminhoOrigem, string nomeArquivo)
	{
		var status = await Permissions.RequestAsync<Permissions.StorageWrite>();

		if (status != PermissionStatus.Granted)
			throw new InvalidOperationException("Permissão de armazenamento negada. Autorize o acesso para salvar o backup.");

		var raiz = Android.OS.Environment.ExternalStorageDirectory?.AbsolutePath
			?? throw new InvalidOperationException("Armazenamento Android indisponível.");

		var pasta = Path.Combine(raiz, "Download", "DialcronSB", "Backup");
		Directory.CreateDirectory(pasta);

		var destino = Path.Combine(pasta, nomeArquivo);
		File.Copy(caminhoOrigem, destino, true);

		return destino;
	}
}

using System.Security.Cryptography;
using Microsoft.Maui.Storage;

namespace DialcronSB.Data;

public static class ChaveBanco
{
	private const string ChaveSecureStorage = "chave_banco";

	public static Task<string?> ObterAsync() => SecureStorage.Default.GetAsync(ChaveSecureStorage);

	public static async Task<string> CriarAsync()
	{
		var chave = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
		await SecureStorage.Default.SetAsync(ChaveSecureStorage, chave);
		return chave;
	}
}

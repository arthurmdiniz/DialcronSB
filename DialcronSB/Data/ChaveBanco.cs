using System.Security.Cryptography;
using Microsoft.Maui.Storage;

namespace DialcronSB.Data;

public static class ChaveBanco
{
	private const string ChaveSecureStorage = "chave_banco";
	private const string ChaveRecuperacao = "chave_recuperacao";

	public static Task<string?> ObterAsync() => SecureStorage.Default.GetAsync(ChaveSecureStorage);

	public static async Task<string> CriarAsync()
	{
		var chave = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
		await DefinirAsync(chave);
		return chave;
	}

	public static Task DefinirAsync(string chave) => SecureStorage.Default.SetAsync(ChaveSecureStorage, chave);

	public static async Task<byte[]?> ObterRecuperacaoAsync()
	{
		var texto = await SecureStorage.Default.GetAsync(ChaveRecuperacao);
		return texto is null ? null : Convert.FromBase64String(texto);
	}

	public static Task SalvarRecuperacaoAsync(byte[] protegida) =>
		SecureStorage.Default.SetAsync(ChaveRecuperacao, Convert.ToBase64String(protegida));
}

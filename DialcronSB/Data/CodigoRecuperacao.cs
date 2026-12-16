using System.Security.Cryptography;

namespace DialcronSB.Data;

public static class CodigoRecuperacao
{
	private const string Alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
	private const int Tamanho = 12;
	private const int Iteracoes = 200_000;

	public static string Gerar()
	{
		var caracteres = new char[Tamanho];

		for (var i = 0; i < Tamanho; i++)
			caracteres[i] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];

		return new string(caracteres);
	}

	public static string Formatar(string codigo) => $"{codigo[..4]}-{codigo[4..8]}-{codigo[8..]}";

	public static byte[] Proteger(string codigo, byte[] chave)
	{
		var salt = RandomNumberGenerator.GetBytes(16);
		var nonce = RandomNumberGenerator.GetBytes(12);
		var tag = new byte[16];
		var cifrado = new byte[chave.Length];

		using var aes = new AesGcm(Derivar(codigo, salt), 16);
		aes.Encrypt(nonce, chave, cifrado, tag);

		return [.. salt, .. nonce, .. tag, .. cifrado];
	}

	public static byte[] Recuperar(string codigo, byte[] protegida)
	{
		var salt = protegida[..16];
		var nonce = protegida[16..28];
		var tag = protegida[28..44];
		var cifrado = protegida[44..];
		var chave = new byte[cifrado.Length];

		using var aes = new AesGcm(Derivar(codigo, salt), 16);
		aes.Decrypt(nonce, cifrado, tag, chave);

		return chave;
	}

	private static byte[] Derivar(string codigo, byte[] salt)
	{
		var normalizado = codigo.Replace("-", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
		var senha = System.Text.Encoding.UTF8.GetBytes(normalizado);
		return Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, 32);
	}
}

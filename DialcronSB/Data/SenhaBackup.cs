using System.Security.Cryptography;
using System.Text;

namespace DialcronSB.Data;

public static class SenhaBackup
{
	public const string Cabecalho = "DSBP";
	public const int TamanhoMinimo = 8;
	private const int Iteracoes = 200_000;

	public static void Validar(string senha)
	{
		if (senha.Length < TamanhoMinimo)
			throw new ArgumentException($"A senha do backup precisa ter pelo menos {TamanhoMinimo} caracteres.");

		if (!senha.Any(char.IsLetter))
			throw new ArgumentException("A senha do backup precisa ter pelo menos uma letra.");

		if (!senha.Any(char.IsDigit))
			throw new ArgumentException("A senha do backup precisa ter pelo menos um número.");

		if (senha.All(char.IsLetterOrDigit))
			throw new ArgumentException("A senha do backup precisa ter pelo menos um símbolo.");
	}

	public static byte[] Cifrar(byte[] dados, string senha)
	{
		var salt = RandomNumberGenerator.GetBytes(16);
		var nonce = RandomNumberGenerator.GetBytes(12);
		var tag = new byte[16];
		var cifrado = new byte[dados.Length];

		using var aes = new AesGcm(Derivar(senha, salt), 16);
		aes.Encrypt(nonce, dados, cifrado, tag);

		return [.. Encoding.ASCII.GetBytes(Cabecalho), .. salt, .. nonce, .. tag, .. cifrado];
	}

	public static byte[] Decifrar(byte[] protegido, string senha)
	{
		var inicio = Cabecalho.Length;
		var salt = protegido[inicio..(inicio + 16)];
		var nonce = protegido[(inicio + 16)..(inicio + 28)];
		var tag = protegido[(inicio + 28)..(inicio + 44)];
		var cifrado = protegido[(inicio + 44)..];
		var dados = new byte[cifrado.Length];

		using var aes = new AesGcm(Derivar(senha, salt), 16);
		aes.Decrypt(nonce, cifrado, tag, dados);

		return dados;
	}

	private static byte[] Derivar(string senha, byte[] salt) =>
		Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(senha), salt, Iteracoes, HashAlgorithmName.SHA256, 32);
}

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using DialcronSB.Data.DAO;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using SQLite;
using SQLitePCL;

namespace DialcronSB.Data;

public class Database
{
	public const string SeedFileName = "DialcronSB_PADRAO.db";
	public const string DbFileName = "DialcronSBDB.db";
	public const string BancoEntry = "DialcronSBDB.db";
	public const string RecuperacaoEntry = "chave_recuperacao.bin";

	private const string DbFolder = "DialcronAgendamentos";
	private const string Cabecalho = "SQLite format 3";

	private SQLiteAsyncConnection? _connection;

	public static Database Instance { get; } = new();

	public static string DbPath { get; } = BuildDbPath();

	public bool DatabaseExists() => File.Exists(DbPath) && new FileInfo(DbPath).Length > 0;

	public async Task<bool> PrecisaAtivacaoAsync()
	{
		if (await ChaveBanco.ObterAsync() is not null)
			return false;

		return !DatabaseExists() || EhTextoPuro(DbPath);
	}

	public async Task AtivarCriptografiaAsync(string codigo)
	{
		var chave = await ChaveBanco.CriarAsync();
		var protegida = CodigoRecuperacao.Proteger(codigo, Encoding.UTF8.GetBytes(chave));
		await ChaveBanco.SalvarRecuperacaoAsync(protegida);
	}

	public async Task<SQLiteAsyncConnection> InitializeAsync()
	{
		if (_connection is not null)
			return _connection;

		_connection = DatabaseExists()
			? await OpenConnectionAsync()
			: await CreateDatabaseAsync();

		return _connection;
	}

	public async Task<SQLiteAsyncConnection> CreateDatabaseAsync()
	{
		var folder = Path.GetDirectoryName(DbPath);

		if (!string.IsNullOrEmpty(folder))
			Directory.CreateDirectory(folder);

		using (var seed = await FileSystem.OpenAppPackageFileAsync(SeedFileName))
		using (var target = File.Create(DbPath))
			await seed.CopyToAsync(target);

		return await OpenConnectionAsync();
	}

	public async Task<SQLiteAsyncConnection> OpenConnectionAsync()
	{
		var chave = await ChaveBanco.ObterAsync();

		if (EhTextoPuro(DbPath))
		{
			chave ??= await ChaveBanco.CriarAsync();
			await CifrarArquivoAsync(DbPath, chave, true);
		}

		if (chave is null)
			throw new InvalidOperationException("A chave deste banco não está neste aparelho. Use o código de recuperação para restaurar.");

		var connection = new SQLiteAsyncConnection(DbPath);
		UsarSqlCipher();
		await connection.ExecuteScalarAsync<string>($"PRAGMA key = \"x'{chave}'\";");
		await connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
		await Migracao.AplicarAsync(connection, DbPath);
		return connection;
	}

	public async Task ExportarBackupAsync(string destino)
	{
		var connection = await InitializeAsync();
		var protegida = await ChaveBanco.ObterRecuperacaoAsync()
			?? throw new InvalidOperationException("O código de recuperação não está configurado neste aparelho.");

		var pasta = Path.GetDirectoryName(destino);

		if (!string.IsNullOrEmpty(pasta))
			Directory.CreateDirectory(pasta);

		var temporario = DbPath + ".exportar";
		await new BackupDAO(connection).CreateBackupAsync(temporario);

		try
		{
			if (File.Exists(destino))
				File.Delete(destino);

			using var zip = ZipFile.Open(destino, ZipArchiveMode.Create);
			zip.CreateEntryFromFile(temporario, BancoEntry);

			using var entrada = zip.CreateEntry(RecuperacaoEntry).Open();
			await entrada.WriteAsync(protegida);
		}
		finally
		{
			File.Delete(temporario);
		}
	}

	public async Task ImportarBackupAsync(string caminhoOrigem, string? codigo = null)
	{
		if (!File.Exists(caminhoOrigem))
			throw new FileNotFoundException("Arquivo de backup não encontrado.", caminhoOrigem);

		var temporario = DbPath + ".import";
		string chave;
		byte[]? protegida = null;

		if (EhZip(caminhoOrigem))
		{
			if (string.IsNullOrWhiteSpace(codigo))
				throw new ArgumentException("Informe o código de recuperação deste backup.");

			try
			{
				protegida = ExtrairBackup(caminhoOrigem, temporario);
				chave = Encoding.UTF8.GetString(CodigoRecuperacao.Recuperar(codigo, protegida));
				await ValidarChaveAsync(temporario, chave);
			}
			catch (CryptographicException)
			{
				File.Delete(temporario);
				throw new InvalidOperationException("Código de recuperação incorreto.");
			}
			catch (Exception)
			{
				File.Delete(temporario);
				throw new InvalidOperationException("Não foi possível abrir este backup neste aparelho.");
			}
		}
		else
		{
			File.Copy(caminhoOrigem, temporario, true);
			chave = await ChaveBanco.ObterAsync() ?? await ChaveBanco.CriarAsync();

			try
			{
				if (EhTextoPuro(temporario))
					await CifrarArquivoAsync(temporario, chave, false);
				else
					await ValidarChaveAsync(temporario, chave);
			}
			catch (Exception)
			{
				File.Delete(temporario);
				throw new InvalidOperationException("Não foi possível abrir este backup neste aparelho.");
			}
		}

		if (_connection is not null)
		{
			await _connection.CloseAsync();
			_connection = null;
		}

		File.Move(temporario, DbPath, true);

		if (protegida is not null)
		{
			await ChaveBanco.DefinirAsync(chave);
			await ChaveBanco.SalvarRecuperacaoAsync(protegida);
		}

		_connection = await OpenConnectionAsync();
	}

	private static byte[] ExtrairBackup(string origem, string destino)
	{
		using var zip = ZipFile.OpenRead(origem);
		var banco = zip.GetEntry(BancoEntry) ?? throw new InvalidOperationException("Backup incompleto.");
		var recuperacao = zip.GetEntry(RecuperacaoEntry) ?? throw new InvalidOperationException("Backup incompleto.");

		banco.ExtractToFile(destino, true);

		using var stream = recuperacao.Open();
		using var memoria = new MemoryStream();
		stream.CopyTo(memoria);
		return memoria.ToArray();
	}

	private static bool EhZip(string caminho)
	{
		using var stream = File.OpenRead(caminho);
		var buffer = new byte[2];
		var lidos = stream.Read(buffer, 0, buffer.Length);
		return lidos == 2 && buffer[0] == 'P' && buffer[1] == 'K';
	}

	private static async Task CifrarArquivoAsync(string caminho, string chave, bool criarBackup)
	{
		var backup = caminho + ".antes_cifrar";

		if (criarBackup)
			File.Copy(caminho, backup, true);

		var temporario = caminho + ".cifrando";
		File.Delete(temporario);

		var origem = new SQLiteAsyncConnection(caminho);
		UsarSqlCipher();
		try
		{
			var versao = await origem.ExecuteScalarAsync<int>("PRAGMA user_version;");
			await origem.ExecuteAsync($"ATTACH DATABASE '{temporario}' AS cifrado KEY 'x''{chave}''';");
			await origem.ExecuteScalarAsync<int>("SELECT sqlcipher_export('cifrado');");
			await origem.ExecuteAsync($"PRAGMA cifrado.user_version = {versao};");
			await origem.ExecuteAsync("DETACH DATABASE cifrado;");
		}
		finally
		{
			await origem.CloseAsync();
		}

		await ValidarChaveAsync(temporario, chave);

		File.Move(temporario, caminho, true);

		if (criarBackup)
			File.Delete(backup);
	}

	private static async Task ValidarChaveAsync(string caminho, string chave)
	{
		var connection = new SQLiteAsyncConnection(":memory:");
		UsarSqlCipher();
		try
		{
			await connection.ExecuteAsync($"ATTACH DATABASE '{caminho}' AS validar KEY 'x''{chave}''';");
			await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM validar.sqlite_master;");
		}
		finally
		{
			await connection.CloseAsync();
		}
	}

	private static void UsarSqlCipher()
	{
		using (new SQLiteConnection(":memory:"))
		{
		}

		raw.SetProvider(new SQLite3Provider_e_sqlcipher());
	}

	private static bool EhTextoPuro(string caminho)
	{
		if (!File.Exists(caminho) || new FileInfo(caminho).Length == 0)
			return false;

		using var stream = File.OpenRead(caminho);
		var buffer = new byte[Cabecalho.Length];
		var lidos = stream.Read(buffer, 0, buffer.Length);
		return Encoding.ASCII.GetString(buffer, 0, lidos) == Cabecalho;
	}

	private static string BuildDbPath()
	{
		if (DeviceInfo.Platform == DevicePlatform.Android)
			return Path.Combine(FileSystem.AppDataDirectory, DbFolder, DbFileName);

		return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DbFileName);
	}
}

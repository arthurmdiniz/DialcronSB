using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using SQLite;
using SQLitePCL;

namespace DialcronSB.Data;

public class Database
{
	public const string SeedFileName = "DialcronSB_PADRAO.db";
	public const string DbFileName = "DialcronSBDB.db";

	private const string DbFolder = "DialcronAgendamentos";
	private const string Cabecalho = "SQLite format 3";

	private SQLiteAsyncConnection? _connection;

	static Database()
	{
		raw.SetProvider(new SQLite3Provider_e_sqlcipher());
	}

	public static Database Instance { get; } = new();

	public static string DbPath { get; } = BuildDbPath();

	public bool DatabaseExists() => File.Exists(DbPath) && new FileInfo(DbPath).Length > 0;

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
		await connection.ExecuteAsync($"PRAGMA key = \"x'{chave}'\";");
		await connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
		await Migracao.AplicarAsync(connection, DbPath);
		return connection;
	}

	public async Task ImportarBackupAsync(string caminhoOrigem)
	{
		if (!File.Exists(caminhoOrigem))
			throw new FileNotFoundException("Arquivo de backup não encontrado.", caminhoOrigem);

		var chave = await ChaveBanco.ObterAsync() ?? await ChaveBanco.CriarAsync();
		var temporario = DbPath + ".import";

		File.Copy(caminhoOrigem, temporario, true);

		try
		{
			if (EhTextoPuro(temporario))
				await CifrarArquivoAsync(temporario, chave, false);
			else
				await ValidarChaveAsync(temporario, chave);
		}
		catch
		{
			File.Delete(temporario);
			throw new InvalidOperationException("Não foi possível abrir este backup neste aparelho. Verifique se o arquivo está correto.");
		}

		if (_connection is not null)
		{
			await _connection.CloseAsync();
			_connection = null;
		}

		File.Move(temporario, DbPath, true);

		_connection = await OpenConnectionAsync();
	}

	private static async Task CifrarArquivoAsync(string caminho, string chave, bool criarBackup)
	{
		var backup = caminho + ".antes_cifrar";
		var temporario = caminho + ".cifrando";

		if (criarBackup)
			File.Copy(caminho, backup, true);

		File.Delete(temporario);

		var origem = new SQLiteAsyncConnection(caminho);
		try
		{
			await origem.ExecuteAsync($"ATTACH DATABASE '{temporario}' AS cifrado KEY \"x'{chave}'\";");
			await origem.ExecuteScalarAsync<int>("SELECT sqlcipher_export('cifrado');");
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
		var connection = new SQLiteAsyncConnection(caminho);
		try
		{
			await connection.ExecuteAsync($"PRAGMA key = \"x'{chave}'\";");
			await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sqlite_master;");
		}
		finally
		{
			await connection.CloseAsync();
		}
	}

	private static bool EhTextoPuro(string caminho)
	{
		if (!File.Exists(caminho) || new FileInfo(caminho).Length == 0)
			return false;

		using var stream = File.OpenRead(caminho);
		var buffer = new byte[Cabecalho.Length];
		var lidos = stream.Read(buffer, 0, buffer.Length);
		return System.Text.Encoding.ASCII.GetString(buffer, 0, lidos) == Cabecalho;
	}

	private static string BuildDbPath()
	{
		if (DeviceInfo.Platform == DevicePlatform.Android)
			return Path.Combine(FileSystem.AppDataDirectory, DbFolder, DbFileName);

		return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DbFileName);
	}
}

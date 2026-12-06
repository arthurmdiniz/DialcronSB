using DialcronSB.Models;
using SQLite;

namespace DialcronSB.Data.DAO;

public class ParametroDAO
{
	public const string MostrarProfissionalAgenda = "mostrar_profissional_agenda";

	private readonly SQLiteAsyncConnection _connection;

	public ParametroDAO(SQLiteAsyncConnection connection)
	{
		_connection = connection;
	}

	public async Task<string?> GetValorAsync(string chave)
	{
		var parametro = await _connection.Table<Parametro>().Where(p => p.Chave == chave).FirstOrDefaultAsync();
		return parametro?.Valor;
	}

	public Task<int> SetValorAsync(string chave, string valor)
	{
		return _connection.InsertOrReplaceAsync(new Parametro { Chave = chave, Valor = valor });
	}

	public async Task<bool> GetSimNaoAsync(string chave, bool padrao)
	{
		var valor = await GetValorAsync(chave);
		return valor is null ? padrao : valor == "S";
	}

	public Task<int> SetSimNaoAsync(string chave, bool valor)
	{
		return SetValorAsync(chave, valor ? "S" : "N");
	}
}

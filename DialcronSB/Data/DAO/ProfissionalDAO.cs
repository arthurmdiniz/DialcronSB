using DialcronSB.Models;
using SQLite;

namespace DialcronSB.Data.DAO;

public class ProfissionalDAO
{
	private readonly SQLiteAsyncConnection _connection;

	public ProfissionalDAO(SQLiteAsyncConnection connection)
	{
		_connection = connection;
	}

	public Task<List<Profissional>> GetAllAsync()
	{
		return _connection.Table<Profissional>().OrderBy(p => p.Nome).ToListAsync();
	}

	public async Task<Profissional?> GetByIdAsync(int id)
	{
		return await _connection.Table<Profissional>().Where(p => p.Id == id).FirstOrDefaultAsync();
	}

	public async Task<int> InsertAsync(Profissional profissional)
	{
		Validar(profissional);
		return await _connection.InsertAsync(profissional);
	}

	public async Task<int> UpdateAsync(Profissional profissional)
	{
		Validar(profissional);
		return await _connection.UpdateAsync(profissional);
	}

	public Task<int> DeleteAsync(Profissional profissional)
	{
		return _connection.DeleteAsync(profissional);
	}

	private static void Validar(Profissional profissional)
	{
		if (profissional.Unidade <= 0)
			throw new ArgumentException("Selecione a unidade do profissional.");

		if (string.IsNullOrWhiteSpace(profissional.Nome))
			throw new ArgumentException("Informe o nome do profissional.");
	}
}

using DialcronSB.Models;
using SQLite;

namespace DialcronSB.Data.DAO;

public class ServicoDAO
{
	private readonly SQLiteAsyncConnection _connection;

	public ServicoDAO(SQLiteAsyncConnection connection)
	{
		_connection = connection;
	}

	public Task<List<Servico>> GetAllAsync()
	{
		return _connection.Table<Servico>().OrderBy(s => s.Nome).ToListAsync();
	}

	public async Task<Servico?> GetByIdAsync(int id)
	{
		return await _connection.Table<Servico>().Where(s => s.Id == id).FirstOrDefaultAsync();
	}

	public async Task<int> InsertAsync(Servico servico)
	{
		Validar(servico);
		return await _connection.InsertAsync(servico);
	}

	public async Task<int> UpdateAsync(Servico servico)
	{
		Validar(servico);
		return await _connection.UpdateAsync(servico);
	}

	public Task<int> DeleteAsync(Servico servico)
	{
		return _connection.DeleteAsync(servico);
	}

	private static void Validar(Servico servico)
	{
		if (servico.Unidade <= 0)
			throw new ArgumentException("Selecione a unidade do serviço.");

		if (string.IsNullOrWhiteSpace(servico.Nome))
			throw new ArgumentException("Informe o nome do serviço.");

		if (servico.DuracaoMinutos <= 0)
			throw new ArgumentException("Informe a duração do serviço em minutos.");
	}
}

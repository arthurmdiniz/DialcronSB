using System.Globalization;
using DialcronSB.Models;
using SQLite;

namespace DialcronSB.Data.DAO;

public class AtendimentoDAO
{
	public const string FormatoDataHora = "yyyy-MM-dd HH:mm:ss";

	private readonly SQLiteAsyncConnection _connection;

	public AtendimentoDAO(SQLiteAsyncConnection connection)
	{
		_connection = connection;
	}

	public static string FormatarDataHora(DateTime valor)
	{
		return valor.ToString(FormatoDataHora, CultureInfo.InvariantCulture);
	}

	public Task<List<BelAtendimento>> GetByDiaAsync(DateTime dia)
	{
		var inicio = FormatarDataHora(dia.Date);
		var fim = FormatarDataHora(dia.Date.AddDays(1));

		return _connection.QueryAsync<BelAtendimento>(
			"SELECT * FROM bel_atendimento WHERE dta_atendimento >= ? AND dta_atendimento < ? AND situacao <> 'c' ORDER BY dta_atendimento",
			inicio,
			fim);
	}

	public Task<List<CadAtendimento>> GetCabecalhosAsync()
	{
		return _connection.Table<CadAtendimento>().ToListAsync();
	}

	public Task<List<AtendimentoServico>> GetServicosAsync(int atendimentoId)
	{
		return _connection.Table<AtendimentoServico>()
			.Where(s => s.Atendimento == atendimentoId)
			.ToListAsync();
	}

	public async Task<bool> PossuiValorDivergenteAsync(int atendimentoId)
	{
		var divergentes = await _connection.ExecuteScalarAsync<int>(
			@"SELECT COUNT(*) FROM bel_atendimento_servico x
			  JOIN bel_servico s ON s.id = x.servico
			  WHERE x.atendimento = ? AND ABS(x.valor - s.preco) > 0.005",
			atendimentoId);

		return divergentes > 0;
	}

	public async Task InsertAsync(CadAtendimento cabecalho, BelAtendimento atendimento, IEnumerable<Servico> servicos)
	{
		Validar(cabecalho, atendimento, servicos);

		await _connection.RunInTransactionAsync(conn =>
		{
			conn.Insert(cabecalho);
			atendimento.Unidade = cabecalho.Unidade;
			atendimento.Atendimento = cabecalho.Id;
			conn.Insert(atendimento);

			foreach (var servico in servicos)
				conn.Insert(new AtendimentoServico { Unidade = atendimento.Unidade, Atendimento = atendimento.Id, Servico = servico.Id, Valor = servico.Preco });
		});
	}

	public async Task UpdateAsync(CadAtendimento cabecalho, BelAtendimento atendimento, IEnumerable<Servico> servicos)
	{
		Validar(cabecalho, atendimento, servicos);

		await _connection.RunInTransactionAsync(conn =>
		{
			conn.Update(cabecalho);
			atendimento.Unidade = cabecalho.Unidade;
			conn.Update(atendimento);

			var valoresGravados = conn.Table<AtendimentoServico>()
				.Where(s => s.Atendimento == atendimento.Id)
				.ToList()
				.GroupBy(s => s.Servico)
				.ToDictionary(g => g.Key, g => g.First().Valor);

			conn.Execute("DELETE FROM bel_atendimento_servico WHERE atendimento = ?", atendimento.Id);

			foreach (var servico in servicos)
			{
				var valor = valoresGravados.TryGetValue(servico.Id, out var gravado) ? gravado : servico.Preco;
				conn.Insert(new AtendimentoServico { Unidade = atendimento.Unidade, Atendimento = atendimento.Id, Servico = servico.Id, Valor = valor });
			}
		});
	}

	public async Task AtualizarValoresAsync(int atendimentoId)
	{
		await _connection.RunInTransactionAsync(conn =>
		{
			conn.Execute(
				@"UPDATE bel_atendimento_servico SET valor = COALESCE((SELECT s.preco FROM bel_servico s WHERE s.id = bel_atendimento_servico.servico), valor)
				  WHERE atendimento = ?",
				atendimentoId);
			conn.Execute(
				"UPDATE bel_atendimento SET valor = (SELECT COALESCE(SUM(valor), 0) FROM bel_atendimento_servico WHERE atendimento = ?) WHERE id = ?",
				atendimentoId,
				atendimentoId);
		});
	}

	public async Task DeleteAsync(CadAtendimento cabecalho, BelAtendimento atendimento)
	{
		await _connection.RunInTransactionAsync(conn =>
		{
			conn.Execute("DELETE FROM bel_atendimento_servico WHERE atendimento = ?", atendimento.Id);
			conn.Delete(atendimento);
			conn.Delete(cabecalho);
		});
	}

	private static void Validar(CadAtendimento cabecalho, BelAtendimento atendimento, IEnumerable<Servico> servicos)
	{
		if (cabecalho.Unidade <= 0)
			throw new ArgumentException("Selecione a unidade.");

		if (cabecalho.Cliente is null or <= 0)
			throw new ArgumentException("Selecione o cliente.");

		if (atendimento.Profissional <= 0)
			throw new ArgumentException("Selecione o profissional.");

		if (!servicos.Any())
			throw new ArgumentException("Selecione ao menos um serviço.");

		if (string.IsNullOrWhiteSpace(atendimento.DtaAtendimento))
			throw new ArgumentException("Informe a data e a hora do atendimento.");

		if (string.IsNullOrWhiteSpace(atendimento.Situacao))
			throw new ArgumentException("Selecione a situação do atendimento.");
	}
}

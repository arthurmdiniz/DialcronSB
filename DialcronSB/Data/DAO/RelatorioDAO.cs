using DialcronSB.Models;
using SQLite;

namespace DialcronSB.Data.DAO;

public class RelatorioDAO
{
	private readonly SQLiteAsyncConnection _connection;

	public RelatorioDAO(SQLiteAsyncConnection connection)
	{
		_connection = connection;
	}

	public Task<List<RelatorioAgendamento>> BuscarAgendamentosAsync(DateTime dataInicial, DateTime dataFinal, int? unidade, int? profissional, int? cliente, bool incluirCancelados)
	{
		var mostrarCancelados = incluirCancelados ? 1 : 0;

		var inicio = AtendimentoDAO.FormatarDataHora(dataInicial.Date);
		var fim = AtendimentoDAO.FormatarDataHora(dataFinal.Date.AddDays(1));

		return _connection.QueryAsync<RelatorioAgendamento>(
			@"SELECT b.id AS Id, b.dta_atendimento AS DtaAtendimento, b.situacao AS Situacao, b.valor AS Valor,
			         c.nome AS NomeCliente, p.nome AS NomeProfissional
			  FROM bel_atendimento b
			  JOIN cad_atendimento ca ON ca.id = b.atendimento
			  LEFT JOIN cad_cliente c ON c.cliente = ca.cliente
			  JOIN bel_profissional p ON p.id = b.profissional
			  WHERE b.dta_atendimento >= ? AND b.dta_atendimento < ?
			    AND (? = 1 OR b.situacao <> 'c')
			    AND (? IS NULL OR ca.unidade = ?)
			    AND (? IS NULL OR b.profissional = ?)
			    AND (? IS NULL OR ca.cliente = ?)
			  ORDER BY b.dta_atendimento, p.nome",
			inicio, fim,
			mostrarCancelados,
			unidade, unidade,
			profissional, profissional,
			cliente, cliente);
	}

	public Task<List<string>> GetNomesServicosAsync(int atendimentoId)
	{
		return _connection.QueryScalarsAsync<string>(
			@"SELECT s.nome FROM bel_atendimento_servico x
			  JOIN bel_servico s ON s.id = x.servico
			  WHERE x.atendimento = ?
			  ORDER BY s.nome",
			atendimentoId);
	}
}

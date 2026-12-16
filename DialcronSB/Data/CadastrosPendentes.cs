using DialcronSB.Data.DAO;
using SQLite;

namespace DialcronSB.Data;

public sealed record CadastrosPendentes(bool FaltaUnidade, bool FaltaServico, bool FaltaProfissional)
{
	public bool TemPendencia => FaltaUnidade || FaltaServico || FaltaProfissional;

	public static async Task<CadastrosPendentes> CarregarAsync(SQLiteAsyncConnection connection)
	{
		var unidades = await new UnidadeDAO(connection).GetAllAsync();
		var servicos = await new ServicoDAO(connection).GetAllAsync();
		var profissionais = await new ProfissionalDAO(connection).GetAllAsync();

		return new CadastrosPendentes(
			FaltaUnidade: unidades.Count == 0,
			FaltaServico: !servicos.Any(s => s.EstaAtivo),
			FaltaProfissional: !profissionais.Any(p => p.EstaAtivo));
	}
}

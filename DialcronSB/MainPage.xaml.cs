using DialcronSB.Data;
using DialcronSB.Views;
using SQLite;

namespace DialcronSB;

public partial class MainPage : ContentPage
{
	public MainPage()
	{
		InitializeComponent();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		try
		{
			var connection = await Database.Instance.InitializeAsync();
			await TamanhoTexto.AplicarAsync(connection);
			await AtualizarPrimeirosPassosAsync(connection);
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Banco de dados", ex.Message, "OK");
		}
	}

	private async Task AtualizarPrimeirosPassosAsync(SQLiteAsyncConnection connection)
	{
		var pendentes = await CadastrosPendentes.CarregarAsync(connection);

		UnidadePendenteRow.IsVisible = pendentes.FaltaUnidade;
		ServicoPendenteRow.IsVisible = pendentes.FaltaServico;
		ProfissionalPendenteRow.IsVisible = pendentes.FaltaProfissional;
		PrimeirosPassosCard.IsVisible = pendentes.TemPendencia;
	}

	private async void OnCadastrarUnidadeClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("unidade");
	}

	private async void OnCadastrarServicoClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("servico");
	}

	private async void OnCadastrarProfissionalClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("profissional");
	}

	private async void OnRestaurarBackupClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("configuracoes");
	}

	private async void OnAgendaClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("agenda");
	}

	private async void OnCadastrosClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("cadastros");
	}

	private async void OnRelatoriosClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("relatorios");
	}

	private async void OnConfiguracoesClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("configuracoes");
	}
}

using DialcronSB.Data;
using DialcronSB.Data.DAO;

namespace DialcronSB.Views;

public partial class ParametrosPage : ContentPage
{
	private bool _carregando;

	public ParametrosPage()
	{
		InitializeComponent();
		TamanhoPicker.ItemsSource = TamanhoTexto.Opcoes;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		await CarregarAsync();
	}

	private async Task CarregarAsync()
	{
		_carregando = true;

		try
		{
			var connection = await Database.Instance.InitializeAsync();
			var codigo = await TamanhoTexto.CarregarAsync(connection);
			TamanhoPicker.SelectedItem = TamanhoTexto.Opcoes.First(o => o.Codigo == codigo);
			MostrarProfissionalSwitch.IsToggled = await new ParametroDAO(connection)
				.GetSimNaoAsync(ParametroDAO.MostrarProfissionalAgenda, true);
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Parâmetros", $"Não foi possível carregar: {ex.Message}", "OK");
		}
		finally
		{
			_carregando = false;
		}
	}

	private async void OnTamanhoAlterado(object? sender, EventArgs e)
	{
		if (_carregando || TamanhoPicker.SelectedItem is not OpcaoTamanho opcao)
			return;

		try
		{
			await TamanhoTexto.DefinirAsync(await Database.Instance.InitializeAsync(), opcao.Codigo);
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Parâmetros", $"Não foi possível salvar: {ex.Message}", "OK");
		}
	}

	private async void OnMostrarProfissionalAlterado(object? sender, ToggledEventArgs e)
	{
		if (_carregando)
			return;

		try
		{
			var connection = await Database.Instance.InitializeAsync();
			await new ParametroDAO(connection).SetSimNaoAsync(ParametroDAO.MostrarProfissionalAgenda, e.Value);
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Parâmetros", $"Não foi possível salvar: {ex.Message}", "OK");
		}
	}
}

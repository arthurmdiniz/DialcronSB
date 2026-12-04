using System.Collections.ObjectModel;
using System.Globalization;
using DialcronSB.Data;
using DialcronSB.Data.DAO;
using DialcronSB.Models;

namespace DialcronSB.Views;

public partial class BuscaAgendamentosPage : ContentPage
{
	private List<Cliente> _clientes = new();
	private Cliente? _clienteSelecionado;
	private readonly ObservableCollection<RelatorioAgendamento> _resultado = new();

	public BuscaAgendamentosPage()
	{
		InitializeComponent();
		ResultadoCollection.ItemsSource = _resultado;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (UnidadePicker.ItemsSource is not null)
			return;

		try
		{
			var connection = await Database.Instance.InitializeAsync();
			var unidades = await new UnidadeDAO(connection).GetAllAsync();
			var profissionais = await new ProfissionalDAO(connection).GetAllAsync();
			_clientes = await new ClienteDAO(connection).GetAllAsync();

			UnidadePicker.ItemsSource = unidades;
			ProfissionalPicker.ItemsSource = profissionais.Where(p => p.EstaAtivo).ToList();
			AplicarFiltroClientes();
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Busca de agendamentos", $"Não foi possível carregar: {ex.Message}", "OK");
		}
	}

	private void AplicarFiltroClientes()
	{
		var termo = ClienteBuscaBar.Text?.Trim() ?? string.Empty;
		var termoDigitos = Formatador.SomenteDigitos(termo);

		var filtrados = _clientes
			.Where(c => string.IsNullOrEmpty(termo)
				|| c.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase)
				|| (termoDigitos.Length > 0
					&& (Formatador.SomenteDigitos(c.CpfCnpj).Contains(termoDigitos, StringComparison.Ordinal)
						|| Formatador.SomenteDigitos($"{c.DddCelular}{c.Celular}").Contains(termoDigitos, StringComparison.Ordinal))))
			.ToList();

		ClientesCollection.ItemsSource = filtrados;
		ClientesVaziosLabel.IsVisible = filtrados.Count == 0;
	}

	private void OnBuscaClienteTextChanged(object? sender, TextChangedEventArgs e)
	{
		AplicarFiltroClientes();
	}

	private void OnClienteSelecionado(object? sender, SelectionChangedEventArgs e)
	{
		_clienteSelecionado = e.CurrentSelection.FirstOrDefault() as Cliente;

		ClienteSelecionadoLabel.Text = _clienteSelecionado is null
			? string.Empty
			: $"Cliente: {_clienteSelecionado.Nome}";
		ClienteSelecionadoLabel.IsVisible = _clienteSelecionado is not null;
		LimparClienteBtn.IsVisible = _clienteSelecionado is not null;
	}

	private void OnLimparClienteClicked(object? sender, EventArgs e)
	{
		ClientesCollection.SelectedItem = null;
	}

	private void OnMascaraData(object? sender, TextChangedEventArgs e)
	{
		if (sender is Entry entry)
			Mascara.Aplicar(entry, Formatador.MascaraData);
	}

	private async void OnGerarClicked(object? sender, EventArgs e)
	{
		try
		{
			if (!TentarData(DataInicialEntry.Text, out var dataInicial) || !TentarData(DataFinalEntry.Text, out var dataFinal))
			{
				await DisplayAlertAsync("Busca de agendamentos", "Informe a data inicial e a data final (DD/MM/AAAA).", "OK");
				return;
			}

			if (dataInicial > dataFinal)
			{
				await DisplayAlertAsync("Busca de agendamentos", "A data inicial não pode ser maior que a data final.", "OK");
				return;
			}

			var unidade = (UnidadePicker.SelectedItem as Unidade)?.IdUnidade;
			var profissional = (ProfissionalPicker.SelectedItem as Profissional)?.Id;
			var cliente = _clienteSelecionado?.IdCliente;

			var dao = new RelatorioDAO(await Database.Instance.InitializeAsync());
			var lista = await dao.BuscarAgendamentosAsync(dataInicial, dataFinal, unidade, profissional, cliente);

			foreach (var item in lista)
				item.Servicos = string.Join(", ", await dao.GetNomesServicosAsync(item.Id));

			_resultado.Clear();
			foreach (var item in lista)
				_resultado.Add(item);

			var total = lista.Sum(a => a.Valor);
			TotaisLabel.Text = $"{lista.Count} atendimento(s) - Total R$ {total.ToString("N2", CultureInfo.InvariantCulture)}";
			TotaisLabel.IsVisible = true;
			ResultadoVazioLabel.IsVisible = lista.Count == 0;
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Busca de agendamentos", $"Não foi possível gerar: {ex.Message}", "OK");
		}
	}

	private static bool TentarData(string? texto, out DateTime data)
	{
		data = default;

		return Formatador.TryDataParaBanco(texto, out var iso)
			&& !string.IsNullOrEmpty(iso)
			&& DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out data);
	}
}

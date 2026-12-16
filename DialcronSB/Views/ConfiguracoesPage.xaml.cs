namespace DialcronSB.Views;

public partial class ConfiguracoesPage : ContentPage
{
	public ConfiguracoesPage()
	{
		InitializeComponent();
	}

	private async void OnParametrosClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("parametros");
	}

	private async void OnSobreClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("sobre");
	}
}

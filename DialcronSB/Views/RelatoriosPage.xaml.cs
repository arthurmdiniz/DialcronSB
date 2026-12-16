namespace DialcronSB.Views;

public partial class RelatoriosPage : ContentPage
{
	public RelatoriosPage()
	{
		InitializeComponent();
	}

	private async void OnBuscaAgendamentosClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("busca-agendamentos");
	}
}

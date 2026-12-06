namespace DialcronSB.Views;

public partial class BotaoHome : ContentView
{
	public BotaoHome()
	{
		InitializeComponent();
		BotaoVoltar.IsVisible = DeviceInfo.Platform == DevicePlatform.WinUI;
	}

	private async void OnVoltarClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("..");
	}

	private async void OnHomeClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("//MainPage");
	}
}

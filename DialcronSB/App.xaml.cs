using DialcronSB.Data;
using Microsoft.Extensions.DependencyInjection;

namespace DialcronSB;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		UserAppTheme = AppTheme.Light;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		TamanhoTexto.Aplicar();
		return new Window(new AppShell());
	}
}
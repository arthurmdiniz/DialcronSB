using DialcronSB.Data;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace DialcronSB.Views;

public partial class SobrePage : ContentPage
{
	public SobrePage()
	{
		InitializeComponent();
		VersaoLabel.Text = $"Versão {AppInfo.VersionString}";
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		if (!string.IsNullOrEmpty(PoliticaLabel.Text))
			return;

		try
		{
			using var stream = await FileSystem.OpenAppPackageFileAsync("PoliticaPrivacidade.txt");
			using var leitor = new StreamReader(stream);
			PoliticaLabel.Text = await leitor.ReadToEndAsync();
		}
		catch (Exception ex)
		{
			PoliticaLabel.Text = $"Não foi possível carregar o texto: {ex.Message}";
		}
	}

	private async void OnVerificarAtualizacoesClicked(object? sender, EventArgs e)
	{
		AtualizacoesBtn.IsEnabled = false;
		AtualizacoesBtn.Text = "Verificando...";

		try
		{
			var servico = new AtualizacaoService();
			var info = await servico.VerificarAsync();

			if (info is null)
			{
				await DisplayAlertAsync("Atualização", "Nenhuma release publicada para este aplicativo.", "OK");
				return;
			}

			if (!servico.EhMaisNova(info))
			{
				await DisplayAlertAsync("Atualização", $"Você já está na versão mais recente ({AppInfo.VersionString}).", "OK");
				return;
			}

			if (string.IsNullOrWhiteSpace(info.UrlApk))
			{
				var abrir = await DisplayAlertAsync(
					"Atualização",
					$"Versão {info.Tag} disponível, mas sem arquivo de instalação anexado. Deseja abrir a página da release?",
					"Abrir",
					"Agora não");

				if (abrir)
					await Browser.Default.OpenAsync(new Uri(info.UrlRelease), BrowserLaunchMode.SystemPreferred);

				return;
			}

			if (servico.PrecisaPermissaoInstalacao())
			{
				var abrir = await DisplayAlertAsync(
					"Permissão necessária",
					"Permita a instalação de aplicativos desta fonte nas configurações do Android e toque novamente em Verificar atualização.",
					"Abrir configurações",
					"Cancelar");

				if (abrir)
					servico.AbrirConfiguracoesInstalacao();

				return;
			}

			var mensagem = DeviceInfo.Platform == DevicePlatform.Android
				? $"Versão {info.Tag} disponível. A atualização é opcional. Deseja atualizar agora?"
				: $"Versão {info.Tag} disponível. A página da release será aberta no navegador para download manual. Continuar?";

			var atualizar = await DisplayAlertAsync("Atualização", mensagem, "Atualizar", "Agora não");

			if (atualizar)
				await servico.InstalarAsync(info.UrlApk, info.UrlRelease);
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Atualização", $"Não foi possível verificar a atualização: {ex.Message}", "OK");
		}
		finally
		{
			AtualizacoesBtn.Text = "Verificar atualização";
			AtualizacoesBtn.IsEnabled = true;
		}
	}
}

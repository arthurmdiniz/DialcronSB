using CommunityToolkit.Maui.Storage;
using DialcronSB.Data;
using DialcronSB.Data.DAO;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace DialcronSB.Views;

public partial class ConfiguracoesPage : ContentPage
{
	public ConfiguracoesPage()
	{
		InitializeComponent();
		VersaoLabel.Text = $"Versão {AppInfo.VersionString}";
	}

	private async void OnParametrosClicked(object? sender, EventArgs e)
	{
		await Navegacao.IrPara("parametros");
	}

	private async Task<string?> PedirSenhaBackupAsync()
	{
		while (true)
		{
			var senha = await DisplayPromptAsync(
				"Senha do backup",
				$"Crie uma senha para este backup (mínimo {SenhaBackup.TamanhoMinimo} caracteres, com letra, número e símbolo).",
				"Continuar",
				"Cancelar",
				maxLength: 64,
				keyboard: Keyboard.Text);

			if (senha is null)
				return null;

			try
			{
				SenhaBackup.Validar(senha);
			}
			catch (ArgumentException ex)
			{
				await DisplayAlertAsync("Senha do backup", ex.Message, "OK");
				continue;
			}

			var confirmacao = await DisplayPromptAsync(
				"Senha do backup",
				"Digite a senha novamente.",
				"Confirmar",
				"Cancelar",
				maxLength: 64,
				keyboard: Keyboard.Text);

			if (confirmacao is null)
				return null;

			if (confirmacao == senha)
				return senha;

			await DisplayAlertAsync("Senha do backup", "As senhas não conferem.", "OK");
		}
	}

	private async void OnBackupClicked(object? sender, EventArgs e)
	{
		try
		{
			var senha = await PedirSenhaBackupAsync();

			if (senha is null)
				return;

			var fileName = BackupDAO.BuildBackupFileName();

			if (DeviceInfo.Platform == DevicePlatform.Android)
			{
				var shareFile = Path.Combine(FileSystem.CacheDirectory, "sharing-root", fileName);
				await Database.Instance.ExportarBackupAsync(shareFile, senha);

				await Share.Default.RequestAsync(new ShareFileRequest
				{
					Title = "Backup do banco Dialcron",
					File = new ShareFile(shareFile)
				});
			}
			else
			{
				var tempFile = Path.Combine(FileSystem.CacheDirectory, fileName);
				await Database.Instance.ExportarBackupAsync(tempFile, senha);

				using var stream = File.OpenRead(tempFile);
				var result = await FileSaver.Default.SaveAsync(fileName, stream);
				File.Delete(tempFile);

				await DisplayAlertAsync(
					"Backup",
					result.IsSuccessful
						? $"Arquivo salvo em:\n{result.FilePath}"
						: "Não foi possível salvar o backup.",
					"OK");
			}
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Backup", ex.Message, "OK");
		}
	}

	private async void OnImportarBackupClicked(object? sender, EventArgs e)
	{
		var confirma = await DisplayAlertAsync(
			"Importar backup",
			"O banco de dados atual sera substituido pelo arquivo selecionado. Deseja continuar?",
			"Continuar",
			"Cancelar");

		if (!confirma)
			return;

		try
		{
			var tipos = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
			{
				{ DevicePlatform.WinUI, new[] { ".dialcron", ".db" } },
				{ DevicePlatform.Android, new[] { "application/x-sqlite3", "application/octet-stream", "*/*" } }
			});

			var arquivo = await FilePicker.Default.PickAsync(new PickOptions
			{
				PickerTitle = "Selecione o arquivo de backup",
				FileTypes = tipos
			});

			if (arquivo is null)
				return;

			string? codigo = null;
			string? senhaBackup = null;

			if (Path.GetExtension(arquivo.FileName).Equals(".dialcron", StringComparison.OrdinalIgnoreCase))
			{
				if (Database.EhBackupComSenha(arquivo.FullPath))
				{
					senhaBackup = await DisplayPromptAsync(
						"Senha do backup",
						"Digite a senha deste backup.",
						"Continuar",
						"Cancelar",
						maxLength: 64,
						keyboard: Keyboard.Text);

					if (string.IsNullOrEmpty(senhaBackup))
						return;
				}

				codigo = await DisplayPromptAsync(
					"Código de recuperação",
					"Digite o código de recuperação anotado para este backup.",
					"Restaurar",
					"Cancelar",
					maxLength: 14,
					keyboard: Keyboard.Text);

				if (string.IsNullOrWhiteSpace(codigo))
					return;
			}
			else
			{
				var continuar = await DisplayAlertAsync(
					"Backup sem código",
					"Este arquivo não tem código de recuperação. Os dados serão cifrados com a chave deste aparelho, mas não poderão ser restaurados em outro aparelho. Deseja continuar?",
					"Continuar",
					"Cancelar");

				if (!continuar)
					return;
			}

			await Database.Instance.ImportarBackupAsync(arquivo.FullPath, codigo, senhaBackup);
			await DisplayAlertAsync("Importar backup", "Backup importado com sucesso.", "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Importar backup", $"Não foi possível importar o backup: {ex.Message}", "OK");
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

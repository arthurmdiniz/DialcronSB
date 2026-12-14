using System.Globalization;
using CommunityToolkit.Maui.Storage;
using DialcronSB.Data;
using DialcronSB.Data.DAO;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace DialcronSB.Views;

public partial class BackupPage : ContentPage
{
	public BackupPage()
	{
		InitializeComponent();
		CompartilharBackupBtn.IsVisible = DeviceInfo.Platform == DevicePlatform.Android;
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
			var tempFile = Path.Combine(FileSystem.CacheDirectory, fileName);
			await Database.Instance.ExportarBackupAsync(tempFile, senha);

			try
			{
				var caminho = await BackupLocal.SalvarAsync(tempFile, fileName);
				await DisplayAlertAsync("Backup", $"Backup salvo em:\n{caminho}", "OK");
			}
			finally
			{
				File.Delete(tempFile);
			}
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Backup", ex.Message, "OK");
		}
	}

	private async void OnCompartilharBackupClicked(object? sender, EventArgs e)
	{
		try
		{
			var senha = await PedirSenhaBackupAsync();

			if (senha is null)
				return;

			var fileName = BackupDAO.BuildBackupFileName();
			var shareFile = Path.Combine(FileSystem.CacheDirectory, "sharing-root", fileName);
			await Database.Instance.ExportarBackupAsync(shareFile, senha);

			await Share.Default.RequestAsync(new ShareFileRequest
			{
				Title = "Backup do banco Dialcron",
				File = new ShareFile(shareFile)
			});
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Backup", ex.Message, "OK");
		}
	}

	private async void OnEnviarSuporteClicked(object? sender, EventArgs e)
	{
		try
		{
			var confirma = await DisplayAlertAsync(
				"Enviar para o suporte",
				"Este arquivo contém dados de clientes. Envie somente para o suporte oficial do Dialcron.",
				"Continuar",
				"Cancelar");

			if (!confirma)
				return;

			var codigo = CodigoRecuperacao.Gerar();

			await DisplayAlertAsync(
				"Código de envio",
				$"Código deste envio: {CodigoRecuperacao.Formatar(codigo)}\n\nPasse o código ao suporte por outro canal (telefone ou outra mensagem), nunca junto com o arquivo. O código vale só para este arquivo e não fica guardado no aparelho.",
				"Gerar arquivo");

			var fileName = $"DialcronSB_Suporte_{DateTime.Now.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)}.dialcron";

			if (DeviceInfo.Platform == DevicePlatform.Android)
			{
				var shareFile = Path.Combine(FileSystem.CacheDirectory, "sharing-root", fileName);
				await Database.Instance.ExportarSuporteAsync(shareFile, codigo);

				await Share.Default.RequestAsync(new ShareFileRequest
				{
					Title = "Backup para o suporte Dialcron",
					File = new ShareFile(shareFile)
				});
			}
			else
			{
				var tempFile = Path.Combine(FileSystem.CacheDirectory, fileName);
				await Database.Instance.ExportarSuporteAsync(tempFile, codigo);

				using var stream = File.OpenRead(tempFile);
				var result = await FileSaver.Default.SaveAsync(fileName, stream);
				File.Delete(tempFile);

				await DisplayAlertAsync(
					"Enviar para o suporte",
					result.IsSuccessful
						? $"Arquivo salvo em:\n{result.FilePath}"
						: "Não foi possível salvar o arquivo.",
					"OK");
			}
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Enviar para o suporte", ex.Message, "OK");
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
}

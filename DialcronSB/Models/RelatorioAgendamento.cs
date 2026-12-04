using System.Globalization;
using DialcronSB.Data;
using SQLite;

namespace DialcronSB.Models;

public class RelatorioAgendamento
{
	public int Id { get; set; }

	public string DtaAtendimento { get; set; } = string.Empty;

	public string Situacao { get; set; } = string.Empty;

	public double Valor { get; set; }

	public string? NomeCliente { get; set; }

	public string NomeProfissional { get; set; } = string.Empty;

	[Ignore]
	public string Servicos { get; set; } = string.Empty;

	[Ignore]
	public string DataHorario => DateTime.TryParseExact(DtaAtendimento, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
		? $"{Formatador.DataParaTela(data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))} {data.ToString("HH:mm", CultureInfo.InvariantCulture)}"
		: DtaAtendimento;

	[Ignore]
	public string ClienteExibicao => string.IsNullOrWhiteSpace(NomeCliente) ? "(sem cliente)" : NomeCliente;

	[Ignore]
	public string SituacaoTexto => Situacao switch
	{
		"a" => "Agendado",
		"v" => "Confirmado",
		"f" => "Concluído",
		"n" => "Não compareceu",
		_ => Situacao
	};

	[Ignore]
	public string ValorExibicao => $"R$ {Valor:N2}";

	[Ignore]
	public string DetalheExibicao => $"{NomeProfissional} - {SituacaoTexto} - {ValorExibicao}";
}

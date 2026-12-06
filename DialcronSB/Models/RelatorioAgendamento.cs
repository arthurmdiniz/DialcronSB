using System.Globalization;
using DialcronSB.Data;
using Microsoft.Maui.Layouts;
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
	public bool MostrarData { get; set; }

	[Ignore]
	public bool MostrarProfissional { get; set; } = true;

	[Ignore]
	public GridLength LarguraProfissional { get; set; } = GridLength.Star;

	[Ignore]
	public string HorarioExibicao => MostrarData
		? Formatador.DataHoraParaTela(DtaAtendimento)
		: Formatador.HoraParaTela(DtaAtendimento);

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
}

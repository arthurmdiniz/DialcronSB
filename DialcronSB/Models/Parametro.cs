using SQLite;

namespace DialcronSB.Models;

[Table("app_parametro")]
public class Parametro
{
	[PrimaryKey, Column("chave")]
	public string Chave { get; set; } = string.Empty;

	[Column("valor")]
	public string Valor { get; set; } = string.Empty;
}

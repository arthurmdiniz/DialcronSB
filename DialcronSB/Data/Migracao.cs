using SQLite;

namespace DialcronSB.Data;

public static class Migracao
{
	public const int VersaoAtual = 4;

	private const string DdlCadAtendimento = @"CREATE TABLE {0} (
    unidade               INTEGER NOT NULL,
    id                    INTEGER PRIMARY KEY AUTOINCREMENT,
    cliente               INTEGER,
    descricao             TEXT,
    situacao              TEXT,
    dta_criacao           TEXT,
    dta_encerramento      TEXT,
    usuario_criacao       INTEGER,
    usuario_encerramento  INTEGER,
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade),
    FOREIGN KEY (cliente) REFERENCES cad_cliente(cliente),
    FOREIGN KEY (usuario_criacao) REFERENCES cad_usuario(id),
    FOREIGN KEY (usuario_encerramento) REFERENCES cad_usuario(id)
)";

	private const string DdlBelServico = @"CREATE TABLE {0} (
    unidade          INTEGER NOT NULL,
    id               INTEGER PRIMARY KEY AUTOINCREMENT,
    nome             TEXT NOT NULL,
    preco            REAL NOT NULL DEFAULT 0,
    duracao_minutos  INTEGER NOT NULL DEFAULT 30,
    ativo            TEXT NOT NULL DEFAULT 'S',
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade)
)";

	private const string DdlBelProfissional = @"CREATE TABLE {0} (
    unidade         INTEGER NOT NULL,
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    nome            TEXT NOT NULL,
    especialidade   TEXT,
    ddd_telefone    INTEGER,
    telefone        INTEGER,
    ddd_celular     INTEGER,
    celular         INTEGER,
    ddd_outros      INTEGER,
    telefone_outros INTEGER,
    ativo           TEXT NOT NULL DEFAULT 'S',
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade)
)";

	private const string DdlBelTipoAtendimento = @"CREATE TABLE {0} (
    unidade              INTEGER NOT NULL,
    id                   INTEGER PRIMARY KEY AUTOINCREMENT,
    des_tipo_atendimento TEXT NOT NULL,
    ativo                TEXT NOT NULL DEFAULT 'S',
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade)
)";

	private const string DdlBelAtendimento = @"CREATE TABLE {0} (
    unidade           INTEGER NOT NULL,
    id                INTEGER PRIMARY KEY AUTOINCREMENT,
    atendimento       INTEGER NOT NULL,
    profissional      INTEGER NOT NULL,
    tipo_atendimento  INTEGER,
    dta_atendimento   TEXT NOT NULL,
    dta_criacao       TEXT DEFAULT (datetime('now')),
    dta_encerramento  TEXT,
    situacao          TEXT NOT NULL DEFAULT 'a',
    valor             REAL NOT NULL DEFAULT 0,
    pago              INTEGER NOT NULL DEFAULT 0,
    observacao        TEXT,
    forma_pagamento   TEXT,
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade),
    FOREIGN KEY (atendimento) REFERENCES cad_atendimento(id),
    FOREIGN KEY (profissional) REFERENCES bel_profissional(id),
    FOREIGN KEY (tipo_atendimento) REFERENCES bel_tipo_atendimento(id)
)";

	private const string DdlBelAtendimentoServico = @"CREATE TABLE {0} (
    unidade     INTEGER NOT NULL,
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    atendimento INTEGER NOT NULL,
    servico     INTEGER NOT NULL,
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade),
    FOREIGN KEY (atendimento) REFERENCES bel_atendimento(id),
    FOREIGN KEY (servico) REFERENCES bel_servico(id)
)";

	private const string DdlAppParametro = @"CREATE TABLE IF NOT EXISTS app_parametro (
    chave  TEXT PRIMARY KEY NOT NULL,
    valor  TEXT NOT NULL
)";

	private static readonly string[] Indices =
	[
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_unidade ON bel_atendimento(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_atendimento ON bel_atendimento(atendimento)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_dta ON bel_atendimento(dta_atendimento)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_profissional ON bel_atendimento(profissional)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_tipo_atendimento ON bel_atendimento(tipo_atendimento)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_servico_unidade ON bel_atendimento_servico(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_bel_atendimento_servico_atendimento ON bel_atendimento_servico(atendimento)",
		"CREATE INDEX IF NOT EXISTS idx_bel_profissional_unidade ON bel_profissional(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_bel_servico_unidade ON bel_servico(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_bel_tipo_atendimento_unidade ON bel_tipo_atendimento(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_cad_atendimento_cliente ON cad_atendimento(cliente)",
		"CREATE INDEX IF NOT EXISTS idx_cad_atendimento_dta_criacao ON cad_atendimento(dta_criacao)",
		"CREATE INDEX IF NOT EXISTS idx_cad_atendimento_situacao ON cad_atendimento(situacao)",
		"CREATE INDEX IF NOT EXISTS idx_cad_atendimento_unidade ON cad_atendimento(unidade)",
		"CREATE INDEX IF NOT EXISTS idx_cad_unidade_cliente ON cad_unidade(cliente)"
	];

	public static async Task AplicarAsync(SQLiteAsyncConnection connection, string caminhoBanco)
	{
		var versao = await connection.ExecuteScalarAsync<int>("PRAGMA user_version");

		if (versao >= VersaoAtual)
			return;

		var caminhoBackup = Path.Combine(
			Path.GetDirectoryName(caminhoBanco) ?? string.Empty,
			$"DialcronSBDB_antes_v{VersaoAtual}.db");

		if (File.Exists(caminhoBackup))
			File.Delete(caminhoBackup);

		await connection.ExecuteAsync("VACUUM INTO ?", caminhoBackup);

		await connection.ExecuteAsync("PRAGMA foreign_keys = OFF");

		try
		{
			await connection.RunInTransactionAsync(conn =>
			{
				if (versao < 1)
				{
					RecriarCadAtendimento(conn);
					RecriarTabela(conn, "bel_servico", DdlBelServico, "unidade, id, nome, preco, duracao_minutos, ativo", "unidade, id, nome, preco, duracao_minutos, ativo");
					RecriarTabela(conn, "bel_profissional", DdlBelProfissional, "unidade, id, nome, especialidade, ddd_telefone, telefone, ddd_celular, celular, ddd_outros, telefone_outros, ativo", "unidade, id, nome, especialidade, ddd_telefone, telefone, ddd_celular, celular, ddd_outros, telefone_outros, ativo");
					RecriarTabela(conn, "bel_tipo_atendimento", DdlBelTipoAtendimento, "unidade, id, des_tipo_atendimento, ativo", "unidade, id, des_tipo_atendimento, ativo");
					RecriarBelAtendimento(conn);
					RecriarBelAtendimentoServico(conn);

					foreach (var indice in Indices)
						conn.Execute(indice);
				}

				if (versao < 2)
					conn.Execute(DdlAppParametro);

				if (versao < 3)
					AdicionarValorAtendimentoServico(conn);

				if (versao < 4)
					conn.Execute("ALTER TABLE bel_atendimento DROP COLUMN dta_criacao");

				conn.Execute($"PRAGMA user_version = {VersaoAtual}");
			});
		}
		catch (Exception ex)
		{
			throw new InvalidOperationException($"Não foi possível atualizar o banco. Backup salvo em: {caminhoBackup}. {ex.Message}", ex);
		}
		finally
		{
			await connection.ExecuteAsync("PRAGMA foreign_keys = ON");
		}
	}

	private static void RecriarCadAtendimento(SQLiteConnection conn)
	{
		const string colunas = "unidade, id, cliente, descricao, situacao, dta_criacao, dta_encerramento, usuario_criacao, usuario_encerramento";
		RecriarTabela(conn, "cad_atendimento", DdlCadAtendimento, colunas, colunas);
	}

	private static void RecriarBelAtendimento(SQLiteConnection conn)
	{
		var tipo = ExisteColuna(conn, "bel_atendimento", "tipo_atendimento") ? "tipo_atendimento" : "NULL";
		var forma = ExisteColuna(conn, "bel_atendimento", "forma_pagamento") ? "forma_pagamento" : "NULL";

		RecriarTabela(
			conn,
			"bel_atendimento",
			DdlBelAtendimento,
			"unidade, id, atendimento, profissional, tipo_atendimento, dta_atendimento, dta_criacao, dta_encerramento, situacao, valor, pago, observacao, forma_pagamento",
			$"(SELECT ca.unidade FROM cad_atendimento ca WHERE ca.id = bel_atendimento.atendimento), id, atendimento, profissional, {tipo}, dta_atendimento, dta_criacao, dta_encerramento, situacao, valor, pago, observacao, {forma}");
	}

	private static void RecriarBelAtendimentoServico(SQLiteConnection conn)
	{
		RecriarTabela(
			conn,
			"bel_atendimento_servico",
			DdlBelAtendimentoServico,
			"unidade, id, atendimento, servico",
			"(SELECT ba.unidade FROM bel_atendimento ba WHERE ba.id = bel_atendimento_servico.atendimento), id, atendimento, servico");
	}

	private static void AdicionarValorAtendimentoServico(SQLiteConnection conn)
	{
		conn.Execute("ALTER TABLE bel_atendimento_servico ADD COLUMN valor REAL NOT NULL DEFAULT 0");
		conn.Execute("UPDATE bel_atendimento_servico SET valor = COALESCE((SELECT s.preco FROM bel_servico s WHERE s.id = bel_atendimento_servico.servico), 0)");
	}

	private static void RecriarTabela(SQLiteConnection conn, string tabela, string ddl, string colunas, string selecao)
	{
		var temporaria = $"nova_{tabela}";

		conn.Execute(string.Format(ddl, temporaria));
		conn.Execute($"INSERT INTO {temporaria} ({colunas}) SELECT {selecao} FROM {tabela}");
		conn.Execute($"DROP TABLE {tabela}");
		conn.Execute($"ALTER TABLE {temporaria} RENAME TO {tabela}");
	}

	private static bool ExisteColuna(SQLiteConnection conn, string tabela, string coluna)
	{
		return conn.ExecuteScalar<int>("SELECT COUNT(*) FROM pragma_table_info(?) WHERE name = ?", tabela, coluna) > 0;
	}
}

-- ============================================
-- Dialcron - Schema SQLite (Revisao 1)
-- Versao do schema: PRAGMA user_version = 1
-- Referencia da estrutura usada pelo seed (Resources/Raw/DialcronSB_PADRAO.db)
-- e pela migracao automatica (Data/Migracao.cs). Historico: DialcronSB-Rev0.sql
-- ============================================

PRAGMA foreign_keys = ON;

-- ============================================
-- TABELAS GLOBAIS (compartilhadas entre segmentos)
-- ============================================

CREATE TABLE IF NOT EXISTS cad_unidade (
    id_unidade      INTEGER PRIMARY KEY AUTOINCREMENT,
    nome_fantasia   TEXT,
    razao_social    TEXT,
    cnpj            TEXT,
    insc_estadual   TEXT,
    insc_municipal  TEXT,
    cep             INTEGER,
    logradouro      TEXT,
    numero          INTEGER,
    bairro          TEXT,
    complemento     TEXT,
    municipio       TEXT,
    uf              TEXT,
    pais            TEXT,
    email           TEXT,
    ddd             INTEGER,
    telefone        INTEGER,
    cliente         INTEGER,
    FOREIGN KEY (cliente) REFERENCES cad_cliente(cliente)
);

CREATE TABLE IF NOT EXISTS cad_cliente (
    cliente        INTEGER PRIMARY KEY AUTOINCREMENT,
    nome           TEXT,
    logradouro     TEXT,
    numero         INTEGER,
    cpf_cnpj       TEXT,
    dta_nascimento TEXT,            -- DATE
    dta_criacao    TEXT,            -- DATE
    ddd_telefone   INTEGER,
    telefone       INTEGER,
    ddd_celular    INTEGER,
    celular        INTEGER,
    email          TEXT,
    sexo           TEXT             -- M/F
);

CREATE TABLE IF NOT EXISTS cad_usuario (
    id             INTEGER PRIMARY KEY AUTOINCREMENT,
    login          TEXT,
    senha          TEXT,
    nome           TEXT,
    perfil         TEXT,
    email          TEXT,
    grupo          INTEGER,
    ativo          TEXT NOT NULL DEFAULT 'S',
    dta_criacao    TEXT,            -- DATE
    dta_inativacao TEXT             -- DATE
);

-- Atendimento (registro global). unidade e a 1a coluna.
CREATE TABLE IF NOT EXISTS cad_atendimento (
    unidade               INTEGER NOT NULL,
    id                    INTEGER PRIMARY KEY AUTOINCREMENT,
    cliente               INTEGER,
    descricao             TEXT,
    situacao              TEXT,
    dta_criacao           TEXT,            -- DATETIME
    dta_encerramento      TEXT,            -- DATETIME
    usuario_criacao       INTEGER,
    usuario_encerramento  INTEGER,
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade),
    FOREIGN KEY (cliente) REFERENCES cad_cliente(cliente),
    FOREIGN KEY (usuario_criacao) REFERENCES cad_usuario(id),
    FOREIGN KEY (usuario_encerramento) REFERENCES cad_usuario(id)
);

-- ============================================
-- TABELAS SEGMENTO SALAO (bel_*)
-- ============================================

CREATE TABLE IF NOT EXISTS bel_servico (
    unidade         INTEGER NOT NULL,
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    nome            TEXT NOT NULL,
    preco           REAL NOT NULL DEFAULT 0,
    duracao_minutos INTEGER NOT NULL DEFAULT 30,
    ativo           TEXT NOT NULL DEFAULT 'S',
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade)
);

CREATE TABLE IF NOT EXISTS bel_profissional (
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
);

CREATE TABLE IF NOT EXISTS bel_tipo_atendimento (
    unidade              INTEGER NOT NULL,
    id                   INTEGER PRIMARY KEY AUTOINCREMENT,
    des_tipo_atendimento TEXT NOT NULL,
    ativo                TEXT NOT NULL DEFAULT 'S',
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade)
);

-- Atendimento do salao (campos especificos do segmento)
-- situacao: a=Agendado, v=Confirmado, f=Concluido, c=Cancelado, n=Nao compareceu
-- pago: 0=Nao, 1=Sim
CREATE TABLE IF NOT EXISTS bel_atendimento (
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
);

-- Tabela pivo: atendimento x servico (N:N)
CREATE TABLE IF NOT EXISTS bel_atendimento_servico (
    unidade     INTEGER NOT NULL,
    id          INTEGER PRIMARY KEY AUTOINCREMENT,
    atendimento INTEGER NOT NULL,
    servico     INTEGER NOT NULL,
    FOREIGN KEY (unidade) REFERENCES cad_unidade(id_unidade),
    FOREIGN KEY (atendimento) REFERENCES bel_atendimento(id),
    FOREIGN KEY (servico) REFERENCES bel_servico(id)
);

-- ============================================
-- INDICES (15)
-- ============================================

CREATE INDEX IF NOT EXISTS idx_bel_atendimento_unidade ON bel_atendimento(unidade);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_atendimento ON bel_atendimento(atendimento);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_dta ON bel_atendimento(dta_atendimento);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_profissional ON bel_atendimento(profissional);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_tipo_atendimento ON bel_atendimento(tipo_atendimento);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_servico_unidade ON bel_atendimento_servico(unidade);
CREATE INDEX IF NOT EXISTS idx_bel_atendimento_servico_atendimento ON bel_atendimento_servico(atendimento);
CREATE INDEX IF NOT EXISTS idx_bel_profissional_unidade ON bel_profissional(unidade);
CREATE INDEX IF NOT EXISTS idx_bel_servico_unidade ON bel_servico(unidade);
CREATE INDEX IF NOT EXISTS idx_bel_tipo_atendimento_unidade ON bel_tipo_atendimento(unidade);
CREATE INDEX IF NOT EXISTS idx_cad_atendimento_cliente ON cad_atendimento(cliente);
CREATE INDEX IF NOT EXISTS idx_cad_atendimento_dta_criacao ON cad_atendimento(dta_criacao);
CREATE INDEX IF NOT EXISTS idx_cad_atendimento_situacao ON cad_atendimento(situacao);
CREATE INDEX IF NOT EXISTS idx_cad_atendimento_unidade ON cad_atendimento(unidade);
CREATE INDEX IF NOT EXISTS idx_cad_unidade_cliente ON cad_unidade(cliente);

PRAGMA user_version = 1;

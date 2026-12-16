# AGENTS.md - Guia para Assistentes de Codigo

## Projeto

**Dialcron** - App de agendamento para salao de beleza, multiplataforma (Windows + Android). Mapeado a partir do banco Dialcron3 (MySQL).

## Stack Tecnologica

| Componente       | Tecnologia                        |
|------------------|-----------------------------------|
| Framework        | .NET MAUI                         |
| Arquitetura      | Code-behind + DAO (2 camadas)     |
| ORM              | sqlite-net-pcl                    |
| Calendario       | Plugin.Maui.Calendar              |
| Linguagem        | C#                                |

## Padroes e Convencoes

### Arquitetura

- **2 camadas**: Models + DAO (dados) e Views/Pages (interface)
- Pages XAML chamam os DAOs diretamente no code-behind (sem ViewModel)
- **DAO Pattern** para acesso a banco de dados (cada entidade tem seu DAO)
- **Injecao de dependencia** via `MauiProgram.cs`

### Nomenclatura

- Models: substantivos no singular (`Cliente`, `Servico`, `Profissional`, `Atendimento`)
- DAOs: `{NomeModel}DAO` (`ClienteDAO`, `ServicoDAO`, etc.)
- Views: `{NomeFeature}Page.xaml` (XAML + code-behind `{NomeFeature}Page.xaml.cs`)
- Metodos CRUD: `GetAllAsync`, `GetByIdAsync`, `InsertAsync`, `UpdateAsync`, `DeleteAsync`
- Propriedades: PascalCase
- Variaveis locais: camelCase
- Privados: `_camelCase` com underscore

### Nomenclatura de Tabelas (SQLite)

- **`cad_*`** = Tabelas GLOBAIS (clientes, unidades, usuarios, atendimentos, etc.)
- **`bel_*`** = Tabelas do segmento SALAO DE BELEZA
- Colunas: manter padrao MySQL (`dta_agendamento`, `dta_criacao`, `ativo`, etc.)

### Codigo

- Usar `async/await` para todas as operacoes com banco de dados
- Chamar os DAOs direto no code-behind das Pages (sem ViewModel)
- Cadastros (Servico, Profissional, Cliente): depois de salvar, deselecionar o item e limpar o formulario (`LimparFormulario`), para que digitar um nome novo crie outro registro
- Telefone de Cliente: ao colar `+55...` (12 ou 13 digitos comecando com 55), o DDD e o numero sao separados automaticamente (`OnMascaraTelefone`)
- Manter logica de negocios simples, concentrada nos DAOs
- Comentarios APENAS quando solicitado pelo usuario
- Nao adicionar emojis nos arquivos
- Campos obrigatorios: rotulo com ` *` na tela e validacao no DAO (`Validar`, lanca `ArgumentException`). Obrigatorios: Unidade (nome fantasia), Cliente (nome), Servico (unidade, nome, duracao), Profissional (unidade, nome) e Agenda (unidade, cliente, profissional, ao menos um servico, data, hora, situacao)

## Estrutura de Arquivos

```
.github/
└── workflows/
    └── build.yml                 # CI/CD: compila Windows + Android
.gitignore                        # Ignora build outputs; permite versionar DialcronSB/DialcronSB/build/DialcronSBDB.db e o seed
Documentacao/                     # Artefatos de requisitos e documentacao
├── SalaoDiagrama.drawio          # Diagrama de classes (editavel)
├── SalaoDiagrama-Classe.drawio.png # Diagrama de classes (exportado)
├── SalaoDiagrama-DER.drawio.png  # Diagrama DER (exportado)
├── Dialcron30SL.docx             # Documento de Especificacao de Software
├── Dialcron30SL.pptx             # Apresentacao (pitch)
├── DialcronSB.sql                # Script de criacao do banco (SQLite)
├── DialcronMySQL.sql             # Banco original Dialcron3 (MySQL)
├── CriacaoDeTelas.md             # Guia de criacao de telas
├── Paleta.txt                    # Paleta de cores
├── PR-TEMPLATE.txt               # Modelo padrao de descricao de pull request
└── TemplateUNA.pptx              # Template da apresentacao
DocumentacaoPrivada/             # Arquivos locais (ignorados pelo git; nao vao para o repositorio remoto)
DialcronSB/                       # Raiz da solucao (DialcronSB.slnx)
└── DialcronSB/                   # Projeto MAUI: os caminhos abaixo sao relativos a esta pasta
    ├── DialcronSB.csproj
    ├── Directory.Build.props     # Saida em build/, exe DialcronSB-Win-<Config> e publish standalone em release/
    ├── DialcronSB-Release.lnk    # Atalho para build/DialcronSB-Win-Release.exe
    ├── build/                    # Saida de compilacao (gerada; nao versionada, exceto o banco se permitido no .gitignore)
    ├── release/                  # Publicacao standalone (gerada; nao versionada)
    ├── publish.ps1               # Script de publicacao
    ├── Resources/
    │   ├── Raw/
    │   │   └── DialcronSB_PADRAO.db  # Banco-padrao (seed), versionado e embutido no app
    │   ├── Styles/
    │   │   ├── Colors.xaml       # Cores da paleta (Paleta.txt)
    │   │   └── Styles.xaml       # Estilos globais (inclui ItemListaSelecao para itens de lista)
    │   ├── Images/, Fonts/, AppIcon/, Splash/
    ├── Models/                   # Modelos do dominio: Unidade, Servico, Profissional, Cliente, Atendimento, Parametro, RelatorioAgendamento
    ├── Data/
    │   ├── Database.cs           # Singleton + caminhos platform-specific
    │   ├── Migracao.cs           # Migracao de schema por PRAGMA user_version
    │   ├── ChaveBanco.cs         # Chave do banco e chave protegida do codigo de recuperacao (SecureStorage)
    │   ├── CodigoRecuperacao.cs  # Geracao, formatacao e protecao da chave (PBKDF2-SHA256 + AES-GCM)
    │   ├── SenhaBackup.cs        # Validacao e cifragem da senha do backup (.dialcron)
    │   ├── AtualizacaoService.cs # Verificacao de nova versao (API de releases do GitHub)
    │   ├── CadastrosPendentes.cs # Lista de cadastros faltantes para agendar
    │   ├── Conversor.cs          # Conversoes de valores
    │   ├── Formatador.cs         # Formatacao de exibicao
    │   ├── TamanhoTexto.cs       # Tamanho de fonte configuravel
    │   └── DAO/                  # BackupDAO, UnidadeDAO, ServicoDAO, ProfissionalDAO, ClienteDAO, AtendimentoDAO, ParametroDAO, RelatorioDAO
    ├── Views/                    # Pages XAML + code-behind (Agenda, Cadastros, Cliente, Unidade, Servico, Profissional, Parametros, Relatorios, Configuracoes, Backup, Sobre, BuscaAgendamentos, ...)
    │   ├── Navegacao.cs          # Auxiliar de navegacao
    │   └── Mascara.cs            # Mascaras de entrada
    ├── Platforms/                # Codigo e recursos por plataforma (Windows, Android, iOS, MacCatalyst)
    ├── MainPage.xaml             # Tela inicial: atalhos (cadastros, unidade, servico, profissional, agenda, backup, configuracoes) + Restaurar backup (vai para a tela Backup)
    ├── App.xaml.cs               # Validacao de banco na inicializacao
    ├── AppShell.xaml             # Shell de navegacao
    └── MauiProgram.cs            # Configuracao DI + startup
```

Fora do projeto MAUI:
- `AGENTS-HOTRELOAD.md` (raiz): plano de hot reload no VS Code; ver secao "Abrir no VS Code"
- `.vscode/` (raiz): configuracoes de debug e hot reload
- `Documentacao/plano.md`, `DialcronSB-Rev0.sql`, `DialcronSB-Rev1.sql` e `DialcronSB_Padrao.db`: artefatos de documentacao e revisoes do banco

## Inicializacao do Banco de Dados

### Caminhos por Plataforma

Definidos em `Database.BuildDbPath()`:

- **Windows**: `AppDomain.CurrentDomain.BaseDirectory` (ao lado do .exe, sem subpasta; com a saida consolidada, fica em `DialcronSB/DialcronSB/build/` ou `DialcronSB/DialcronSB/release/`)
- **Android**: `FileSystem.AppDataDirectory` + `DialcronAgendamentos` (= `FilesDir/DialcronAgendamentos/DialcronSBDB.db`)
- O `ApplicationId` e `br.com.dialcron.salao`; trocar o pacote exige desinstalar o app anterior

### Banco-Padrao (seed embutido)

- O arquivo `DialcronSB/DialcronSB/Resources/Raw/DialcronSB_PADRAO.db` e o banco vazio com as 9 tabelas (schema identico ao `Documentacao/DialcronSB.sql`)
- Por estar em `Resources/Raw/**`, ele e embutido no pacote automaticamente pelo `MauiAsset` do `.csproj`
- No primeiro uso, `CreateDatabaseAsync()` copia o seed do pacote (`FileSystem.OpenAppPackageFileAsync`) para `DbPath`
- No Android o `.db` fica na pasta privada do app: sem permissao, invisivel no gerenciador de arquivos e apagado ao desinstalar. Inspecao via `adb shell run-as br.com.dialcron.salao ls files/DialcronAgendamentos/`

### Fluxo de Inicializacao (MainPage.OnAppearing)

```
MainPage aparece
  -> Database.Instance.InitializeAsync()
    -> ja inicializado? SIM: retorna a mesma conexao
    -> DatabaseExists()? SIM: OpenConnectionAsync()
                     NAO: CreateDatabaseAsync() (copia o seed)
    -> PRAGMA foreign_keys = ON
```

### Metodos Database.cs

- `Instance` (singleton estatico) - acessado direto pelas Pages (`AppShell`/`App` sao instanciados com `new`, sem DI)
- `DbPath` (propriedade estatica) - caminho do banco por plataforma
- `DatabaseExists()` - verifica se o arquivo existe
- `CreateDatabaseAsync()` - cria diretorio + copia o seed do pacote
- `OpenConnectionAsync()` - abre a conexao e ativa `PRAGMA foreign_keys = ON`
- `InitializeAsync()` - idempotente: cria o banco se faltar e devolve a `SQLiteAsyncConnection`

### Migracao de Schema

- Referencia do schema: `DocumentacaoPrivada/arquivo.sql` (estrutura padrao, sem os INSERTs de exemplo, que ficam fora do seed)
- Versao do schema em `PRAGMA user_version` (atual: 4). O seed embutido ja sai com versao 1 e passa pelas migracoes ate a atual
- `Data/Migracao.cs` roda em `Database.OpenConnectionAsync()` (criacao, abertura e importacao de backup). Quando `user_version` e menor que a versao do app:
  - gera `DialcronSBDB_antes_v1.db` (VACUUM INTO) ao lado do banco
  - recria as tabelas na ordem do padrao dentro de uma transacao e cria os 15 indices
  - se falhar, a transacao e desfeita e a mensagem informa o caminho do backup
- Ao criar uma nova versao, adicionar um passo novo em `Migracao` e incrementar `VersaoAtual`
- Arquivo `.db` de 0 bytes e tratado como banco ausente (criado a partir do seed)

### Banco Versionado (sincronizacao entre PCs)

- O seed `DialcronSB/DialcronSB/Resources/Raw/DialcronSB_PADRAO.db` e versionado no git e serve de base para novos bancos
- O banco de trabalho `DialcronSB/DialcronSB/build/DialcronSBDB.db` e criado no primeiro uso (ao lado do `.exe`); o `.gitignore` permite versiona-lo, mas a pasta `build/` e gerada sob demanda e normalmente nao contem o banco no repositorio
- O target `CopySeedDatabase` (pos-publish) apenas remove o `.pdb` de debug; nao copia banco
- O `.gitignore` permite versionar `DialcronSB/DialcronSB/build/DialcronSBDB.db` e `DialcronSB/DialcronSB/Resources/Raw/*.db` (seed), ignorando os demais `*.db`
- A sincronizacao vale **apenas entre PCs**; no Android o banco vive no aparelho (use Backup/Restore para levar dados entre dispositivos)
- Cuidado: por ser binario, editar o banco em varios PCs ao mesmo tempo gera conflito de merge (sincronizar um PC por vez)

## Cifragem e Codigo de Recuperacao

- Banco cifrado com SQLCipher (AES-256). Chave aleatoria de 32 bytes em hexadecimal, guardada no `SecureStorage` com a chave `chave_banco` (`Data/ChaveBanco.cs`).
- Codigo de recuperacao: 12 caracteres de `ABCDEFGHJKLMNPQRSTUVWXYZ23456789`, exibido como `XXXX-XXXX-XXXX` (`Data/CodigoRecuperacao.cs`). A chave e protegida com PBKDF2-SHA256 (200 mil iteracoes) + AES-GCM e guardada em `chave_recuperacao` (`SecureStorage`) e dentro do backup.
- O codigo so aparece na ativacao (`MainPage`): "Ver de novo" repete o mesmo codigo; a ativacao so avanca com "Anotei e guardei". Nao ha cancelamento.
- Primeiro uso sem banco: `MainPage` oferece "Restaurar backup" (vai para a tela Backup) ou "Criar banco novo" (ativacao). `Database.OpenConnectionAsync()` recusa abrir sem chave nem codigo, para nunca criar banco sem codigo de recuperacao.
- Abertura: `PRAGMA key = "x'<chave>'"` via `ExecuteScalarAsync` (com `ExecuteAsync` o `sqlite-net` falha). Na validacao e na conversao, a chave vai como `ATTACH DATABASE ... KEY 'x''<chave>'''`. Nao usar chave como blob (`x'...'` sem aspas): gera chave diferente.
- Conversao de banco em texto puro (`Database.CifrarArquivoAsync`): copia `.antes_cifrar`, `sqlcipher_export`, grava o `user_version` original no arquivo cifrado (o export nao copia), valida e so entao apaga a copia.

## Backup do Banco

- Tela Sobre (`Views/SobrePage`): versao, verificar atualizacao e politica de privacidade e termos. O texto fica em `Resources/Raw/PoliticaPrivacidade.txt` e deve acompanhar a revisao do advogado
- A tela Backup (`Views/BackupPage.xaml`, aberta pelo botao "Backup" da `MainPage`) reune: Fazer backup, Compartilhar backup (so Android), Importar backup e Enviar para o suporte
- Envio ao suporte (`Database.ExportarSuporteAsync`): o codigo temporario e gerado a cada envio, mostrado uma vez e nao fica guardado; o ZIP inclui `chave_banco.txt` para o suporte abrir o banco
- Nome padrao: `DialcronSB_Backup_yyyyMMddHHmm.dialcron` (`BackupDAO.BuildBackupFileName()`, com `InvariantCulture`)
- Formato com senha (padrao): `DSBP` + salt (16) + nonce (12) + tag (16) + ZIP cifrado com AES-GCM; chave por PBKDF2-SHA256 (200 mil) a partir da senha (`Data/SenhaBackup.cs`)
- Senha do backup: 8+ caracteres, com letra, numero e simbolo, digitada duas vezes. Nao e o codigo de recuperacao
- ZIP interno: `DialcronSBDB.db` (cifrado) e `chave_recuperacao.bin` (chave protegida pelo codigo)
- Importacao de `.dialcron`: pede a senha (se o arquivo tiver `DSBP`) e o codigo de recuperacao. Senha ou codigo errados nao alteram o banco atual
- Importacao de `.db` antigo (sem codigo): mostra aviso "Backup sem codigo" e cifra com a chave do aparelho; esse backup nao pode ser restaurado em outro aparelho
- A copia usa `VACUUM INTO` (snapshot consistente em arquivo unico); o destino e apagado antes, pois o comando falha se o arquivo ja existir
- Salvar (`Data/BackupLocal.cs`, implementacao por plataforma): gera o arquivo em `FileSystem.CacheDirectory` e copia para a pasta do aparelho; o temporario e removido ao concluir
  - **Windows** (`Platforms/Windows/BackupLocal.Windows.cs`): `Documentos\DialcronSB\Backup`
  - **Android** (`Platforms/Android/BackupLocal.Android.cs`): `Download/DialcronSB/Backup` via MediaStore (Android 10+, sem permissao); Android 9 ou anterior grava direto e pede `WRITE_EXTERNAL_STORAGE` (`maxSdkVersion="28"` no manifesto)
- **Compartilhar (Android)**: gera em `FileSystem.CacheDirectory/sharing-root` (pasta compartilhada pelo FileProvider do MAUI) e abre o seletor de apps via `Share.Default.RequestAsync`
- O `AndroidManifest.xml` nao precisa de mudanca: o FileProvider e registrado pelo proprio Essentials

## Publicacao Standalone

### Configuracao (Directory.Build.props)

- `SelfContained=true` (runtime embutido)
- `PublishTrimmed=false` (sem trimming para MAUI)
- `WindowsPackageType=None` no `.csproj` (app desempacotado)
- `PublishSingleFile=true` (Windows) - empacota runtime + app em um unico `.exe`
- `IncludeNativeLibrariesForSelfExtract=true` + `IncludeAllContentForSelfExtract=true` (extraem dlls nativas/UWP em runtime)
- `OutputPath` = `DialcronSB/DialcronSB/build/` (saida de build consolidada, sem subpastas no Windows) e `AssemblyName` = `DialcronSB-Win-$(Configuration)`
- `PublishDir` = `DialcronSB/DialcronSB/release/` - Resultado: o `release/` fica apenas com `DialcronSB-Win-Release.exe` (~250 MB); o `DialcronSBDB.db` e criado ao lado dele no primeiro uso

### Alvo MSBuild `CopySeedDatabase` (apos Publish)

- O target nao copia banco: o `DialcronSBDB.db` e criado no primeiro uso do app, nao na publicacao
- Remove o `DialcronSB.pdb` (symbols de debug) da saida de publicacao
- So roda no Windows (nao interfere no build Android/CI)

### Comandos

```bash
# Publicar (gera DialcronSB/DialcronSB/release/DialcronSB-Win-Release.exe; banco criado no 1o uso)
dotnet publish -c Release -f net10.0-windows10.0.19041.0
```

> Nota: publique SEM `-r win-x64` explicito. O MAUI Windows usa o runtime CoreCLR por padrao; forcar `-r win-x64` tenta baixar o runtime Mono e falha (NU1102).

### Limpeza de Idiomas

O target MSBuild `RemoveUnwantedLocales` roda apos Build e Publish, removendo pastas de idioma exceto:
- `pt-BR` (idioma principal)
- `en-us` (idioma fallback)
- `Platforms`, `Microsoft.UI.Xaml`, `NpuDetect` (pastas de sistema)

## CI/CD - GitHub Actions

Workflow: `.github/workflows/build.yml` - build automatico em push e pull request para `main` ou `develop`, e via `workflow_dispatch`.

### Fluxo de branches

- `feature/*` nasce de `develop` e mira `develop` no PR.
- `develop` e a branch de integracao: push e PR nela compilam e geram artifacts, mas **nao** criam Release.
- `develop -> main` e o unico fluxo que cria/atualiza o Release; a tag vem de `ApplicationDisplayVersion`. Todo PR para `main` deve bumpar a versao.
- `hotfix/*` nasce de `main`, vai para `main` (gera Release) e o mesmo commit volta para `develop`.

### Ambiente

- Runner: `windows-latest` (compila Windows e Android no mesmo job)
- .NET SDK `10.0.x` via `actions/setup-dotnet`
- JDK 21 via `actions/setup-java` (distribuicao Microsoft) - requisito do target Android no .NET 10 (API 36)
- `dotnet workload install maui --ignore-failed-sources`
- Android SDK via `android-actions/setup-android@v3` + `sdkmanager` (platforms/build-tools 35 e 36)

### Artifacts

- **Windows**: `Dialcron-Windows.zip` - pasta de publicacao standalone (`SelfContained`, sem precisa de .NET instalado)
- **Android**: APK em `Dialcron-Android`
  - Com secrets configuradas: `Release` assinado (`AndroidKeyStore=true`, `AndroidSigningKeyStore`, etc., `AndroidPackageFormat=apk`)
  - Sem secrets: `Debug` APK (assinado com o debug keystore, instalavel)

### Secrets para APK Release assinado

| Secret                       | Descricao                              |
|------------------------------|----------------------------------------|
| `ANDROID_KEYSTORE_BASE64`    | Keystore `.jks` codificado em base64   |
| `ANDROID_KEYSTORE_PASSWORD`  | Senha do keystore (store pass)         |
| `ANDROID_KEY_ALIAS`          | Alias da chave de assinatura           |
| `ANDROID_KEY_PASSWORD`       | Senha da chave                         |

O `ApplicationVersion` e auto-incrementado com `github.run_number`.

### Publicar APK Release assinado localmente

```bash
dotnet publish -f net10.0-android -c Release \
  -p:AndroidKeyStore=true \
  -p:AndroidSigningKeyStore=dialcron.keystore \
  -p:AndroidSigningKeyAlias=alias \
  -p:AndroidSigningKeyPass=senha \
  -p:AndroidSigningStorePass=senha \
  -p:AndroidPackageFormat=apk
```

## Dependencias NuGet

```bash
dotnet add package sqlite-net-pcl
dotnet add package Plugin.Maui.Calendar
dotnet add package CommunityToolkit.Maui
```

> `CommunityToolkit.Maui` esta fixado na **14.1.1**: a 15.x exige `Microsoft.Maui.Controls >= 10.0.90`, incompativel com o `MauiVersion 10.0.71` do projeto. O `UseMauiCommunityToolkit()` precisa estar no `MauiProgram.cs`.

> `SQLitePCLRaw.bundle_e_sqlcipher` esta fixado na **2.1.11** (banco cifrado com SQLCipher). O `sqlite-net-pcl` troca o provedor do SQLite a cada conexao nova: `Database.UsarSqlCipher()` precisa ser chamado depois de criar cada `SQLiteAsyncConnection` que use a chave.

## Abrir no VS Code (com F5 + Hot Reload)

As configuracoes de debug/hot reload ficam em `.vscode/` na **raiz do repositorio** (`.vscode/launch.json`, `tasks.json` e `settings.json`). Por isso, abra o VS Code na raiz:

```bash
cd C:\Git\DialcronSB
code .
```

- **F5** compila (`preLaunchTask`) e roda `DialcronSB/DialcronSB/build/DialcronSB-Win-Debug.exe` (Debug consolidado)
- **Hot Reload (C#)**: settings habilitam `csharp.experimental.debug.hotReload` + `hotReloadOnSave` — edicoes no code-behind aplicam ao salvar durante o debug
- Se abrir a subpasta `DialcronSB` como workspace, o F5 nao enxerga `.vscode` e o hot reload nao funciona
- XAML "ao vivo" (editar e ver na hora) e mais limitado no VS Code; o suporte pleno e no Visual Studio ou via `dotnet watch`
- Passo a passo completo (tasks.json, launch.json, settings.json): `AGENTS-HOTRELOAD.md` na raiz

## Comandos Uteis

```bash
# Restaurar pacotes
dotnet restore

# Compilar (Debug) - gera DialcronSB/DialcronSB/build/DialcronSB-Win-Debug.exe
dotnet build -f net10.0-windows10.0.19041.0

# Rodar no Windows (Debug)
dotnet run -f net10.0-windows10.0.19041.0

# Publicar standalone (Release) - gera DialcronSB/DialcronSB/release/DialcronSB-Win-Release.exe; banco criado no 1o uso
dotnet publish -c Release -f net10.0-windows10.0.19041.0

# Rodar no Android
dotnet run -f net10.0-android

# Gerar APK (unsigned ou Release assinado: ver secao CI/CD)
dotnet publish -f net10.0-android -c Release

# Limpar build
dotnet clean
```

## Mapeamento MySQL (Dialcron3) -> SQLite (Dialcron)

### Tabelas Globais

| MySQL            | SQLite          | Descricao                      |
|------------------|-----------------|--------------------------------|
| cad_unidade      | cad_unidade     | Unidades/filiais               |
| cad_cliente      | cad_cliente     | Clientes                       |
| cad_usuario      | cad_usuario     | Usuarios do sistema            |
| cad_atendimento  | cad_atendimento | Atendimentos (base global)     |

### Tabelas Segmento Salao

| MySQL            | SQLite              | Descricao                   |
|------------------|---------------------|-----------------------------|
| med_especialidade| bel_servico         | Servicos do salao           |
| med_medico       | bel_profissional    | Profissionais do salao      |
| med_agenda       | bel_atendimento     | Atendimentos do salao (herda de cad_atendimento) |
| (nova)           | bel_atendimento_servico | Tabela pivoi N:N        |
| (nova)           | bel_tipo_atendimento | Tipos de atendimento do salao |

### Adaptacoes MySQL -> SQLite

- Composite PK -> `INTEGER PRIMARY KEY AUTOINCREMENT`
- `AUTO_INCREMENT` -> `AUTOINCREMENT`
- varchar/int/datetime -> `TEXT`
- decimal -> `REAL`
- char(1) -> `TEXT` (mantido)
- Constraints FK -> `PRAGMA foreign_keys = ON`
- Indices -> `CREATE INDEX` explicito

## Fluxo de Implementacao

Ao implementar este projeto, seguir esta ordem:

1. Criar projeto MAUI + instalar NuGets
2. Criar Models (com atributos sqlite-net-pcl) - FEITO (Unidade, Servico, Profissional, Cliente, Atendimento, Parametro, RelatorioAgendamento)
3. Criar Database.cs (singleton + caminhos platform-specific) - FEITO
4. Criar DAOs (CRUD por entidade) - FEITO para as entidades principais; novas entidades seguem o padrao DAO existente
5. Configurar MauiProgram.cs (DI) - FEITO
6. Configurar validacao de banco na inicializacao - FEITO
7. Configurar publicacao standalone - FEITO
8. Criar Views/Pages (XAML + code-behind chamando os DAOs) - EM ANDAMENTO (a maioria das telas ja existe)
9. Testar compilacao Windows + Android

## Restricoes

- NAO usar Xamarin.Forms (usar apenas .NET MAUI)
- NAO criar arquivos duplicados
- NAO alterar a estrutura de pastas sem necessidade
- NAO versar chaves, senhas ou dados sensiveis
- Arquivos locais/pessoais (notas, textos de PR, rascunhos) vao em `DocumentacaoPrivada/`, que e ignorada pelo git e nao vai para o repositorio remoto
- NAO usar `Navigation.PushAsync` sem tratar erro de navegacao
- NAO adicionar dependencias extras sem necessidade
- Manter consistencia com o padrao DAO existente
- Cada DAO deve receber `SQLiteAsyncConnection` via construtor
- Manter padrao de nomenclatura `cad_*` (global) e `bel_*` (salao)

## Manutencao deste Guia

- Sempre que uma decisao nova for tomada (arquitetura, convencao, caminho, dependencia, fluxo de branch, regra de negocio, estado de implementacao), atualizar este `AGENTS.md` na mesma branch da mudanca
- Ao concluir uma etapa do "Fluxo de Implementacao" ou criar um arquivo/pasta relevante, refletir a mudanca na "Estrutura de Arquivos"
- Antes de citar um caminho ou versao neste guia, conferir no repositorio (ex.: `VersaoAtual` em `Data/Migracao.cs`, `Directory.Build.props`)
- Decisoes temporarias ou pessoais nao entram aqui; vao em `DocumentacaoPrivada/`

## Referencia de Modelos

### cad_unidade (Global)
- IdUnidade (int, PK), NomeFantasia (string), RazaoSocial (string), Cnpj (string), InscEstadual (string), InscMunicipal (string), Cep (int?), Logradouro (string), Numero (int?), Bairro (string), Complemento (string), Municipio (string), Uf (string), Pais (string), Email (string), Ddd (int?), Telefone (int?), Cliente (int?, FK)

### cad_cliente (Global)
- IdCliente (int, PK), Nome (string), Logradouro (string), Numero (int?), CpfCnpj (string), DtaNascimento (string), DtaCriacao (string), DddTelefone (int?), Telefone (int?), DddCelular (int?), Celular (int?), Email (string), Sexo (string)

### cad_usuario (Global)
- Id (int, PK), Login (string), Senha (string), Nome (string), Perfil (string), Email (string), Grupo (int?), Ativo (string), DtaCriacao (string), DtaInativacao (string)

### cad_atendimento (Global)
- Id (int, PK), Unidade (int, FK), Cliente (int?, FK), Descricao (string), Situacao (string), DtaCriacao (string), DtaEncerramento (string), UsuarioCriacao (int?, FK), UsuarioEncerramento (int?, FK)

### bel_servico (Segmento Salao)
- Id (int, PK), Unidade (int, FK), Nome (string), Preco (double), DuracaoMinutos (int), Ativo (string)

### bel_profissional (Segmento Salao)
- Id (int, PK), Unidade (int, FK), Nome (string), Especialidade (string), DddTelefone (int?), Telefone (int?), DddCelular (int?), Celular (int?), DddOutros (int?), TelefoneOutros (int?), Ativo (string)

### bel_atendimento (Segmento Salao)
- Id (int, PK), Atendimento (int, FK), Profissional (int, FK), DtaAtendimento (string), DtaEncerramento (string), Situacao (string), Valor (double), Pago (int), Observacao (string)

### bel_atendimento_servico (Pivoi N:N)
- Id (int, PK), Atendimento (int, FK), Servico (int, FK)

### bel_tipo_atendimento (Segmento Salao)
- Id (int, PK), Unidade (int, FK), DesTipoAtendimento (string), Ativo (string)

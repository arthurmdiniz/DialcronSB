using DialcronSB.Views;

namespace DialcronSB;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();

		Routing.RegisterRoute("agenda", typeof(AgendaPage));
		Routing.RegisterRoute("cadastros", typeof(CadastrosPage));
		Routing.RegisterRoute("cliente", typeof(ClientePage));
		Routing.RegisterRoute("servico", typeof(ServicoPage));
		Routing.RegisterRoute("profissional", typeof(ProfissionalPage));
		Routing.RegisterRoute("unidade", typeof(UnidadePage));
		Routing.RegisterRoute("configuracoes", typeof(ConfiguracoesPage));
		Routing.RegisterRoute("backup", typeof(BackupPage));
		Routing.RegisterRoute("sobre", typeof(SobrePage));
		Routing.RegisterRoute("parametros", typeof(ParametrosPage));
		Routing.RegisterRoute("relatorios", typeof(RelatoriosPage));
		Routing.RegisterRoute("busca-agendamentos", typeof(BuscaAgendamentosPage));
	}
}

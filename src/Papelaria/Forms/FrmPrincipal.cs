using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Tela principal: menu lateral + dashboard com indicadores, gráfico e alertas de estoque.</summary>
    [DesignerCategory("Code")]
    public class FrmPrincipal : Form
    {
        private readonly Label lblVendasHoje = new Label();
        private readonly Label lblFatHoje = new Label();
        private readonly Label lblFatMes = new Label();
        private readonly Label lblEstoqueBaixo = new Label();
        private readonly GraficoBarras grafico = new GraficoBarras { Dock = DockStyle.Fill, Titulo = "Faturamento dos últimos 7 dias" };
        private readonly DataGridView gridEstoque = UI.Grid();

        public FrmPrincipal()
        {
            UI.AplicarTema(this, "Papelaria - Sistema Gerenciador", 1280, 780);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            // ---------------- Menu lateral ----------------
            var menu = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 230,
                BackColor = UI.Primaria,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(10, 15, 10, 10)
            };
            menu.Controls.Add(new Label
            {
                Text = "Papelaria",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Margin = new Padding(3, 0, 3, 4)
            });
            menu.Controls.Add(new Label
            {
                Text = Sessao.UsuarioLogado.Nome + "\n" + Sessao.UsuarioLogado.Perfil,
                ForeColor = Color.FromArgb(190, 215, 235),
                AutoSize = true,
                Margin = new Padding(3, 0, 3, 18)
            });

            AdicionarMenu(menu, "Nova venda", Sessao.VENDAS, () => new FrmVenda());
            AdicionarMenu(menu, "Vendas / Relatório", Sessao.RELATORIOS, () => new FrmHistoricoVendas());
            AdicionarMenu(menu, "Clientes", Sessao.CLIENTES, () => new FrmClientes());
            AdicionarMenu(menu, "Produtos", Sessao.PRODUTOS, () => new FrmProdutos());
            AdicionarMenu(menu, "Categorias", Sessao.CATEGORIAS, () => new FrmCategorias());
            AdicionarMenu(menu, "Fornecedores", Sessao.FORNECEDORES, () => new FrmFornecedores());
            AdicionarMenu(menu, "Estoque", Sessao.ESTOQUE, () => new FrmEstoque());
            AdicionarMenu(menu, "Pedidos de compra", Sessao.COMPRAS, () => new FrmPedidosCompra());
            AdicionarMenu(menu, "Promoções", Sessao.PROMOCOES, () => new FrmPromocoes());
            AdicionarMenu(menu, "Usuários", Sessao.USUARIOS, () => new FrmUsuarios());
            AdicionarMenu(menu, "Auditoria", Sessao.AUDITORIA, () => new FrmAuditoria());

            var btnSair = BotaoMenu("Sair");
            btnSair.BackColor = UI.Perigo;
            btnSair.Margin = new Padding(3, 20, 3, 3);
            btnSair.Click += (s, e) => Close();
            menu.Controls.Add(btnSair);

            // ---------------- Dashboard ----------------
            var dashboard = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 4,
                RowCount = 3
            };
            for (int i = 0; i < 4; i++) dashboard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
            dashboard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var titulo = new Label { Text = "Dashboard", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true };
            var btnAtualizar = UI.Botao("Atualizar", UI.Primaria);
            btnAtualizar.Anchor = AnchorStyles.Right;
            btnAtualizar.Click += (s, e) => AtualizarDashboard();
            dashboard.Controls.Add(titulo, 0, 0);
            dashboard.SetColumnSpan(titulo, 3);
            dashboard.Controls.Add(btnAtualizar, 3, 0);

            dashboard.Controls.Add(Card("Vendas hoje", lblVendasHoje, UI.PrimariaClara), 0, 1);
            dashboard.Controls.Add(Card("Faturamento hoje", lblFatHoje, UI.Sucesso), 1, 1);
            dashboard.Controls.Add(Card("Faturamento do mês", lblFatMes, Color.FromArgb(142, 68, 173)), 2, 1);
            dashboard.Controls.Add(Card("Produtos c/ estoque baixo", lblEstoqueBaixo, UI.Perigo), 3, 1);

            var painelGrafico = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), BackColor = Color.White };
            painelGrafico.Controls.Add(grafico);
            dashboard.Controls.Add(painelGrafico, 0, 2);
            dashboard.SetColumnSpan(painelGrafico, 2);

            var painelEstoque = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6), BackColor = Color.White, Padding = new Padding(8) };
            var lblAlerta = new Label { Text = "Produtos com estoque baixo", Dock = DockStyle.Top, Height = 30, Font = UI.FonteNegrito, ForeColor = UI.Perigo };
            UI.Colunas(gridEstoque, "Codigo|Código", "Nome|Produto", "Quantidade|Estoque", "EstoqueMinimo|Mínimo");
            gridEstoque.Columns["colNome"].FillWeight = 220;
            painelEstoque.Controls.Add(gridEstoque);
            painelEstoque.Controls.Add(lblAlerta);
            gridEstoque.BringToFront();
            dashboard.Controls.Add(painelEstoque, 2, 2);
            dashboard.SetColumnSpan(painelEstoque, 2);

            Controls.Add(dashboard);
            Controls.Add(menu);
            dashboard.BringToFront();

            Load += (s, e) => AtualizarDashboard();
        }

        private void AdicionarMenu(FlowLayoutPanel menu, string texto, string modulo, Func<Form> criarTela)
        {
            var b = BotaoMenu(texto);
            if (!Sessao.Pode(modulo))
            {
                b.Enabled = false;
                b.BackColor = Color.FromArgb(40, 75, 100);
                b.ForeColor = Color.FromArgb(120, 140, 160);
            }
            b.Click += (s, e) =>
            {
                using (var frm = criarTela()) frm.ShowDialog(this);
                AtualizarDashboard();
            };
            menu.Controls.Add(b);
        }

        private static Button BotaoMenu(string texto)
        {
            var b = UI.Botao(texto, UI.PrimariaClara, 200);
            b.Height = 42;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Padding = new Padding(8, 0, 0, 0);
            b.Margin = new Padding(3, 3, 3, 5);
            return b;
        }

        private static Panel Card(string titulo, Label valor, Color cor)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = cor, Margin = new Padding(6), Padding = new Padding(14) };
            valor.Dock = DockStyle.Fill;
            valor.Font = UI.FonteGrande;
            valor.ForeColor = Color.White;
            valor.Text = "-";
            valor.TextAlign = ContentAlignment.MiddleLeft;
            var lbl = new Label { Text = titulo, Dock = DockStyle.Top, Height = 26, ForeColor = Color.White, Font = UI.FonteNegrito };
            card.Controls.Add(valor);
            card.Controls.Add(lbl);
            valor.BringToFront();
            return card;
        }

        private void AtualizarDashboard()
        {
            UI.Executar(() =>
            {
                var vendaDao = new VendaDAO();
                var ind = vendaDao.ObterIndicadores();
                lblVendasHoje.Text = ind.VendasHoje.ToString();
                lblFatHoje.Text = ind.FaturamentoHoje.ToString("C2");
                lblFatMes.Text = ind.FaturamentoMes.ToString("C2");
                lblEstoqueBaixo.Text = ind.ProdutosEstoqueBaixo.ToString();
                grafico.DefinirDados(vendaDao.FaturamentoUltimos7Dias());
                gridEstoque.DataSource = new ProdutoDAO().Listar(somenteEstoqueBaixo: true, somenteAtivos: true);
            });
        }
    }
}

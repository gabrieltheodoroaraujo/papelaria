using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Controle de estoque: consulta de saldos, estoque baixo, entradas/saídas manuais e histórico.</summary>
    [DesignerCategory("Code")]
    public class FrmEstoque : Form
    {
        private readonly EstoqueDAO dao = new EstoqueDAO();
        private readonly TextBox txtPesquisa = new TextBox { Width = 240, PlaceholderText = "Nome ou código..." };
        private readonly ComboBox cboCategoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        private readonly CheckBox chkBaixo = new CheckBox { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(10, 10, 3, 3) };
        private readonly DataGridView gridProdutos = UI.Grid();
        private readonly DataGridView gridMov = UI.Grid();

        private readonly Label lblProduto = new Label { AutoSize = false, Width = 320, Height = 50, Font = UI.FonteNegrito, ForeColor = UI.Primaria, Text = "Selecione um produto" };
        private readonly RadioButton rbEntrada = new RadioButton { Text = "Entrada", Checked = true, AutoSize = true };
        private readonly RadioButton rbSaida = new RadioButton { Text = "Saída", AutoSize = true };
        private readonly NumericUpDown numQtd = UI.Numero(100000, 0, 140);
        private readonly ComboBox cboMotivo = new ComboBox { Width = 320 };

        public FrmEstoque()
        {
            UI.AplicarTema(this, "Controle de estoque", 1250, 760);

            // ---------- Topo ----------
            var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(12, 8, 12, 0) };
            var titulo = new Label { Text = "Controle de estoque", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true };
            topo.Controls.Add(titulo);
            topo.SetFlowBreak(titulo, true);
            var btnPesquisar = UI.Botao("Pesquisar", UI.Primaria);
            var btnExcel = UI.Botao("Exportar Excel", UI.Sucesso, 140);
            btnPesquisar.Click += (s, e) => Pesquisar();
            btnExcel.Click += (s, e) => Exportador.ParaExcel(gridProdutos, "estoque");
            txtPesquisa.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Pesquisar(); } };
            chkBaixo.CheckedChanged += (s, e) => Pesquisar();
            cboCategoria.SelectionChangeCommitted += (s, e) => Pesquisar();
            topo.Controls.AddRange(new Control[] { txtPesquisa, UI.Rotulo("Categoria:"), cboCategoria, chkBaixo, btnPesquisar, btnExcel });

            // ---------- Painel de movimentação (direita) ----------
            var direita = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, Width = 360, BackColor = Color.White,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14)
            };
            cboMotivo.Items.AddRange(new object[] { "Compra avulsa", "Ajuste de inventário", "Devolução de cliente", "Avaria / perda", "Uso interno", "Devolução ao fornecedor" });
            numQtd.Minimum = 1;
            var tipo = new FlowLayoutPanel { AutoSize = true };
            tipo.Controls.Add(rbEntrada);
            tipo.Controls.Add(rbSaida);
            var btnRegistrar = UI.Botao("Registrar movimentação", UI.Sucesso, 320);
            btnRegistrar.Click += (s, e) => Registrar();

            direita.Controls.Add(new Label { Text = "Movimentação de estoque", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true });
            direita.Controls.Add(lblProduto);
            direita.Controls.Add(UI.Rotulo("Tipo"));
            direita.Controls.Add(tipo);
            direita.Controls.Add(UI.Rotulo("Quantidade *"));
            direita.Controls.Add(numQtd);
            direita.Controls.Add(UI.Rotulo("Motivo * (selecione ou digite)"));
            direita.Controls.Add(cboMotivo);
            direita.Controls.Add(new Label { Height = 10 });
            direita.Controls.Add(btnRegistrar);
            direita.Controls.Add(new Label
            {
                AutoSize = false, Width = 320, Height = 90, ForeColor = Color.DimGray,
                Text = "Vendas dão baixa automática e o recebimento de pedidos de compra dá entrada automática. Use esta tela para ajustes manuais."
            });

            // ---------- Grids ----------
            UI.Colunas(gridProdutos, "Codigo|Código", "Nome|Produto", "CategoriaNome|Categoria",
                "Quantidade|Estoque", "EstoqueMinimo|Mínimo", "SituacaoEstoque|Situação", "PrecoCusto|Custo|C2", "PrecoVenda|Venda|C2");
            gridProdutos.Columns["colNome"].FillWeight = 220;
            gridProdutos.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && gridProdutos.Rows[e.RowIndex].DataBoundItem is Produto p && p.EstoqueBaixo)
                {
                    e.CellStyle.ForeColor = UI.Perigo;
                    e.CellStyle.Font = UI.FonteNegrito;
                }
            };
            gridProdutos.SelectionChanged += (s, e) => ProdutoSelecionadoMudou();

            UI.Colunas(gridMov, "DataMov|Data|dd/MM/yyyy HH:mm", "ProdutoNome|Produto", "Tipo|Tipo", "Quantidade|Qtd", "Motivo|Motivo", "UsuarioNome|Usuário");
            gridMov.CellFormatting += (s, e) =>
            {
                if (e.RowIndex >= 0 && gridMov.Rows[e.RowIndex].DataBoundItem is MovimentacaoEstoque m)
                    e.CellStyle.ForeColor = m.Tipo == "ENTRADA" ? UI.Sucesso : UI.Perigo;
            };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Padding = new Padding(12, 0, 12, 12) };
            split.Panel1.Controls.Add(gridProdutos);
            split.Panel2.Controls.Add(gridMov);
            split.Panel2.Controls.Add(new Label { Text = "Histórico de movimentações do produto selecionado", Dock = DockStyle.Top, Height = 26, Font = UI.FonteNegrito });
            gridMov.BringToFront();

            Controls.Add(split);
            Controls.Add(direita);
            Controls.Add(topo);
            split.BringToFront();

            Load += (s, e) =>
            {
                try { split.SplitterDistance = (int)(split.Height * 0.58); } catch (InvalidOperationException) { } catch (ArgumentException) { }
                UI.Executar(() =>
                {
                    var cats = new List<Categoria> { new Categoria { Id = 0, Nome = "(Todas)" } };
                    cats.AddRange(new CategoriaDAO().Listar());
                    cboCategoria.DisplayMember = "Nome";
                    cboCategoria.ValueMember = "Id";
                    cboCategoria.DataSource = cats;
                });
                Pesquisar();
            };
        }

        private void Pesquisar()
        {
            UI.Executar(() =>
            {
                int categoriaId = cboCategoria.SelectedValue is int id ? id : 0;
                gridProdutos.DataSource = new ProdutoDAO().Listar(txtPesquisa.Text.Trim(), categoriaId, chkBaixo.Checked);
            });
            ProdutoSelecionadoMudou();
        }

        private Produto ProdutoAtual => gridProdutos.CurrentRow?.DataBoundItem as Produto;

        private void ProdutoSelecionadoMudou()
        {
            var p = ProdutoAtual;
            lblProduto.Text = p == null ? "Selecione um produto" : $"{p.Nome}\nSaldo atual: {p.Quantidade} (mín. {p.EstoqueMinimo})";
            UI.Executar(() => gridMov.DataSource = dao.ListarMovimentacoes(p?.Id ?? 0));
        }

        private void Registrar()
        {
            var p = ProdutoAtual;
            if (p == null) { UI.Aviso("Selecione um produto na lista."); return; }
            if (string.IsNullOrWhiteSpace(cboMotivo.Text)) { UI.Aviso("Informe o motivo da movimentação."); cboMotivo.Focus(); return; }

            string tipo = rbEntrada.Checked ? "ENTRADA" : "SAIDA";
            int qtd = (int)numQtd.Value;
            if (!UI.Confirmar($"Confirmar {tipo} de {qtd} unidade(s) de \"{p.Nome}\"?")) return;

            int produtoId = p.Id;
            if (!UI.Executar(() => dao.Movimentar(produtoId, tipo, qtd, cboMotivo.Text))) return;

            UI.Info("Movimentação registrada!");
            numQtd.Value = 1;
            cboMotivo.Text = "";
            Pesquisar();

            // reposiciona no produto movimentado
            foreach (DataGridViewRow row in gridProdutos.Rows)
                if (row.DataBoundItem is Produto x && x.Id == produtoId)
                {
                    gridProdutos.CurrentCell = row.Cells[0];
                    break;
                }
        }
    }
}

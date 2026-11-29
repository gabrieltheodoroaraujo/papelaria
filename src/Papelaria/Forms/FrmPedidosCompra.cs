using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Pedidos de compra: montagem do pedido por fornecedor, recebimento (entrada no estoque) e cancelamento.</summary>
    [DesignerCategory("Code")]
    public class FrmPedidosCompra : Form
    {
        private readonly PedidoCompraDAO dao = new PedidoCompraDAO();

        // novo pedido
        private readonly ComboBox cboFornecedor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
        private readonly ComboBox cboProduto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
        private readonly NumericUpDown numQtd = UI.Numero(100000, 0, 80);
        private readonly NumericUpDown numCusto = UI.Numero(999999, 2, 110);
        private readonly DataGridView gridNovo = UI.Grid();
        private readonly Label lblTotalNovo = new Label { AutoSize = true, Font = UI.FonteNegrito, Margin = new Padding(10, 12, 3, 3) };
        private readonly BindingList<ItemPedidoCompra> itensNovo = new BindingList<ItemPedidoCompra>();

        // pedidos existentes
        private readonly ComboBox cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
        private readonly DataGridView gridPedidos = UI.Grid();
        private readonly DataGridView gridItens = UI.Grid();

        public FrmPedidosCompra()
        {
            UI.AplicarTema(this, "Pedidos de compra", 1250, 780);

            // ================== NOVO PEDIDO (topo) ==================
            var grpNovo = new GroupBox { Text = "Novo pedido de compra", Dock = DockStyle.Top, Height = 300, Padding = new Padding(10), Font = UI.FonteNegrito };
            var linha = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 92, Font = UI.Fonte };
            var btnAdd = UI.Botao("Adicionar item", UI.Primaria, 130);
            var btnRem = UI.Botao("Remover item", UI.Alerta, 120);
            var btnGerar = UI.Botao("Gerar pedido", UI.Sucesso, 140);
            numQtd.Minimum = 1;
            linha.Controls.AddRange(new Control[] { UI.Rotulo("Fornecedor:"), cboFornecedor, UI.Rotulo("Produto:"), cboProduto });
            linha.SetFlowBreak(cboProduto, true);
            linha.Controls.AddRange(new Control[] { UI.Rotulo("Qtd:"), numQtd, UI.Rotulo("Custo unit. R$:"), numCusto, btnAdd, btnRem, btnGerar, lblTotalNovo });

            UI.Colunas(gridNovo, "ProdutoNome|Produto", "Quantidade|Qtd", "CustoUnitario|Custo unit.|C2", "Subtotal|Subtotal|C2");
            gridNovo.Font = UI.Fonte;
            gridNovo.DataSource = itensNovo;
            grpNovo.Controls.Add(gridNovo);
            grpNovo.Controls.Add(linha);
            gridNovo.BringToFront();

            cboFornecedor.SelectedIndexChanged += (s, e) => CarregarProdutosDoFornecedor();
            cboProduto.SelectedIndexChanged += (s, e) =>
            {
                if (cboProduto.SelectedItem is Produto p) numCusto.Value = Math.Min(numCusto.Maximum, p.PrecoCusto);
            };
            btnAdd.Click += (s, e) => AdicionarItem();
            btnRem.Click += (s, e) =>
            {
                if (gridNovo.CurrentRow?.DataBoundItem is ItemPedidoCompra i) { itensNovo.Remove(i); AtualizarTotal(); }
            };
            btnGerar.Click += (s, e) => GerarPedido();

            // ================== PEDIDOS EXISTENTES ==================
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 6, 0, 0) };
            cboStatus.Items.AddRange(new object[] { "(Todos)", "ABERTO", "RECEBIDO", "CANCELADO" });
            cboStatus.SelectedIndex = 0;
            cboStatus.SelectedIndexChanged += (s, e) => CarregarPedidos();
            var btnReceber = UI.Botao("Receber pedido (entrada no estoque)", UI.Sucesso, 300);
            var btnCancelar = UI.Botao("Cancelar pedido", UI.Perigo, 150);
            btnReceber.Click += (s, e) => Receber();
            btnCancelar.Click += (s, e) => Cancelar();
            barra.Controls.AddRange(new Control[]
            {
                new Label { Text = "Pedidos", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true },
                UI.Rotulo("   Status:"), cboStatus, btnReceber, btnCancelar
            });

            UI.Colunas(gridPedidos, "Id|Pedido nº", "DataPedido|Data|dd/MM/yyyy HH:mm", "FornecedorNome|Fornecedor",
                "UsuarioNome|Usuário", "Status|Status", "Total|Total|C2", "DataRecebimento|Recebido em|dd/MM/yyyy HH:mm");
            gridPedidos.Columns["colFornecedorNome"].FillWeight = 200;
            gridPedidos.SelectionChanged += (s, e) => CarregarItensPedido();
            gridPedidos.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || !(gridPedidos.Rows[e.RowIndex].DataBoundItem is PedidoCompra p)) return;
                if (p.Status == "ABERTO") e.CellStyle.ForeColor = UI.Alerta;
                else if (p.Status == "CANCELADO") e.CellStyle.ForeColor = Color.Gray;
            };

            UI.Colunas(gridItens, "ProdutoNome|Produto", "Quantidade|Qtd", "CustoUnitario|Custo unit.|C2", "Subtotal|Subtotal|C2");

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
            split.Panel1.Controls.Add(gridPedidos);
            split.Panel2.Controls.Add(gridItens);
            split.Panel2.Controls.Add(new Label { Text = " Itens do pedido", Dock = DockStyle.Top, Height = 26, Font = UI.FonteNegrito });
            gridItens.BringToFront();

            var inferior = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12) };
            inferior.Controls.Add(split);
            inferior.Controls.Add(barra);
            split.BringToFront();

            var superior = new Panel { Dock = DockStyle.Top, Height = 310, Padding = new Padding(12, 8, 12, 0) };
            superior.Controls.Add(grpNovo);

            Controls.Add(inferior);
            Controls.Add(superior);
            inferior.BringToFront();

            Load += (s, e) =>
            {
                try { split.SplitterDistance = (int)(split.Width * 0.62); } catch (InvalidOperationException) { } catch (ArgumentException) { }
                UI.Executar(() =>
                {
                    cboFornecedor.DisplayMember = "RazaoSocial";
                    cboFornecedor.ValueMember = "Id";
                    cboFornecedor.DataSource = new FornecedorDAO().Listar();
                });
                AtualizarTotal();
                CarregarPedidos();
            };
        }

        /// <summary>Lista os produtos vinculados ao fornecedor (N:N). Se não houver vínculo, lista todos.</summary>
        private void CarregarProdutosDoFornecedor()
        {
            if (!(cboFornecedor.SelectedValue is int fornecedorId)) return;
            UI.Executar(() =>
            {
                var dao = new ProdutoDAO();
                var lista = dao.ListarPorFornecedor(fornecedorId);
                if (lista.Count == 0) lista = dao.Listar(somenteAtivos: true);
                cboProduto.DataSource = lista;
            });
            if (itensNovo.Count > 0)
            {
                itensNovo.Clear();
                AtualizarTotal();
            }
        }

        private void AdicionarItem()
        {
            if (!(cboProduto.SelectedItem is Produto p)) { UI.Aviso("Selecione um produto."); return; }
            if (numCusto.Value <= 0) { UI.Aviso("Informe o custo unitário."); numCusto.Focus(); return; }

            var existente = itensNovo.FirstOrDefault(i => i.ProdutoId == p.Id);
            if (existente != null)
            {
                existente.Quantidade += (int)numQtd.Value;
                existente.CustoUnitario = numCusto.Value;
            }
            else
            {
                itensNovo.Add(new ItemPedidoCompra
                {
                    ProdutoId = p.Id,
                    ProdutoNome = p.Nome,
                    Quantidade = (int)numQtd.Value,
                    CustoUnitario = numCusto.Value
                });
            }
            itensNovo.ResetBindings();
            numQtd.Value = 1;
            AtualizarTotal();
        }

        private void AtualizarTotal() =>
            lblTotalNovo.Text = "Total do pedido: " + itensNovo.Sum(i => i.Subtotal).ToString("C2");

        private void GerarPedido()
        {
            if (!(cboFornecedor.SelectedValue is int fornecedorId)) { UI.Aviso("Selecione o fornecedor."); return; }
            if (itensNovo.Count == 0) { UI.Aviso("Adicione itens ao pedido."); return; }

            var pedido = new PedidoCompra
            {
                FornecedorId = fornecedorId,
                UsuarioId = Sessao.UsuarioLogado.Id,
                Itens = itensNovo.ToList()
            };
            int numero = 0;
            if (!UI.Executar(() => numero = dao.Inserir(pedido))) return;

            UI.Info($"Pedido de compra #{numero} gerado com status ABERTO.\nAo receber a mercadoria, use \"Receber pedido\".");
            itensNovo.Clear();
            AtualizarTotal();
            CarregarPedidos();
        }

        private void CarregarPedidos()
        {
            string status = cboStatus.SelectedIndex <= 0 ? "" : cboStatus.SelectedItem.ToString();
            UI.Executar(() => gridPedidos.DataSource = dao.Listar(status));
            CarregarItensPedido();
        }

        private void CarregarItensPedido()
        {
            if (gridPedidos.CurrentRow?.DataBoundItem is PedidoCompra p)
                UI.Executar(() => gridItens.DataSource = dao.ListarItens(p.Id));
            else
                gridItens.DataSource = null;
        }

        private PedidoCompra PedidoSelecionado()
        {
            var p = gridPedidos.CurrentRow?.DataBoundItem as PedidoCompra;
            if (p == null) UI.Aviso("Selecione um pedido na lista.");
            return p;
        }

        private void Receber()
        {
            var p = PedidoSelecionado();
            if (p == null) return;
            if (p.Status != "ABERTO") { UI.Aviso("Somente pedidos ABERTOS podem ser recebidos."); return; }
            if (!UI.Confirmar($"Confirmar o recebimento do pedido #{p.Id}?\nTodos os itens entrarão no estoque.")) return;
            if (UI.Executar(() => dao.Receber(p.Id)))
            {
                UI.Info("Pedido recebido! O estoque foi atualizado.");
                CarregarPedidos();
            }
        }

        private void Cancelar()
        {
            var p = PedidoSelecionado();
            if (p == null) return;
            if (!UI.Confirmar($"Cancelar o pedido #{p.Id}?")) return;
            if (UI.Executar(() => dao.Cancelar(p.Id))) CarregarPedidos();
        }
    }
}

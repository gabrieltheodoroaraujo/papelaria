using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Registro de venda (PDV): carrinho, cálculo automático do total, promoções e baixa no estoque.</summary>
    [DesignerCategory("Code")]
    public class FrmVenda : Form
    {
        private readonly ComboBox cboCliente = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
        private readonly ComboBox cboPagamento = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
        private readonly ComboBox cboProduto = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
            Width = 460
        };
        private readonly NumericUpDown numQtd = UI.Numero(100000, 0, 90);
        private readonly Label lblInfoProduto = new Label { AutoSize = true, ForeColor = UI.Neutro, Margin = new Padding(3, 10, 3, 3) };
        private readonly DataGridView grid = UI.Grid();
        private readonly Label lblSubtotal = new Label { AutoSize = true, Font = UI.FonteNegrito };
        private readonly Label lblDesconto = new Label { AutoSize = true, Font = UI.FonteNegrito, ForeColor = UI.Sucesso };
        private readonly Label lblTotal = new Label { AutoSize = true, Font = new Font("Segoe UI", 24F, FontStyle.Bold), ForeColor = UI.Primaria };

        private readonly BindingList<ItemVenda> carrinho = new BindingList<ItemVenda>();
        private readonly Dictionary<int, decimal> cachePromocao = new Dictionary<int, decimal>();
        private readonly PromocaoDAO promocaoDao = new PromocaoDAO();
        private List<Produto> produtos = new List<Produto>();

        public FrmVenda()
        {
            UI.AplicarTema(this, "Nova venda", 1150, 720);

            // ---------- Topo ----------
            var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(12, 8, 12, 0) };
            topo.Controls.Add(new Label { Text = "Nova venda", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true });
            topo.SetFlowBreak(topo.Controls[0], true);

            cboPagamento.Items.AddRange(new object[] { "PIX", "DINHEIRO", "DEBITO", "CREDITO" });
            cboPagamento.SelectedIndex = 0;
            topo.Controls.Add(UI.Rotulo("Cliente:"));
            topo.Controls.Add(cboCliente);
            topo.Controls.Add(UI.Rotulo("   Pagamento:"));
            topo.Controls.Add(cboPagamento);
            topo.SetFlowBreak(cboPagamento, true);

            var btnAdicionar = UI.Botao("Adicionar", UI.Sucesso, 110);
            btnAdicionar.Click += (s, e) => AdicionarItem();
            numQtd.Minimum = 1;
            numQtd.Value = 1;
            topo.Controls.Add(UI.Rotulo("Produto:"));
            topo.Controls.Add(cboProduto);
            topo.Controls.Add(UI.Rotulo("Qtd:"));
            topo.Controls.Add(numQtd);
            topo.Controls.Add(btnAdicionar);
            topo.SetFlowBreak(btnAdicionar, true);
            topo.Controls.Add(lblInfoProduto);

            cboProduto.SelectedIndexChanged += (s, e) => MostrarInfoProduto();
            cboProduto.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AdicionarItem(); } };

            // ---------- Grid do carrinho ----------
            UI.Colunas(grid, "ProdutoCodigo|Código", "ProdutoNome|Produto", "Quantidade|Qtd",
                "PrecoUnitario|Preço unit.|C2", "Desconto|Desconto|C2", "Subtotal|Subtotal|C2");
            grid.Columns["colProdutoNome"].FillWeight = 250;
            grid.DataSource = carrinho;
            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 4) };
            painelGrid.Controls.Add(grid);

            // ---------- Rodapé ----------
            var rodape = new Panel { Dock = DockStyle.Bottom, Height = 110, BackColor = Color.White, Padding = new Padding(12) };
            var totais = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 520, FlowDirection = FlowDirection.TopDown };
            totais.Controls.Add(lblSubtotal);
            totais.Controls.Add(lblDesconto);
            totais.Controls.Add(lblTotal);

            var botoes = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 520, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 20, 0, 0) };
            var btnFinalizar = UI.Botao("Finalizar venda", UI.Sucesso, 170);
            var btnRemover = UI.Botao("Remover item", UI.Alerta, 140);
            var btnCancelar = UI.Botao("Limpar", UI.Perigo, 110);
            btnFinalizar.Height = btnRemover.Height = btnCancelar.Height = 46;
            btnFinalizar.Click += (s, e) => Finalizar();
            btnRemover.Click += (s, e) => RemoverItem();
            btnCancelar.Click += (s, e) => { if (carrinho.Count == 0 || UI.Confirmar("Limpar todos os itens da venda?")) LimparVenda(); };
            botoes.Controls.AddRange(new Control[] { btnFinalizar, btnRemover, btnCancelar });

            rodape.Controls.Add(totais);
            rodape.Controls.Add(botoes);

            Controls.Add(painelGrid);
            Controls.Add(rodape);
            Controls.Add(topo);
            painelGrid.BringToFront();

            Load += (s, e) => { CarregarListas(); AtualizarTotais(); };
        }

        private void CarregarListas()
        {
            UI.Executar(() =>
            {
                var clientes = new List<Cliente> { new Cliente { Id = 0, Nome = "(Consumidor não identificado)" } };
                clientes.AddRange(new ClienteDAO().Listar());
                cboCliente.DisplayMember = "Nome";
                cboCliente.ValueMember = "Id";
                cboCliente.DataSource = clientes;

                produtos = new ProdutoDAO().Listar(somenteAtivos: true);
                cboProduto.DataSource = produtos;
                cboProduto.SelectedIndex = -1;
                cboProduto.Text = "";
                cachePromocao.Clear();
            });
        }

        private Produto ProdutoSelecionado()
        {
            if (cboProduto.SelectedItem is Produto p) return p;
            string texto = cboProduto.Text.Trim();
            // permite digitar/bipar o código de barras
            return produtos.FirstOrDefault(x => x.Codigo == texto || x.ToString() == texto);
        }

        private decimal PercentualPromocao(int produtoId)
        {
            if (!cachePromocao.TryGetValue(produtoId, out decimal pct))
            {
                pct = promocaoDao.PercentualVigente(produtoId);
                cachePromocao[produtoId] = pct;
            }
            return pct;
        }

        private void MostrarInfoProduto()
        {
            var p = cboProduto.SelectedItem as Produto;
            if (p == null) { lblInfoProduto.Text = ""; return; }
            UI.Executar(() =>
            {
                decimal pct = PercentualPromocao(p.Id);
                lblInfoProduto.Text = $"Preço: {p.PrecoVenda:C2}   |   Estoque disponível: {p.Quantidade}" +
                                      (pct > 0 ? $"   |   PROMOÇÃO: {pct:N0}% de desconto" : "");
                lblInfoProduto.ForeColor = p.Quantidade == 0 ? UI.Perigo : (pct > 0 ? UI.Sucesso : UI.Neutro);
            });
        }

        private void AdicionarItem()
        {
            var p = ProdutoSelecionado();
            if (p == null) { UI.Aviso("Selecione um produto da lista (ou digite o código)."); cboProduto.Focus(); return; }

            int qtd = (int)numQtd.Value;
            var existente = carrinho.FirstOrDefault(i => i.ProdutoId == p.Id);
            int jaNoCarrinho = existente?.Quantidade ?? 0;

            if (qtd + jaNoCarrinho > p.Quantidade)
            {
                UI.Aviso($"Estoque insuficiente para \"{p.Nome}\".\nDisponível: {p.Quantidade}   |   No carrinho: {jaNoCarrinho}");
                return;
            }

            UI.Executar(() =>
            {
                if (existente != null)
                {
                    existente.Quantidade += qtd;
                    existente.Recalcular();
                }
                else
                {
                    var item = new ItemVenda
                    {
                        ProdutoId = p.Id,
                        ProdutoCodigo = p.Codigo,
                        ProdutoNome = p.Nome,
                        Quantidade = qtd,
                        PrecoUnitario = p.PrecoVenda,
                        PercentualPromocao = PercentualPromocao(p.Id)
                    };
                    item.Recalcular();
                    carrinho.Add(item);
                }
                carrinho.ResetBindings();
                AtualizarTotais();
            });

            numQtd.Value = 1;
            cboProduto.SelectedIndex = -1;
            cboProduto.Text = "";
            cboProduto.Focus();
        }

        private void RemoverItem()
        {
            if (!(grid.CurrentRow?.DataBoundItem is ItemVenda item)) { UI.Aviso("Selecione o item a remover."); return; }
            carrinho.Remove(item);
            AtualizarTotais();
        }

        /// <summary>Cálculo automático do valor total da venda.</summary>
        private void AtualizarTotais()
        {
            decimal subtotal = carrinho.Sum(i => i.Quantidade * i.PrecoUnitario);
            decimal desconto = carrinho.Sum(i => i.Desconto);
            lblSubtotal.Text = "Subtotal: " + subtotal.ToString("C2") + "   (" + carrinho.Sum(i => i.Quantidade) + " itens)";
            lblDesconto.Text = "Descontos (promoções): -" + desconto.ToString("C2");
            lblTotal.Text = "TOTAL: " + (subtotal - desconto).ToString("C2");
        }

        private void Finalizar()
        {
            if (carrinho.Count == 0) { UI.Aviso("Adicione pelo menos um produto."); return; }

            var venda = new Venda
            {
                ClienteId = cboCliente.SelectedValue is int id && id > 0 ? id : (int?)null,
                UsuarioId = Sessao.UsuarioLogado.Id,
                FormaPagamento = cboPagamento.SelectedItem.ToString(),
                Itens = carrinho.ToList()
            };
            venda.CalcularTotais();

            if (!UI.Confirmar($"Confirmar a venda no valor de {venda.Total:C2} ({venda.FormaPagamento})?")) return;

            int numero = 0;
            if (!UI.Executar(() => numero = new VendaDAO().Registrar(venda))) return;

            UI.Info($"Venda #{numero} registrada com sucesso!\nTotal: {venda.Total:C2}\nO estoque foi atualizado automaticamente.");
            LimparVenda();
            CarregarListas(); // recarrega o estoque atualizado
        }

        private void LimparVenda()
        {
            carrinho.Clear();
            cboCliente.SelectedIndex = cboCliente.Items.Count > 0 ? 0 : -1;
            cboPagamento.SelectedIndex = 0;
            lblInfoProduto.Text = "";
            AtualizarTotais();
        }
    }
}

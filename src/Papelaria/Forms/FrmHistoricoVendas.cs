using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Histórico e relatório de vendas por período, com exportação para Excel e PDF.</summary>
    [DesignerCategory("Code")]
    public class FrmHistoricoVendas : Form
    {
        private readonly VendaDAO dao = new VendaDAO();
        private readonly DateTimePicker dtDe = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DateTimePicker dtAte = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly TextBox txtCliente = new TextBox { Width = 200, PlaceholderText = "Cliente..." };
        private readonly DataGridView gridVendas = UI.Grid();
        private readonly DataGridView gridItens = UI.Grid();
        private readonly Label lblResumo = new Label { Dock = DockStyle.Bottom, Height = 54, Font = UI.FonteNegrito, ForeColor = UI.Primaria, Padding = new Padding(12, 6, 0, 0) };

        public FrmHistoricoVendas()
        {
            UI.AplicarTema(this, "Histórico e relatório de vendas", 1200, 740);

            var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(12, 8, 12, 0) };
            var titulo = new Label { Text = "Histórico e relatório de vendas", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true };
            topo.Controls.Add(titulo);
            topo.SetFlowBreak(titulo, true);

            dtDe.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtAte.Value = DateTime.Today;
            var btnPesquisar = UI.Botao("Pesquisar", UI.Primaria);
            var btnExcel = UI.Botao("Exportar Excel", UI.Sucesso, 140);
            var btnPdf = UI.Botao("Imprimir / PDF", UI.Perigo, 140);
            btnPesquisar.Click += (s, e) => Pesquisar();
            btnExcel.Click += (s, e) => Exportador.ParaExcel(gridVendas, $"vendas_{dtDe.Value:yyyyMMdd}_{dtAte.Value:yyyyMMdd}");
            btnPdf.Click += (s, e) => Exportador.Imprimir(gridVendas,
                $"Relatório de vendas - {dtDe.Value:dd/MM/yyyy} a {dtAte.Value:dd/MM/yyyy}", lblResumo.Text.Replace("\n", "   "));
            topo.Controls.AddRange(new Control[]
            {
                UI.Rotulo("De:"), dtDe, UI.Rotulo("Até:"), dtAte, txtCliente, btnPesquisar, btnExcel, btnPdf
            });

            UI.Colunas(gridVendas, "Id|Venda nº", "DataVenda|Data|dd/MM/yyyy HH:mm", "ClienteNome|Cliente", "UsuarioNome|Vendedor",
                "FormaPagamento|Pagamento", "Subtotal|Subtotal|C2", "Desconto|Desconto|C2", "Total|Total|C2");
            gridVendas.Columns["colClienteNome"].FillWeight = 200;
            gridVendas.SelectionChanged += (s, e) => CarregarItens();

            UI.Colunas(gridItens, "ProdutoCodigo|Código", "ProdutoNome|Produto", "Quantidade|Qtd",
                "PrecoUnitario|Preço unit.|C2", "Desconto|Desconto|C2", "Subtotal|Subtotal|C2");
            gridItens.Columns["colProdutoNome"].FillWeight = 250;

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Padding = new Padding(12, 0, 12, 0) };
            split.Panel1.Controls.Add(gridVendas);
            var lblItens = new Label { Text = "Itens da venda selecionada", Dock = DockStyle.Top, Height = 26, Font = UI.FonteNegrito };
            split.Panel2.Controls.Add(gridItens);
            split.Panel2.Controls.Add(lblItens);
            gridItens.BringToFront();

            Controls.Add(split);
            Controls.Add(lblResumo);
            Controls.Add(topo);
            split.BringToFront();

            Load += (s, e) => { try { split.SplitterDistance = (int)(split.Height * 0.6); } catch (InvalidOperationException) { } catch (ArgumentException) { } Pesquisar(); };
        }

        private void Pesquisar()
        {
            if (dtAte.Value.Date < dtDe.Value.Date) { UI.Aviso("A data final deve ser maior ou igual à inicial."); return; }
            UI.Executar(() =>
            {
                var vendas = dao.Listar(dtDe.Value, dtAte.Value, txtCliente.Text.Trim());
                gridVendas.DataSource = vendas;

                decimal total = vendas.Sum(v => v.Total);
                decimal ticket = vendas.Count > 0 ? total / vendas.Count : 0;
                string porForma = string.Join("   ", vendas.GroupBy(v => v.FormaPagamento)
                    .Select(g => $"{g.Key}: {g.Sum(v => v.Total):C2}"));
                lblResumo.Text = $"Vendas: {vendas.Count}     Faturamento: {total:C2}     Descontos: {vendas.Sum(v => v.Desconto):C2}     Ticket médio: {ticket:C2}\n{porForma}";
                CarregarItens();
            });
        }

        private void CarregarItens()
        {
            if (gridVendas.CurrentRow?.DataBoundItem is Venda v)
                UI.Executar(() => gridItens.DataSource = dao.ListarItens(v.Id));
            else
                gridItens.DataSource = null;
        }
    }
}

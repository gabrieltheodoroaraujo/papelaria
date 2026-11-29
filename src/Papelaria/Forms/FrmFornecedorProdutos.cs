using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Gerencia o relacionamento N:N Fornecedor x Produto (com custo e prazo).</summary>
    [DesignerCategory("Code")]
    public class FrmFornecedorProdutos : Form
    {
        private readonly int fornecedorId;
        private readonly FornecedorDAO dao = new FornecedorDAO();
        private readonly DataGridView grid = UI.Grid();
        private readonly ComboBox cboProduto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
        private readonly NumericUpDown numCusto = UI.Numero(999999, 2, 110);
        private readonly NumericUpDown numPrazo = UI.Numero(365, 0, 80);

        public FrmFornecedorProdutos(int fornecedorId, string nomeFornecedor)
        {
            this.fornecedorId = fornecedorId;
            UI.AplicarTema(this, "Produtos fornecidos - " + nomeFornecedor, 950, 560);

            var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
            var btnAdd = UI.Botao("Vincular", UI.Sucesso, 100);
            var btnRem = UI.Botao("Remover", UI.Perigo, 100);
            numPrazo.Value = 7;
            topo.Controls.AddRange(new Control[]
            {
                UI.Rotulo("Produto:"), cboProduto, UI.Rotulo("Custo R$:"), numCusto, UI.Rotulo("Prazo (dias):"), numPrazo, btnAdd, btnRem
            });

            UI.Colunas(grid, "ProdutoCodigo|Código", "ProdutoNome|Produto", "PrecoCusto|Custo|C2", "PrazoEntregaDias|Prazo (dias)");
            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            painelGrid.Controls.Add(grid);
            Controls.Add(painelGrid);
            Controls.Add(topo);
            painelGrid.BringToFront();

            cboProduto.SelectedIndexChanged += (s, e) =>
            {
                if (cboProduto.SelectedItem is Produto p) numCusto.Value = Math.Min(numCusto.Maximum, p.PrecoCusto);
            };

            btnAdd.Click += (s, e) =>
            {
                if (!(cboProduto.SelectedItem is Produto p)) { UI.Aviso("Selecione um produto."); return; }
                if (UI.Executar(() => dao.SalvarProduto(new FornecedorProduto
                {
                    FornecedorId = fornecedorId,
                    ProdutoId = p.Id,
                    PrecoCusto = numCusto.Value,
                    PrazoEntregaDias = (int)numPrazo.Value
                }))) Carregar();
            };

            btnRem.Click += (s, e) =>
            {
                if (!(grid.CurrentRow?.DataBoundItem is FornecedorProduto fp)) { UI.Aviso("Selecione um vínculo na lista."); return; }
                if (UI.Confirmar("Remover o produto \"" + fp.ProdutoNome + "\" deste fornecedor?") &&
                    UI.Executar(() => dao.RemoverProduto(fornecedorId, fp.ProdutoId))) Carregar();
            };

            Load += (s, e) => UI.Executar(() =>
            {
                cboProduto.DataSource = new ProdutoDAO().Listar(somenteAtivos: true);
                Carregar();
            });
        }

        private void Carregar() => UI.Executar(() => grid.DataSource = dao.ListarProdutos(fornecedorId));
    }
}

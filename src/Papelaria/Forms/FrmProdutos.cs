using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmProdutos : FrmCadastroBase
    {
        private readonly ProdutoDAO dao = new ProdutoDAO();

        // filtros
        private readonly ComboBox cboFiltroCategoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Margin = new Padding(12, 8, 3, 3) };
        private readonly CheckBox chkEstoqueBaixo = new CheckBox { Text = "Somente estoque baixo", AutoSize = true, Margin = new Padding(12, 10, 3, 3) };

        // campos
        private readonly TextBox txtCodigo = new TextBox { MaxLength = 30 };
        private readonly TextBox txtNome = new TextBox { MaxLength = 120 };
        private readonly TextBox txtDescricao = new TextBox { MaxLength = 255 };
        private readonly ComboBox cboCategoria = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown numCusto = UI.Numero(999999, 2);
        private readonly NumericUpDown numVenda = UI.Numero(999999, 2);
        private readonly NumericUpDown numMinimo = UI.Numero(100000);
        private readonly NumericUpDown numEstoqueInicial = UI.Numero(100000);
        private readonly CheckBox chkAtivo = new CheckBox { Text = "Produto ativo", AutoSize = true, Checked = true };

        public FrmProdutos() : base("Produtos")
        {
            txtPesquisa.PlaceholderText = "Nome ou código...";
            painelFiltros.Controls.Add(UI.Rotulo("Categoria:"));
            painelFiltros.Controls.Add(cboFiltroCategoria);
            painelFiltros.Controls.Add(chkEstoqueBaixo);
            painelFiltros.Controls.Add(btnExportar);
            cboFiltroCategoria.SelectionChangeCommitted += (s, e) => Pesquisar();
            chkEstoqueBaixo.CheckedChanged += (s, e) => Pesquisar();

            AdicionarCampo("Código / código de barras *", txtCodigo);
            AdicionarCampo("Nome *", txtNome);
            AdicionarCampo("Descrição", txtDescricao);
            AdicionarCampo("Categoria *", cboCategoria);
            AdicionarCampo("Preço de custo (R$)", numCusto);
            AdicionarCampo("Preço de venda (R$) *", numVenda);
            AdicionarCampo("Estoque mínimo", numMinimo);
            AdicionarCampo("Estoque inicial (somente no cadastro)", numEstoqueInicial);
            painelCampos.Controls.Add(chkAtivo);

            UI.Colunas(grid,
                "Codigo|Código", "Nome|Nome", "CategoriaNome|Categoria",
                "PrecoVenda|Preço|C2", "Quantidade|Estoque", "EstoqueMinimo|Mínimo", "SituacaoEstoque|Situação", "AtivoTexto|Ativo");
            grid.Columns["colNome"].FillWeight = 200;

            // Destaca em vermelho os produtos com estoque baixo
            grid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || !(grid.Rows[e.RowIndex].DataBoundItem is Produto p)) return;
                if (p.EstoqueBaixo) e.CellStyle.ForeColor = UI.Perigo;
                if (!p.Ativo) e.CellStyle.ForeColor = Color.Gray;
            };

            Load += (s, e) => UI.Executar(CarregarCategorias);
        }

        private void CarregarCategorias()
        {
            var categorias = new CategoriaDAO().Listar();
            cboCategoria.DisplayMember = "Nome";
            cboCategoria.ValueMember = "Id";
            cboCategoria.DataSource = categorias;
            cboCategoria.SelectedIndex = -1;

            var filtro = new List<Categoria> { new Categoria { Id = 0, Nome = "(Todas)" } };
            filtro.AddRange(categorias);
            cboFiltroCategoria.DisplayMember = "Nome";
            cboFiltroCategoria.ValueMember = "Id";
            cboFiltroCategoria.DataSource = filtro;
        }

        protected override void Carregar(string filtro)
        {
            int categoriaId = cboFiltroCategoria.SelectedValue is int id ? id : 0;
            grid.DataSource = dao.Listar(filtro, categoriaId, chkEstoqueBaixo.Checked);
        }

        protected override void PreencherCampos(object item)
        {
            var p = (Produto)item;
            idSelecionado = p.Id;
            txtCodigo.Text = p.Codigo;
            txtNome.Text = p.Nome;
            txtDescricao.Text = p.Descricao;
            cboCategoria.SelectedValue = p.CategoriaId;
            numCusto.Value = Math.Min(numCusto.Maximum, p.PrecoCusto);
            numVenda.Value = Math.Min(numVenda.Maximum, p.PrecoVenda);
            numMinimo.Value = Math.Min(numMinimo.Maximum, p.EstoqueMinimo);
            numEstoqueInicial.Value = 0;
            numEstoqueInicial.Enabled = false; // alterações de saldo só pela tela de Estoque
            chkAtivo.Checked = p.Ativo;
        }

        protected override bool ValidarCampos()
        {
            if (!Validacao.Preenchido(txtCodigo.Text)) return Falha("Informe o código do produto.", txtCodigo);
            if (!Validacao.Preenchido(txtNome.Text)) return Falha("Informe o nome do produto.", txtNome);
            if (cboCategoria.SelectedValue == null) return Falha("Selecione a categoria.", cboCategoria);
            if (numVenda.Value <= 0) return Falha("Informe o preço de venda.", numVenda);
            if (numVenda.Value < numCusto.Value &&
                !UI.Confirmar("O preço de venda está MENOR que o custo. Deseja salvar mesmo assim?")) return false;
            return true;
        }

        protected override void SalvarRegistro()
        {
            var p = new Produto
            {
                Id = idSelecionado,
                Codigo = txtCodigo.Text,
                Nome = txtNome.Text,
                Descricao = txtDescricao.Text,
                CategoriaId = (int)cboCategoria.SelectedValue,
                PrecoCusto = numCusto.Value,
                PrecoVenda = numVenda.Value,
                EstoqueMinimo = (int)numMinimo.Value,
                Ativo = chkAtivo.Checked
            };
            if (p.Id == 0) dao.Inserir(p, (int)numEstoqueInicial.Value);
            else dao.Atualizar(p);
        }

        protected override void ExcluirRegistro()
        {
            try
            {
                dao.Excluir(idSelecionado);
            }
            catch (MySql.Data.MySqlClient.MySqlException ex) when (ex.Number == 1451)
            {
                throw new InvalidOperationException(
                    "Este produto já possui vendas ou pedidos de compra e não pode ser excluído.\n" +
                    "Desmarque a opção \"Produto ativo\" e salve para inativá-lo.");
            }
        }

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtCodigo.Clear(); txtNome.Clear(); txtDescricao.Clear();
            cboCategoria.SelectedIndex = -1;
            numCusto.Value = 0; numVenda.Value = 0; numMinimo.Value = 5; numEstoqueInicial.Value = 0;
            numEstoqueInicial.Enabled = true;
            chkAtivo.Checked = true;
        }
    }
}

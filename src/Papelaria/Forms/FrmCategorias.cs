using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmCategorias : FrmCadastroBase
    {
        private readonly CategoriaDAO dao = new CategoriaDAO();
        private readonly TextBox txtNome = new TextBox { MaxLength = 60 };
        private readonly TextBox txtDescricao = new TextBox { Multiline = true, Height = 80, MaxLength = 200 };

        public FrmCategorias() : base("Categorias")
        {
            AdicionarCampo("Nome *", txtNome);
            AdicionarCampo("Descrição", txtDescricao);
            UI.Colunas(grid, "Id|Cód.", "Nome|Nome", "Descricao|Descrição");
            grid.Columns[0].FillWeight = 20;
        }

        protected override void Carregar(string filtro) => grid.DataSource = dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var c = (Categoria)item;
            idSelecionado = c.Id;
            txtNome.Text = c.Nome;
            txtDescricao.Text = c.Descricao;
        }

        protected override bool ValidarCampos() =>
            Validacao.Preenchido(txtNome.Text) || Falha("Informe o nome da categoria.", txtNome);

        protected override void SalvarRegistro()
        {
            var c = new Categoria { Id = idSelecionado, Nome = txtNome.Text, Descricao = txtDescricao.Text };
            if (c.Id == 0) dao.Inserir(c); else dao.Atualizar(c);
        }

        protected override void ExcluirRegistro() => dao.Excluir(idSelecionado);

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtNome.Clear(); txtDescricao.Clear();
        }
    }
}

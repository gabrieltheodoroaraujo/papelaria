using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmFornecedores : FrmCadastroBase
    {
        private readonly FornecedorDAO dao = new FornecedorDAO();
        private readonly TextBox txtRazao = new TextBox { MaxLength = 120 };
        private readonly MaskedTextBox txtCnpj = new MaskedTextBox("00.000.000/0000-00") { TextMaskFormat = MaskFormat.ExcludePromptAndLiterals };
        private readonly TextBox txtEmail = new TextBox();
        private readonly TextBox txtTelefone = new TextBox { MaxLength = 20, PlaceholderText = "(11) 99999-9999" };
        private readonly TextBox txtContato = new TextBox();
        private readonly Button btnProdutos = UI.Botao("Produtos fornecidos...", UI.Primaria, 330);

        public FrmFornecedores() : base("Fornecedores")
        {
            txtPesquisa.PlaceholderText = "Razão social, CNPJ ou contato...";
            AdicionarCampo("Razão social *", txtRazao);
            AdicionarCampo("CNPJ *", txtCnpj);
            AdicionarCampo("E-mail", txtEmail);
            AdicionarCampo("Telefone", txtTelefone);
            AdicionarCampo("Pessoa de contato", txtContato);
            painelCampos.Controls.Add(new Label { Height = 10 });
            painelCampos.Controls.Add(btnProdutos);

            btnProdutos.Click += (s, e) =>
            {
                if (idSelecionado == 0) { UI.Aviso("Selecione um fornecedor na lista."); return; }
                using (var frm = new FrmFornecedorProdutos(idSelecionado, txtRazao.Text)) frm.ShowDialog(this);
            };

            UI.Colunas(grid, "Id|Cód.", "RazaoSocial|Razão social", "CnpjFormatado|CNPJ", "Telefone|Telefone", "Contato|Contato");
            grid.Columns[0].FillWeight = 25;
        }

        protected override void Carregar(string filtro) => grid.DataSource = dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var f = (Fornecedor)item;
            idSelecionado = f.Id;
            txtRazao.Text = f.RazaoSocial;
            txtCnpj.Text = f.Cnpj;
            txtEmail.Text = f.Email;
            txtTelefone.Text = f.Telefone;
            txtContato.Text = f.Contato;
        }

        protected override bool ValidarCampos()
        {
            if (!Validacao.Preenchido(txtRazao.Text)) return Falha("Informe a razão social.", txtRazao);
            if (!Validacao.CnpjValido(txtCnpj.Text)) return Falha("CNPJ inválido.", txtCnpj);
            if (!Validacao.EmailValido(txtEmail.Text)) return Falha("E-mail inválido.", txtEmail);
            return true;
        }

        protected override void SalvarRegistro()
        {
            var f = new Fornecedor
            {
                Id = idSelecionado,
                RazaoSocial = txtRazao.Text,
                Cnpj = Validacao.SomenteNumeros(txtCnpj.Text),
                Email = txtEmail.Text,
                Telefone = txtTelefone.Text,
                Contato = txtContato.Text
            };
            if (f.Id == 0) dao.Inserir(f); else dao.Atualizar(f);
        }

        protected override void ExcluirRegistro() => dao.Excluir(idSelecionado);

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtRazao.Clear(); txtCnpj.Clear(); txtEmail.Clear(); txtTelefone.Clear(); txtContato.Clear();
        }
    }
}

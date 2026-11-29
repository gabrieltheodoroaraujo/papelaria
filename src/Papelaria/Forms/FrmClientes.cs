using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmClientes : FrmCadastroBase
    {
        private readonly ClienteDAO dao = new ClienteDAO();
        private readonly TextBox txtNome = new TextBox();
        private readonly MaskedTextBox txtCpf = new MaskedTextBox("000.000.000-00") { TextMaskFormat = MaskFormat.ExcludePromptAndLiterals };
        private readonly TextBox txtEmail = new TextBox();
        private readonly TextBox txtTelefone = new TextBox { MaxLength = 20, PlaceholderText = "(11) 99999-9999" };
        private readonly TextBox txtEndereco = new TextBox { Multiline = true, Height = 60 };

        public FrmClientes() : base("Clientes")
        {
            txtPesquisa.PlaceholderText = "Nome, CPF ou e-mail...";
            AdicionarCampo("Nome *", txtNome);
            AdicionarCampo("CPF *", txtCpf);
            AdicionarCampo("E-mail", txtEmail);
            AdicionarCampo("Telefone", txtTelefone);
            AdicionarCampo("Endereço", txtEndereco);

            UI.Colunas(grid, "Id|Cód.", "Nome|Nome", "CpfFormatado|CPF", "Email|E-mail", "Telefone|Telefone");
            grid.Columns[0].FillWeight = 30;
        }

        protected override void Carregar(string filtro) => grid.DataSource = dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var c = (Cliente)item;
            idSelecionado = c.Id;
            txtNome.Text = c.Nome;
            txtCpf.Text = c.Cpf;
            txtEmail.Text = c.Email;
            txtTelefone.Text = c.Telefone;
            txtEndereco.Text = c.Endereco;
        }

        protected override bool ValidarCampos()
        {
            if (!Validacao.Preenchido(txtNome.Text)) return Falha("Informe o nome do cliente.", txtNome);
            if (!Validacao.CpfValido(txtCpf.Text)) return Falha("CPF inválido.", txtCpf);
            if (!Validacao.EmailValido(txtEmail.Text)) return Falha("E-mail inválido.", txtEmail);
            return true;
        }

        protected override void SalvarRegistro()
        {
            var c = new Cliente
            {
                Id = idSelecionado,
                Nome = txtNome.Text,
                Cpf = Validacao.SomenteNumeros(txtCpf.Text),
                Email = txtEmail.Text,
                Telefone = txtTelefone.Text,
                Endereco = txtEndereco.Text
            };
            if (c.Id == 0) dao.Inserir(c); else dao.Atualizar(c);
        }

        protected override void ExcluirRegistro() => dao.Excluir(idSelecionado);

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtNome.Clear(); txtCpf.Clear(); txtEmail.Clear(); txtTelefone.Clear(); txtEndereco.Clear();
            txtNome.Focus();
        }
    }
}

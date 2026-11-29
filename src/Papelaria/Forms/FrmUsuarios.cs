using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmUsuarios : FrmCadastroBase
    {
        private readonly UsuarioDAO dao = new UsuarioDAO();
        private readonly TextBox txtNome = new TextBox { MaxLength = 100 };
        private readonly TextBox txtLogin = new TextBox { MaxLength = 50 };
        private readonly TextBox txtSenha = new TextBox { UseSystemPasswordChar = true };
        private readonly TextBox txtConfirma = new TextBox { UseSystemPasswordChar = true };
        private readonly ComboBox cboPerfil = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox chkAtivo = new CheckBox { Text = "Usuário ativo", AutoSize = true, Checked = true };
        private readonly Label lblDicaSenha = new Label { AutoSize = true, ForeColor = Color.Gray, Text = "" };

        public FrmUsuarios() : base("Usuários")
        {
            cboPerfil.Items.AddRange(new object[] { "ADMIN", "VENDEDOR", "ESTOQUISTA" });
            AdicionarCampo("Nome *", txtNome);
            AdicionarCampo("Login *", txtLogin);
            AdicionarCampo("Senha *", txtSenha);
            AdicionarCampo("Confirmar senha *", txtConfirma);
            painelCampos.Controls.Add(lblDicaSenha);
            AdicionarCampo("Perfil de acesso *", cboPerfil);
            painelCampos.Controls.Add(chkAtivo);
            painelCampos.Controls.Add(new Label
            {
                AutoSize = false, Width = 330, Height = 80, ForeColor = Color.DimGray,
                Text = "ADMIN: acesso total.\nVENDEDOR: vendas, relatórios e clientes.\nESTOQUISTA: produtos, categorias, fornecedores, estoque e compras."
            });

            UI.Colunas(grid, "Id|Cód.", "Nome|Nome", "Login|Login", "Perfil|Perfil", "AtivoTexto|Ativo", "CriadoEm|Criado em|dd/MM/yyyy");
            grid.Columns[0].FillWeight = 30;
        }

        protected override void Carregar(string filtro) => grid.DataSource = dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var u = (Usuario)item;
            idSelecionado = u.Id;
            txtNome.Text = u.Nome;
            txtLogin.Text = u.Login;
            txtSenha.Clear(); txtConfirma.Clear();
            cboPerfil.SelectedItem = u.Perfil;
            chkAtivo.Checked = u.Ativo;
            lblDicaSenha.Text = "Deixe a senha em branco para mantê-la.";
        }

        protected override bool ValidarCampos()
        {
            if (!Validacao.Preenchido(txtNome.Text)) return Falha("Informe o nome.", txtNome);
            if (!Validacao.Preenchido(txtLogin.Text) || txtLogin.Text.Contains(" ")) return Falha("Informe um login sem espaços.", txtLogin);
            bool novo = idSelecionado == 0;
            if (novo || txtSenha.Text.Length > 0)
            {
                if (txtSenha.Text.Length < 6) return Falha("A senha deve ter pelo menos 6 caracteres.", txtSenha);
                if (txtSenha.Text != txtConfirma.Text) return Falha("A confirmação de senha não confere.", txtConfirma);
            }
            if (cboPerfil.SelectedItem == null) return Falha("Selecione o perfil.", cboPerfil);
            if (idSelecionado == Sessao.UsuarioId && (!chkAtivo.Checked || cboPerfil.SelectedItem.ToString() != "ADMIN"))
                return Falha("Você não pode inativar nem rebaixar o seu próprio usuário.", chkAtivo);
            return true;
        }

        protected override void SalvarRegistro()
        {
            var u = new Usuario
            {
                Id = idSelecionado,
                Nome = txtNome.Text,
                Login = txtLogin.Text,
                Perfil = cboPerfil.SelectedItem.ToString(),
                Ativo = chkAtivo.Checked
            };
            if (u.Id == 0) dao.Inserir(u, txtSenha.Text);
            else dao.Atualizar(u, txtSenha.Text);
        }

        protected override void ExcluirRegistro()
        {
            if (idSelecionado == Sessao.UsuarioId)
                throw new InvalidOperationException("Você não pode excluir o usuário que está logado.");
            try
            {
                dao.Excluir(idSelecionado);
            }
            catch (MySql.Data.MySqlClient.MySqlException ex) when (ex.Number == 1451)
            {
                throw new InvalidOperationException("Este usuário já registrou vendas/movimentações. Desmarque \"Usuário ativo\" para bloquear o acesso.");
            }
        }

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtNome.Clear(); txtLogin.Clear(); txtSenha.Clear(); txtConfirma.Clear();
            cboPerfil.SelectedIndex = -1;
            chkAtivo.Checked = true;
            lblDicaSenha.Text = "";
        }
    }
}

using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Util;

namespace Papelaria.Forms
{
    [DesignerCategory("Code")]
    public class FrmLogin : Form
    {
        private readonly TextBox txtLogin = new TextBox { Width = 300, Font = new Font("Segoe UI", 12F) };
        private readonly TextBox txtSenha = new TextBox { Width = 300, Font = new Font("Segoe UI", 12F), UseSystemPasswordChar = true };
        private readonly Label lblMensagem = new Label { Width = 300, Height = 40, ForeColor = UI.Perigo };
        private int tentativas;

        public FrmLogin()
        {
            UI.AplicarTema(this, "Papelaria - Login", 420, 500);
            MinimumSize = Size;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var cabecalho = new Panel { Dock = DockStyle.Top, Height = 120, BackColor = UI.Primaria };
            cabecalho.Controls.Add(new Label
            {
                Text = "Papelaria",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(40, 22)
            });
            cabecalho.Controls.Add(new Label
            {
                Text = "Sistema Gerenciador",
                ForeColor = Color.FromArgb(200, 220, 235),
                AutoSize = true,
                Location = new Point(45, 75)
            });

            var corpo = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                Padding = new Padding(45, 20, 20, 20),
                WrapContents = false
            };
            var btnEntrar = UI.Botao("Entrar", UI.Sucesso, 300);
            btnEntrar.Height = 42;
            btnEntrar.Click += (s, e) => Entrar();

            corpo.Controls.Add(UI.Rotulo("Usuário", true));
            corpo.Controls.Add(txtLogin);
            corpo.Controls.Add(UI.Rotulo("Senha", true));
            corpo.Controls.Add(txtSenha);
            corpo.Controls.Add(new Label { Height = 10 });
            corpo.Controls.Add(btnEntrar);
            corpo.Controls.Add(lblMensagem);
            corpo.Controls.Add(new Label
            {
                Text = "Teste: admin / admin123",
                ForeColor = Color.Gray,
                AutoSize = true
            });

            Controls.Add(corpo);
            Controls.Add(cabecalho);
            corpo.BringToFront();

            AcceptButton = btnEntrar;
            Shown += (s, e) => txtLogin.Focus();
        }

        private void Entrar()
        {
            lblMensagem.Text = "";
            if (!Validacao.Preenchido(txtLogin.Text) || !Validacao.Preenchido(txtSenha.Text))
            {
                lblMensagem.Text = "Informe usuário e senha.";
                return;
            }

            UI.Executar(() =>
            {
                var usuario = new UsuarioDAO().Autenticar(txtLogin.Text, txtSenha.Text);
                if (usuario == null)
                {
                    tentativas++;
                    lblMensagem.Text = "Usuário ou senha inválidos (" + tentativas + "/5).";
                    txtSenha.Clear();
                    txtSenha.Focus();
                    if (tentativas >= 5)
                    {
                        UI.Erro("Número máximo de tentativas atingido. O sistema será fechado.");
                        DialogResult = DialogResult.Cancel;
                    }
                    return;
                }

                Sessao.UsuarioLogado = usuario;
                AuditoriaDAO.Registrar("LOGIN", "usuarios", usuario.Id, "Login realizado");
                DialogResult = DialogResult.OK;
            });
        }
    }
}

using System.ComponentModel;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>
    /// Formulário base para os CRUDs: pesquisa no topo, grid no centro, campos e botões à direita.
    /// As telas de cadastro herdam desta classe e sobrescrevem os métodos virtuais.
    /// </summary>
    [DesignerCategory("Code")]
    public class FrmCadastroBase : Form
    {
        protected readonly DataGridView grid;
        protected readonly TextBox txtPesquisa;
        protected readonly FlowLayoutPanel painelFiltros;
        protected readonly FlowLayoutPanel painelCampos;
        protected readonly FlowLayoutPanel painelBotoes;
        protected readonly Button btnNovo, btnSalvar, btnExcluir, btnPesquisar, btnExportar;
        protected readonly Label lblModo;

        /// <summary>Id do registro em edição (0 = novo registro).</summary>
        protected int idSelecionado;

        public FrmCadastroBase() : this("Cadastro") { }

        public FrmCadastroBase(string titulo)
        {
            UI.AplicarTema(this, titulo);

            // ---------- Grid (centro) ----------
            grid = UI.Grid();
            grid.CellClick += (s, e) => { if (e.RowIndex >= 0) SelecionarLinhaAtual(); };
            grid.KeyUp += (s, e) => { if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) SelecionarLinhaAtual(); };

            // ---------- Topo: título + pesquisa ----------
            var painelTopo = new Panel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(12, 8, 12, 4) };
            var lblTitulo = new Label { Text = titulo, Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true, Location = new Point(12, 6) };
            painelFiltros = new FlowLayoutPanel { Location = new Point(10, 46), Height = 44, Width = 1060, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right, WrapContents = false };
            txtPesquisa = new TextBox { Width = 280, Margin = new Padding(3, 8, 3, 3), PlaceholderText = "Pesquisar..." };
            txtPesquisa.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Pesquisar(); } };
            btnPesquisar = UI.Botao("Pesquisar", UI.Primaria);
            btnPesquisar.Click += (s, e) => Pesquisar();
            btnExportar = UI.Botao("Exportar Excel", UI.Sucesso, 140);
            btnExportar.Click += (s, e) => Exportador.ParaExcel(grid, titulo.Replace(" ", "_"));
            painelFiltros.Controls.AddRange(new Control[] { txtPesquisa, btnPesquisar });
            painelTopo.Controls.Add(lblTitulo);
            painelTopo.Controls.Add(painelFiltros);

            // ---------- Direita: campos + botões ----------
            var painelDireita = new Panel { Dock = DockStyle.Right, Width = 380, BackColor = Color.White, Padding = new Padding(14) };
            lblModo = new Label { Dock = DockStyle.Top, Height = 30, Font = UI.FonteNegrito, ForeColor = UI.Sucesso, Text = "NOVO REGISTRO" };
            painelCampos = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            painelBotoes = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 96, FlowDirection = FlowDirection.LeftToRight };
            btnNovo = UI.Botao("Novo", UI.Neutro, 105);
            btnSalvar = UI.Botao("Salvar", UI.Sucesso, 105);
            btnExcluir = UI.Botao("Excluir", UI.Perigo, 105);
            btnNovo.Click += (s, e) => LimparCampos();
            btnSalvar.Click += (s, e) => ClicarSalvar();
            btnExcluir.Click += (s, e) => ClicarExcluir();
            painelBotoes.Controls.AddRange(new Control[] { btnNovo, btnSalvar, btnExcluir, btnExportar });

            painelDireita.Controls.Add(painelCampos);
            painelDireita.Controls.Add(painelBotoes);
            painelDireita.Controls.Add(lblModo);
            painelCampos.BringToFront();

            var painelGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 12) };
            painelGrid.Controls.Add(grid);

            Controls.Add(painelGrid);
            Controls.Add(painelDireita);
            Controls.Add(painelTopo);
            painelGrid.BringToFront();

            Load += (s, e) => { LimparCampos(); Pesquisar(); };
        }

        /// <summary>Adiciona um rótulo + controle ao painel de campos.</summary>
        protected void AdicionarCampo(string rotulo, Control controle)
        {
            painelCampos.Controls.Add(UI.Rotulo(rotulo));
            if (controle.Width < 100 || controle is TextBox || controle is ComboBox || controle is MaskedTextBox)
                controle.Width = 330;
            painelCampos.Controls.Add(controle);
        }

        protected void Pesquisar()
        {
            UI.Executar(() =>
            {
                Carregar(txtPesquisa.Text.Trim());
                grid.ClearSelection();
            });
        }

        private void SelecionarLinhaAtual()
        {
            if (grid.CurrentRow?.DataBoundItem == null) return;
            object item = grid.CurrentRow.DataBoundItem;
            if (!UI.Executar(() => PreencherCampos(item))) return;
            lblModo.Text = "EDITANDO REGISTRO #" + idSelecionado;
            lblModo.ForeColor = UI.Alerta;
        }

        private void ClicarSalvar()
        {
            if (!ValidarCampos()) return;
            bool ok = UI.Executar(() => SalvarRegistro());
            if (!ok) return;
            UI.Info("Registro salvo com sucesso!");
            LimparCampos();
            Pesquisar();
        }

        private void ClicarExcluir()
        {
            if (idSelecionado == 0) { UI.Aviso("Selecione um registro na lista para excluir."); return; }
            if (!UI.Confirmar("Deseja realmente excluir o registro selecionado?")) return;
            bool ok = UI.Executar(() => ExcluirRegistro());
            if (!ok) return;
            UI.Info("Registro excluído.");
            LimparCampos();
            Pesquisar();
        }

        // ------------------ Métodos que as telas filhas sobrescrevem ------------------

        protected virtual void Carregar(string filtro) { }
        protected virtual void PreencherCampos(object item) { }
        protected virtual bool ValidarCampos() => true;
        protected virtual void SalvarRegistro() { }
        protected virtual void ExcluirRegistro() { }

        /// <summary>Limpa os campos e volta ao modo "novo registro". Filhas devem chamar base.LimparCampos().</summary>
        protected virtual void LimparCampos()
        {
            idSelecionado = 0;
            lblModo.Text = "NOVO REGISTRO";
            lblModo.ForeColor = UI.Sucesso;
            grid.ClearSelection();
        }

        /// <summary>Exibe aviso e foca o controle; retorna false para uso em validações.</summary>
        protected bool Falha(string mensagem, Control controle)
        {
            UI.Aviso(mensagem);
            controle?.Focus();
            return false;
        }
    }
}

using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Cadastro de promoções e dos produtos participantes (N:N Promoção x Produto).</summary>
    [DesignerCategory("Code")]
    public class FrmPromocoes : FrmCadastroBase
    {
        private readonly PromocaoDAO dao = new PromocaoDAO();
        private readonly TextBox txtNome = new TextBox { MaxLength = 100 };
        private readonly NumericUpDown numPercentual = UI.Numero(90, 2);
        private readonly DateTimePicker dtInicio = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 140 };
        private readonly DateTimePicker dtFim = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 140 };
        private readonly CheckBox chkAtivo = new CheckBox { Text = "Promoção ativa", AutoSize = true, Checked = true };
        private readonly CheckedListBox lstProdutos = new CheckedListBox { Width = 330, Height = 200, CheckOnClick = true };

        public FrmPromocoes() : base("Promoções")
        {
            AdicionarCampo("Nome *", txtNome);
            AdicionarCampo("Desconto (%) *", numPercentual);
            AdicionarCampo("Início *", dtInicio);
            AdicionarCampo("Fim *", dtFim);
            painelCampos.Controls.Add(chkAtivo);
            AdicionarCampo("Produtos participantes *", lstProdutos);

            UI.Colunas(grid, "Id|Cód.", "Nome|Promoção", "DescontoPercentual|Desconto %|N2",
                "DataInicio|Início|dd/MM/yyyy", "DataFim|Fim|dd/MM/yyyy", "QtdProdutos|Produtos", "AtivoTexto|Ativa", "VigenteTexto|Vigente hoje");
            grid.Columns[0].FillWeight = 30;

            Load += (s, e) => UI.Executar(() =>
            {
                lstProdutos.DataSource = new ProdutoDAO().Listar(somenteAtivos: true);
            });
        }

        protected override void Carregar(string filtro) => grid.DataSource = dao.Listar(filtro);

        protected override void PreencherCampos(object item)
        {
            var p = (Promocao)item;
            idSelecionado = p.Id;
            txtNome.Text = p.Nome;
            numPercentual.Value = Math.Min(numPercentual.Maximum, p.DescontoPercentual);
            dtInicio.Value = p.DataInicio;
            dtFim.Value = p.DataFim;
            chkAtivo.Checked = p.Ativo;

            var ids = dao.ListarProdutosIds(p.Id);
            for (int i = 0; i < lstProdutos.Items.Count; i++)
                lstProdutos.SetItemChecked(i, ids.Contains(((Produto)lstProdutos.Items[i]).Id));
        }

        protected override bool ValidarCampos()
        {
            if (!Validacao.Preenchido(txtNome.Text)) return Falha("Informe o nome da promoção.", txtNome);
            if (numPercentual.Value <= 0) return Falha("Informe o percentual de desconto.", numPercentual);
            if (dtFim.Value.Date < dtInicio.Value.Date) return Falha("A data final deve ser maior ou igual à inicial.", dtFim);
            if (lstProdutos.CheckedItems.Count == 0) return Falha("Marque pelo menos um produto.", lstProdutos);
            return true;
        }

        protected override void SalvarRegistro()
        {
            var p = new Promocao
            {
                Id = idSelecionado,
                Nome = txtNome.Text,
                DescontoPercentual = numPercentual.Value,
                DataInicio = dtInicio.Value.Date,
                DataFim = dtFim.Value.Date,
                Ativo = chkAtivo.Checked,
                ProdutosIds = lstProdutos.CheckedItems.Cast<Produto>().Select(x => x.Id).ToList()
            };
            dao.Salvar(p);
        }

        protected override void ExcluirRegistro() => dao.Excluir(idSelecionado);

        protected override void LimparCampos()
        {
            base.LimparCampos();
            txtNome.Clear();
            numPercentual.Value = 10;
            dtInicio.Value = DateTime.Today;
            dtFim.Value = DateTime.Today.AddDays(30);
            chkAtivo.Checked = true;
            for (int i = 0; i < lstProdutos.Items.Count; i++) lstProdutos.SetItemChecked(i, false);
        }
    }
}

using System.ComponentModel;
using Papelaria.DAO;
using Papelaria.Util;

namespace Papelaria.Forms
{
    /// <summary>Consulta da auditoria de operações (somente ADMIN).</summary>
    [DesignerCategory("Code")]
    public class FrmAuditoria : Form
    {
        private readonly DateTimePicker dtDe = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DateTimePicker dtAte = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
        private readonly DataGridView grid = UI.Grid();

        public FrmAuditoria()
        {
            UI.AplicarTema(this, "Auditoria de operações", 1100, 650);
            var topo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(12, 8, 12, 0) };
            var titulo = new Label { Text = "Auditoria de operações", Font = UI.FonteTitulo, ForeColor = UI.Primaria, AutoSize = true };
            topo.Controls.Add(titulo);
            topo.SetFlowBreak(titulo, true);
            dtDe.Value = DateTime.Today.AddDays(-30);
            var btn = UI.Botao("Pesquisar", UI.Primaria);
            var btnExcel = UI.Botao("Exportar Excel", UI.Sucesso, 140);
            btn.Click += (s, e) => Pesquisar();
            btnExcel.Click += (s, e) => Exportador.ParaExcel(grid, "auditoria");
            topo.Controls.AddRange(new Control[] { UI.Rotulo("De:"), dtDe, UI.Rotulo("Até:"), dtAte, btn, btnExcel });

            grid.AutoGenerateColumns = true; // DataTable com aliases já amigáveis
            var painel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            painel.Controls.Add(grid);
            Controls.Add(painel);
            Controls.Add(topo);
            painel.BringToFront();

            Load += (s, e) => Pesquisar();
        }

        private void Pesquisar() =>
            UI.Executar(() =>
            {
                grid.DataSource = AuditoriaDAO.Listar(dtDe.Value, dtAte.Value);
                if (grid.Columns.Contains("Data/Hora"))
                    grid.Columns["Data/Hora"].DefaultCellStyle.Format = "dd/MM/yyyy HH:mm:ss";
                if (grid.Columns.Contains("Detalhes"))
                    grid.Columns["Detalhes"].FillWeight = 250;
            });
    }
}

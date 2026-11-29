using MySql.Data.MySqlClient;

namespace Papelaria.Util
{
    /// <summary>Tema visual personalizado e utilitários de interface.</summary>
    public static class UI
    {
        public static readonly Color Primaria = Color.FromArgb(18, 60, 90);
        public static readonly Color PrimariaClara = Color.FromArgb(31, 97, 141);
        public static readonly Color Fundo = Color.FromArgb(244, 246, 248);
        public static readonly Color Sucesso = Color.FromArgb(39, 140, 80);
        public static readonly Color Perigo = Color.FromArgb(192, 57, 43);
        public static readonly Color Alerta = Color.FromArgb(230, 126, 34);
        public static readonly Color Neutro = Color.FromArgb(108, 117, 125);

        public static readonly Font Fonte = new Font("Segoe UI", 10F);
        public static readonly Font FonteNegrito = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font FonteTitulo = new Font("Segoe UI", 16F, FontStyle.Bold);
        public static readonly Font FonteGrande = new Font("Segoe UI", 20F, FontStyle.Bold);

        /// <summary>Aplica fonte, cor de fundo e posição padrão a um formulário.</summary>
        public static void AplicarTema(Form form, string titulo, int largura = 1100, int altura = 680)
        {
            form.Text = titulo;
            form.Font = Fonte;
            form.BackColor = Fundo;
            form.Size = new Size(largura, altura);
            form.MinimumSize = new Size(Math.Min(largura, 900), Math.Min(altura, 560));
            form.StartPosition = FormStartPosition.CenterParent;
        }

        public static Button Botao(string texto, Color? cor = null, int largura = 120)
        {
            var b = new Button
            {
                Text = texto,
                Width = largura,
                Height = 36,
                FlatStyle = FlatStyle.Flat,
                BackColor = cor ?? PrimariaClara,
                ForeColor = Color.White,
                Font = FonteNegrito,
                Cursor = Cursors.Hand,
                Margin = new Padding(4)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public static Label Rotulo(string texto, bool negrito = false) => new Label
        {
            Text = texto,
            AutoSize = true,
            Font = negrito ? FonteNegrito : Fonte,
            Margin = new Padding(3, 8, 3, 2)
        };

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 34,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                Dock = DockStyle.Fill
            };
            g.RowTemplate.Height = 28;
            g.ColumnHeadersDefaultCellStyle.BackColor = Primaria;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = FonteNegrito;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primaria;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 225, 245);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            return g;
        }

        /// <summary>
        /// Define as colunas do grid. Formato de cada item: "Propriedade|Cabeçalho" ou "Propriedade|Cabeçalho|Formato".
        /// Ex.: "PrecoVenda|Preço|C2", "DataVenda|Data|dd/MM/yyyy HH:mm".
        /// </summary>
        public static void Colunas(DataGridView grid, params string[] definicoes)
        {
            grid.AutoGenerateColumns = false;
            grid.Columns.Clear();
            foreach (string def in definicoes)
            {
                string[] p = def.Split('|');
                var col = new DataGridViewTextBoxColumn
                {
                    DataPropertyName = p[0],
                    Name = "col" + p[0],
                    HeaderText = p.Length > 1 ? p[1] : p[0],
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };
                if (p.Length > 2) col.DefaultCellStyle.Format = p[2];
                if (p.Length > 2 && (p[2].StartsWith("C") || p[2].StartsWith("N")))
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                grid.Columns.Add(col);
            }
        }

        public static void Info(string msg) =>
            MessageBox.Show(msg, "Papelaria", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Aviso(string msg) =>
            MessageBox.Show(msg, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Erro(string msg) =>
            MessageBox.Show(msg, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static bool Confirmar(string msg) =>
            MessageBox.Show(msg, "Confirmação", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>Converte exceções técnicas em mensagens amigáveis.</summary>
        public static string TraduzirErro(Exception ex)
        {
            if (ex is MySqlException m)
            {
                switch (m.Number)
                {
                    case 1062: return "Já existe um registro com esse valor (CPF, CNPJ, código, login ou nome duplicado).";
                    case 1451: return "Não é possível excluir: este registro está sendo usado em outros cadastros (vendas, produtos, pedidos...).";
                    case 1452: return "Registro relacionado não encontrado (chave estrangeira inválida).";
                    case 3819: return "Valor inválido: uma regra do banco de dados foi violada (ex.: quantidade/preço negativo).";
                    case 1042:
                    case 0:    return "Não foi possível conectar ao MySQL. Verifique se o servidor está ligado e a string de conexão em Conexao/ConexaoBD.cs.\n\nDetalhe: " + m.Message;
                    case 1045: return "Usuário ou senha do MySQL incorretos. Ajuste em Conexao/ConexaoBD.cs.";
                    case 1049: return "O banco 'papelaria' não existe. Execute o script database/papelaria.sql.";
                    default:   return "Erro no banco de dados (" + m.Number + "): " + m.Message;
                }
            }
            return ex.Message;
        }

        /// <summary>Executa uma ação tratando exceções e exibindo mensagem amigável.</summary>
        public static bool Executar(Action acao)
        {
            try
            {
                acao();
                return true;
            }
            catch (Exception ex)
            {
                Erro(TraduzirErro(ex));
                return false;
            }
        }

        public static NumericUpDown Numero(decimal maximo, int casasDecimais = 0, int largura = 140) => new NumericUpDown
        {
            Maximum = maximo,
            Minimum = 0,
            DecimalPlaces = casasDecimais,
            ThousandsSeparator = true,
            Width = largura
        };
    }
}

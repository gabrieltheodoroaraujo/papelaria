using System.Drawing.Printing;
using System.Text;

namespace Papelaria.Util
{
    /// <summary>Exportação de grids para Excel (CSV) e impressão/PDF (via "Microsoft Print to PDF").</summary>
    public static class Exportador
    {
        /// <summary>Exporta as colunas visíveis do grid para CSV (abre direto no Excel).</summary>
        public static void ParaExcel(DataGridView grid, string nomeSugerido) =>
            UI.Executar(() => ParaExcelInterno(grid, nomeSugerido));

        private static void ParaExcelInterno(DataGridView grid, string nomeSugerido)
        {
            if (grid.Rows.Count == 0) { UI.Aviso("Não há dados para exportar."); return; }

            using (var dlg = new SaveFileDialog { Filter = "Planilha Excel (CSV)|*.csv", FileName = nomeSugerido + ".csv" })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;

                var sb = new StringBuilder();
                var colunas = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
                sb.AppendLine(string.Join(";", colunas.Select(c => Escapar(c.HeaderText))));
                foreach (DataGridViewRow row in grid.Rows)
                    sb.AppendLine(string.Join(";", colunas.Select(c => Escapar(row.Cells[c.Index].FormattedValue?.ToString()))));

                // UTF-8 com BOM para o Excel reconhecer acentos
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                UI.Info("Arquivo exportado com sucesso:\n" + dlg.FileName);
            }
        }

        private static string Escapar(string v)
        {
            v = v ?? "";
            if (v.Contains(";") || v.Contains("\"") || v.Contains("\n"))
                v = "\"" + v.Replace("\"", "\"\"") + "\"";
            return v;
        }

        /// <summary>
        /// Abre a pré-visualização de impressão do grid. Para gerar PDF, escolha a impressora
        /// "Microsoft Print to PDF" no botão de imprimir.
        /// </summary>
        public static void Imprimir(DataGridView grid, string titulo, string rodape) =>
            UI.Executar(() => ImprimirInterno(grid, titulo, rodape));

        private static void ImprimirInterno(DataGridView grid, string titulo, string rodape)
        {
            if (grid.Rows.Count == 0) { UI.Aviso("Não há dados para imprimir."); return; }

            var colunas = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
            int linhaAtual = 0;

            var doc = new PrintDocument { DocumentName = titulo };
            doc.DefaultPageSettings.Landscape = true;
            doc.BeginPrint += (s, e) => linhaAtual = 0;
            doc.PrintPage += (s, e) =>
            {
                var g = e.Graphics;
                var area = e.MarginBounds;
                float y = area.Top;

                using (var fTitulo = new Font("Segoe UI", 14F, FontStyle.Bold))
                using (var fCab = new Font("Segoe UI", 9F, FontStyle.Bold))
                using (var fTexto = new Font("Segoe UI", 9F))
                using (var pCab = new SolidBrush(UI.Primaria))
                {
                    g.DrawString(titulo, fTitulo, pCab, area.Left, y);
                    y += 28;
                    g.DrawString("Emitido em " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"), fTexto, Brushes.Gray, area.Left, y);
                    y += 24;

                    float totalLarg = colunas.Sum(c => c.Width);
                    float escala = area.Width / totalLarg;
                    float alturaLinha = fTexto.GetHeight(g) + 6;

                    // Cabeçalho
                    g.FillRectangle(pCab, area.Left, y, area.Width, alturaLinha);
                    float x = area.Left;
                    foreach (var c in colunas)
                    {
                        float w = c.Width * escala;
                        g.DrawString(c.HeaderText, fCab, Brushes.White, new RectangleF(x + 3, y + 3, w - 6, alturaLinha));
                        x += w;
                    }
                    y += alturaLinha;

                    // Linhas
                    while (linhaAtual < grid.Rows.Count)
                    {
                        if (y + alturaLinha > area.Bottom - 30) { e.HasMorePages = true; return; }
                        x = area.Left;
                        var row = grid.Rows[linhaAtual];
                        foreach (var c in colunas)
                        {
                            float w = c.Width * escala;
                            g.DrawString(row.Cells[c.Index].FormattedValue?.ToString() ?? "", fTexto, Brushes.Black,
                                new RectangleF(x + 3, y + 3, w - 6, alturaLinha));
                            x += w;
                        }
                        g.DrawLine(Pens.LightGray, area.Left, y + alturaLinha, area.Right, y + alturaLinha);
                        y += alturaLinha;
                        linhaAtual++;
                    }

                    if (!string.IsNullOrEmpty(rodape))
                        g.DrawString(rodape, fCab, Brushes.Black, area.Left, y + 10);
                    e.HasMorePages = false;
                }
            };

            using (var preview = new PrintPreviewDialog { Document = doc, Width = 1000, Height = 700 })
                preview.ShowDialog();
        }
    }
}

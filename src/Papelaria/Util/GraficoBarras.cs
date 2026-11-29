namespace Papelaria.Util
{
    /// <summary>Gráfico de barras simples desenhado com GDI+ (sem bibliotecas externas).</summary>
    public class GraficoBarras : Panel
    {
        public string Titulo { get; set; } = "";
        public List<KeyValuePair<string, decimal>> Dados { get; private set; } = new List<KeyValuePair<string, decimal>>();

        public GraficoBarras()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            ResizeRedraw = true;
        }

        public void DefinirDados(List<KeyValuePair<string, decimal>> dados)
        {
            Dados = dados ?? new List<KeyValuePair<string, decimal>>();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using (var fonteTitulo = new Font("Segoe UI", 11F, FontStyle.Bold))
                g.DrawString(Titulo, fonteTitulo, new SolidBrush(UI.Primaria), 10, 8);

            if (Dados.Count == 0) return;

            int margemTopo = 50, margemBase = 30, margemLateral = 20;
            int alturaUtil = Height - margemTopo - margemBase;
            int larguraUtil = Width - 2 * margemLateral;
            if (alturaUtil <= 10 || larguraUtil <= 10) return;

            decimal max = Dados.Max(d => d.Value);
            if (max <= 0) max = 1;

            float larguraFatia = (float)larguraUtil / Dados.Count;
            float larguraBarra = larguraFatia * 0.6f;

            using (var fonte = new Font("Segoe UI", 8F))
            using (var pincel = new SolidBrush(UI.PrimariaClara))
            using (var pincelTexto = new SolidBrush(Color.FromArgb(60, 60, 60)))
            using (var caneta = new Pen(Color.FromArgb(220, 220, 220)))
            {
                float baseY = margemTopo + alturaUtil;
                g.DrawLine(caneta, margemLateral, baseY, Width - margemLateral, baseY);

                for (int i = 0; i < Dados.Count; i++)
                {
                    float altura = (float)(Dados[i].Value / max) * (alturaUtil - 18);
                    float x = margemLateral + i * larguraFatia + (larguraFatia - larguraBarra) / 2;
                    float y = baseY - altura;
                    g.FillRectangle(pincel, x, y, larguraBarra, altura);

                    string valor = Dados[i].Value.ToString("C0");
                    SizeF tv = g.MeasureString(valor, fonte);
                    g.DrawString(valor, fonte, pincelTexto, x + (larguraBarra - tv.Width) / 2, y - tv.Height);

                    SizeF tr = g.MeasureString(Dados[i].Key, fonte);
                    g.DrawString(Dados[i].Key, fonte, pincelTexto, x + (larguraBarra - tr.Width) / 2, baseY + 4);
                }
            }
        }
    }
}

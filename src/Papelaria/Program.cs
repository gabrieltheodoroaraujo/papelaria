using System.Globalization;
using Papelaria.Forms;

namespace Papelaria
{
    internal static class Program
    {
        /// <summary>Ponto de entrada: abre o login e, se autenticado, a tela principal.</summary>
        [STAThread]
        static void Main()
        {
            // Formatação brasileira (R$, vírgula decimal, datas dd/MM/yyyy)
            var ptBR = new CultureInfo("pt-BR");
            CultureInfo.DefaultThreadCurrentCulture = ptBR;
            CultureInfo.DefaultThreadCurrentUICulture = ptBR;
            Thread.CurrentThread.CurrentCulture = ptBR;
            Thread.CurrentThread.CurrentUICulture = ptBR;

            ApplicationConfiguration.Initialize();

            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }
            Application.Run(new FrmPrincipal());
        }
    }
}

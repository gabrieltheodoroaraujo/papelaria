namespace Papelaria.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public string Login { get; set; }
        /// <summary>ADMIN, VENDEDOR ou ESTOQUISTA</summary>
        public string Perfil { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }
        public string AtivoTexto => Ativo ? "Sim" : "Não";
    }
}

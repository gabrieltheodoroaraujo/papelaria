namespace Papelaria.Models
{
    public class MovimentacaoEstoque
    {
        public int Id { get; set; }
        public int ProdutoId { get; set; }
        public string ProdutoNome { get; set; }
        public string UsuarioNome { get; set; }
        /// <summary>ENTRADA ou SAIDA</summary>
        public string Tipo { get; set; }
        public int Quantidade { get; set; }
        public string Motivo { get; set; }
        public DateTime DataMov { get; set; }
    }
}

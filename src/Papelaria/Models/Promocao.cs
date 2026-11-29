namespace Papelaria.Models
{
    public class Promocao
    {
        public int Id { get; set; }
        public string Nome { get; set; }
        public decimal DescontoPercentual { get; set; }
        public DateTime DataInicio { get; set; }
        public DateTime DataFim { get; set; }
        public bool Ativo { get; set; } = true;
        public int QtdProdutos { get; set; }

        /// <summary>Produtos participantes (N:N Promoção x Produto).</summary>
        public List<int> ProdutosIds { get; set; } = new List<int>();

        public string AtivoTexto => Ativo ? "Sim" : "Não";
        public bool Vigente => Ativo && DateTime.Today >= DataInicio.Date && DateTime.Today <= DataFim.Date;
        public string VigenteTexto => Vigente ? "Sim" : "Não";
    }
}

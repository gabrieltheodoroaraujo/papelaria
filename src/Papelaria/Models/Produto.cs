namespace Papelaria.Models
{
    public class Produto
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Nome { get; set; }
        public string Descricao { get; set; }
        public int CategoriaId { get; set; }
        public string CategoriaNome { get; set; }
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public int EstoqueMinimo { get; set; }
        public bool Ativo { get; set; } = true;

        /// <summary>Saldo atual (vem da tabela estoque).</summary>
        public int Quantidade { get; set; }

        public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;
        public string SituacaoEstoque => Quantidade == 0 ? "ZERADO" : EstoqueBaixo ? "BAIXO" : "OK";
        public string AtivoTexto => Ativo ? "Sim" : "Não";

        public override string ToString() => $"{Codigo} - {Nome}";
    }
}

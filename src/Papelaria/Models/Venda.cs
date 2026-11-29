namespace Papelaria.Models
{
    public class Venda
    {
        public int Id { get; set; }
        public int? ClienteId { get; set; }
        public string ClienteNome { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNome { get; set; }
        public DateTime DataVenda { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Desconto { get; set; }
        public decimal Total { get; set; }
        /// <summary>DINHEIRO, DEBITO, CREDITO ou PIX</summary>
        public string FormaPagamento { get; set; }
        public List<ItemVenda> Itens { get; set; } = new List<ItemVenda>();

        /// <summary>Recalcula subtotal, desconto e total a partir dos itens.</summary>
        public void CalcularTotais()
        {
            Subtotal = Itens.Sum(i => i.Quantidade * i.PrecoUnitario);
            Desconto = Itens.Sum(i => i.Desconto);
            Total = Subtotal - Desconto;
        }
    }

    /// <summary>Associação N:N Venda x Produto (tabela itens_venda).</summary>
    public class ItemVenda
    {
        public int ProdutoId { get; set; }
        public string ProdutoCodigo { get; set; }
        public string ProdutoNome { get; set; }
        public int Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        /// <summary>Percentual de promoção aplicado (não é gravado, serve para recálculo).</summary>
        public decimal PercentualPromocao { get; set; }
        public decimal Desconto { get; set; }
        public decimal Subtotal { get; set; }

        public void Recalcular()
        {
            decimal bruto = Quantidade * PrecoUnitario;
            Desconto = Math.Round(bruto * PercentualPromocao / 100m, 2, MidpointRounding.AwayFromZero);
            Subtotal = bruto - Desconto;
        }
    }
}

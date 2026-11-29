namespace Papelaria.Models
{
    public class PedidoCompra
    {
        public int Id { get; set; }
        public int FornecedorId { get; set; }
        public string FornecedorNome { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNome { get; set; }
        public DateTime DataPedido { get; set; }
        public DateTime? DataRecebimento { get; set; }
        /// <summary>ABERTO, RECEBIDO ou CANCELADO</summary>
        public string Status { get; set; }
        public decimal Total { get; set; }
        public List<ItemPedidoCompra> Itens { get; set; } = new List<ItemPedidoCompra>();
    }

    /// <summary>Associação N:N Pedido de Compra x Produto (tabela itens_pedido_compra).</summary>
    public class ItemPedidoCompra
    {
        public int ProdutoId { get; set; }
        public string ProdutoNome { get; set; }
        public int Quantidade { get; set; }
        public decimal CustoUnitario { get; set; }
        public decimal Subtotal => Quantidade * CustoUnitario;
    }
}

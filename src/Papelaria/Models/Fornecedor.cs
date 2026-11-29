namespace Papelaria.Models
{
    public class Fornecedor
    {
        public int Id { get; set; }
        public string RazaoSocial { get; set; }
        public string Cnpj { get; set; }
        public string Email { get; set; }
        public string Telefone { get; set; }
        public string Contato { get; set; }

        public string CnpjFormatado =>
            Cnpj != null && Cnpj.Length == 14
                ? $"{Cnpj.Substring(0, 2)}.{Cnpj.Substring(2, 3)}.{Cnpj.Substring(5, 3)}/{Cnpj.Substring(8, 4)}-{Cnpj.Substring(12, 2)}"
                : Cnpj;

        public override string ToString() => RazaoSocial;
    }

    /// <summary>Associação N:N Fornecedor x Produto (tabela fornecedores_produtos).</summary>
    public class FornecedorProduto
    {
        public int FornecedorId { get; set; }
        public int ProdutoId { get; set; }
        public string ProdutoCodigo { get; set; }
        public string ProdutoNome { get; set; }
        public decimal PrecoCusto { get; set; }
        public int PrazoEntregaDias { get; set; }
    }
}

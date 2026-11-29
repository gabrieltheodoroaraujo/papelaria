using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class FornecedorDAO
    {
        public List<Fornecedor> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM fornecedores WHERE razao_social LIKE @f OR cnpj LIKE @f OR contato LIKE @f ORDER BY razao_social";
            var lista = new List<Fornecedor>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new Fornecedor
                        {
                            Id = r.Inteiro("id"),
                            RazaoSocial = r.Texto("razao_social"),
                            Cnpj = r.Texto("cnpj"),
                            Email = r.Texto("email"),
                            Telefone = r.Texto("telefone"),
                            Contato = r.Texto("contato")
                        });
            }
            return lista;
        }

        public void Inserir(Fornecedor f)
        {
            const string sql = "INSERT INTO fornecedores (razao_social, cnpj, email, telefone, contato) VALUES (@razao, @cnpj, @email, @tel, @contato)";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                Parametros(cmd, f);
                cmd.ExecuteNonQuery();
                f.Id = (int)cmd.LastInsertedId;
            }
            AuditoriaDAO.Registrar("INSERIR", "fornecedores", f.Id, f.RazaoSocial);
        }

        public void Atualizar(Fornecedor f)
        {
            const string sql = "UPDATE fornecedores SET razao_social = @razao, cnpj = @cnpj, email = @email, telefone = @tel, contato = @contato WHERE id = @id";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                Parametros(cmd, f);
                cmd.Parameters.AddWithValue("@id", f.Id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "fornecedores", f.Id, f.RazaoSocial);
        }

        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM fornecedores WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("EXCLUIR", "fornecedores", id, null);
        }

        // ---------- N:N Fornecedor x Produto ----------

        public List<FornecedorProduto> ListarProdutos(int fornecedorId)
        {
            const string sql =
                "SELECT fp.*, p.codigo, p.nome FROM fornecedores_produtos fp " +
                "JOIN produtos p ON p.id = fp.produto_id WHERE fp.fornecedor_id = @id ORDER BY p.nome";
            var lista = new List<FornecedorProduto>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", fornecedorId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new FornecedorProduto
                        {
                            FornecedorId = r.Inteiro("fornecedor_id"),
                            ProdutoId = r.Inteiro("produto_id"),
                            ProdutoCodigo = r.Texto("codigo"),
                            ProdutoNome = r.Texto("nome"),
                            PrecoCusto = r.Decimal("preco_custo"),
                            PrazoEntregaDias = r.Inteiro("prazo_entrega_dias")
                        });
            }
            return lista;
        }

        /// <summary>Inclui ou atualiza o vínculo fornecedor x produto.</summary>
        public void SalvarProduto(FornecedorProduto fp)
        {
            const string sql =
                "INSERT INTO fornecedores_produtos (fornecedor_id, produto_id, preco_custo, prazo_entrega_dias) " +
                "VALUES (@f, @p, @custo, @prazo) " +
                "ON DUPLICATE KEY UPDATE preco_custo = VALUES(preco_custo), prazo_entrega_dias = VALUES(prazo_entrega_dias)";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", fp.FornecedorId);
                cmd.Parameters.AddWithValue("@p", fp.ProdutoId);
                cmd.Parameters.AddWithValue("@custo", fp.PrecoCusto);
                cmd.Parameters.AddWithValue("@prazo", fp.PrazoEntregaDias);
                cmd.ExecuteNonQuery();
            }
        }

        public void RemoverProduto(int fornecedorId, int produtoId)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM fornecedores_produtos WHERE fornecedor_id = @f AND produto_id = @p", conn))
            {
                cmd.Parameters.AddWithValue("@f", fornecedorId);
                cmd.Parameters.AddWithValue("@p", produtoId);
                cmd.ExecuteNonQuery();
            }
        }

        private static void Parametros(MySqlCommand cmd, Fornecedor f)
        {
            cmd.Parameters.AddWithValue("@razao", f.RazaoSocial.Trim());
            cmd.Parameters.AddWithValue("@cnpj", f.Cnpj);
            cmd.Parameters.AddWithValue("@email", DbExtensoes.Nulo(f.Email));
            cmd.Parameters.AddWithValue("@tel", DbExtensoes.Nulo(f.Telefone));
            cmd.Parameters.AddWithValue("@contato", DbExtensoes.Nulo(f.Contato));
        }
    }
}

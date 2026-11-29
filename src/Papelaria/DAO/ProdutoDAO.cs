using System.Text;
using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.DAO
{
    public class ProdutoDAO
    {
        private const string SELECT_BASE =
            "SELECT p.*, c.nome AS categoria_nome, COALESCE(e.quantidade, 0) AS quantidade " +
            "FROM produtos p " +
            "JOIN categorias c ON c.id = p.categoria_id " +
            "LEFT JOIN estoque e ON e.produto_id = p.id ";

        /// <summary>
        /// Pesquisa de produtos com filtros: texto (nome/código), categoria (0 = todas),
        /// somente estoque baixo e somente ativos.
        /// </summary>
        public List<Produto> Listar(string filtro = "", int categoriaId = 0, bool somenteEstoqueBaixo = false, bool somenteAtivos = false)
        {
            var sql = new StringBuilder(SELECT_BASE + "WHERE (p.nome LIKE @f OR p.codigo LIKE @f) ");
            if (categoriaId > 0) sql.Append("AND p.categoria_id = @cat ");
            if (somenteEstoqueBaixo) sql.Append("AND COALESCE(e.quantidade, 0) <= p.estoque_minimo ");
            if (somenteAtivos) sql.Append("AND p.ativo = 1 ");
            sql.Append("ORDER BY p.nome");

            var lista = new List<Produto>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql.ToString(), conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                if (categoriaId > 0) cmd.Parameters.AddWithValue("@cat", categoriaId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) lista.Add(Mapear(r));
            }
            return lista;
        }

        /// <summary>Insere o produto e cria o registro de estoque (com estoque inicial) na mesma transação.</summary>
        public void Inserir(Produto p, int estoqueInicial)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    const string sql =
                        "INSERT INTO produtos (codigo, nome, descricao, categoria_id, preco_custo, preco_venda, estoque_minimo, ativo) " +
                        "VALUES (@codigo, @nome, @desc, @cat, @custo, @venda, @min, @ativo)";
                    using (var cmd = new MySqlCommand(sql, conn, tx))
                    {
                        Parametros(cmd, p);
                        cmd.ExecuteNonQuery();
                        p.Id = (int)cmd.LastInsertedId;
                    }

                    using (var cmd = new MySqlCommand("INSERT INTO estoque (produto_id, quantidade) VALUES (@id, @qtd)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", p.Id);
                        cmd.Parameters.AddWithValue("@qtd", estoqueInicial);
                        cmd.ExecuteNonQuery();
                    }

                    if (estoqueInicial > 0)
                        EstoqueDAO.InserirMovimentacao(conn, tx, p.Id, "ENTRADA", estoqueInicial, "Estoque inicial do cadastro");

                    AuditoriaDAO.Registrar(conn, tx, "INSERIR", "produtos", p.Id, p.Codigo + " - " + p.Nome);
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public void Atualizar(Produto p)
        {
            const string sql =
                "UPDATE produtos SET codigo = @codigo, nome = @nome, descricao = @desc, categoria_id = @cat, " +
                "preco_custo = @custo, preco_venda = @venda, estoque_minimo = @min, ativo = @ativo WHERE id = @id";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                Parametros(cmd, p);
                cmd.Parameters.AddWithValue("@id", p.Id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "produtos", p.Id, p.Codigo + " - " + p.Nome);
        }

        /// <summary>Exclui o produto. Se já tiver vendas/pedidos, o banco bloqueia (FK) e o usuário deve inativá-lo.</summary>
        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    // o histórico de movimentações só é apagado se o produto puder ser excluído
                    using (var cmd = new MySqlCommand("DELETE FROM movimentacoes_estoque WHERE produto_id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    using (var cmd = new MySqlCommand("DELETE FROM produtos WHERE id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                    AuditoriaDAO.Registrar(conn, tx, "EXCLUIR", "produtos", id, null);
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        /// <summary>Produtos fornecidos por um fornecedor (via N:N), com o custo negociado.</summary>
        public List<Produto> ListarPorFornecedor(int fornecedorId)
        {
            const string sql = SELECT_BASE +
                "JOIN fornecedores_produtos fp ON fp.produto_id = p.id " +
                "WHERE fp.fornecedor_id = @f AND p.ativo = 1 ORDER BY p.nome";
            var lista = new List<Produto>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql.Replace("SELECT p.*,", "SELECT p.*, fp.preco_custo AS custo_fornecedor,"), conn))
            {
                cmd.Parameters.AddWithValue("@f", fornecedorId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        var p = Mapear(r);
                        p.PrecoCusto = r.Decimal("custo_fornecedor");
                        lista.Add(p);
                    }
            }
            return lista;
        }

        private static void Parametros(MySqlCommand cmd, Produto p)
        {
            cmd.Parameters.AddWithValue("@codigo", p.Codigo.Trim());
            cmd.Parameters.AddWithValue("@nome", p.Nome.Trim());
            cmd.Parameters.AddWithValue("@desc", DbExtensoes.Nulo(p.Descricao));
            cmd.Parameters.AddWithValue("@cat", p.CategoriaId);
            cmd.Parameters.AddWithValue("@custo", p.PrecoCusto);
            cmd.Parameters.AddWithValue("@venda", p.PrecoVenda);
            cmd.Parameters.AddWithValue("@min", p.EstoqueMinimo);
            cmd.Parameters.AddWithValue("@ativo", p.Ativo);
        }

        private static Produto Mapear(MySqlDataReader r) => new Produto
        {
            Id = r.Inteiro("id"),
            Codigo = r.Texto("codigo"),
            Nome = r.Texto("nome"),
            Descricao = r.Texto("descricao"),
            CategoriaId = r.Inteiro("categoria_id"),
            CategoriaNome = r.Texto("categoria_nome"),
            PrecoCusto = r.Decimal("preco_custo"),
            PrecoVenda = r.Decimal("preco_venda"),
            EstoqueMinimo = r.Inteiro("estoque_minimo"),
            Ativo = r.Booleano("ativo"),
            Quantidade = r.Inteiro("quantidade")
        };
    }
}

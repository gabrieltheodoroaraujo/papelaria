using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class PromocaoDAO
    {
        public List<Promocao> Listar(string filtro = "")
        {
            const string sql =
                "SELECT pr.*, (SELECT COUNT(*) FROM promocoes_produtos pp WHERE pp.promocao_id = pr.id) AS qtd " +
                "FROM promocoes pr WHERE pr.nome LIKE @f ORDER BY pr.data_inicio DESC";
            var lista = new List<Promocao>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new Promocao
                        {
                            Id = r.Inteiro("id"),
                            Nome = r.Texto("nome"),
                            DescontoPercentual = r.Decimal("desconto_percentual"),
                            DataInicio = r.Data("data_inicio"),
                            DataFim = r.Data("data_fim"),
                            Ativo = r.Booleano("ativo"),
                            QtdProdutos = r.Inteiro("qtd")
                        });
            }
            return lista;
        }

        public List<int> ListarProdutosIds(int promocaoId)
        {
            var ids = new List<int>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("SELECT produto_id FROM promocoes_produtos WHERE promocao_id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", promocaoId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) ids.Add(r.GetInt32(0));
            }
            return ids;
        }

        /// <summary>Insere (Id = 0) ou atualiza a promoção e regrava os produtos participantes.</summary>
        public void Salvar(Promocao p)
        {
            bool novo = p.Id == 0;
            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    string sql = novo
                        ? "INSERT INTO promocoes (nome, desconto_percentual, data_inicio, data_fim, ativo) VALUES (@n, @d, @i, @f, @a)"
                        : "UPDATE promocoes SET nome = @n, desconto_percentual = @d, data_inicio = @i, data_fim = @f, ativo = @a WHERE id = @id";
                    using (var cmd = new MySqlCommand(sql, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@n", p.Nome.Trim());
                        cmd.Parameters.AddWithValue("@d", p.DescontoPercentual);
                        cmd.Parameters.AddWithValue("@i", p.DataInicio.Date);
                        cmd.Parameters.AddWithValue("@f", p.DataFim.Date);
                        cmd.Parameters.AddWithValue("@a", p.Ativo);
                        if (!novo) cmd.Parameters.AddWithValue("@id", p.Id);
                        cmd.ExecuteNonQuery();
                        if (novo) p.Id = (int)cmd.LastInsertedId;
                    }

                    using (var cmd = new MySqlCommand("DELETE FROM promocoes_produtos WHERE promocao_id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", p.Id);
                        cmd.ExecuteNonQuery();
                    }
                    foreach (int produtoId in p.ProdutosIds.Distinct())
                    {
                        using (var cmd = new MySqlCommand("INSERT INTO promocoes_produtos (promocao_id, produto_id) VALUES (@pr, @p)", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@pr", p.Id);
                            cmd.Parameters.AddWithValue("@p", produtoId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    AuditoriaDAO.Registrar(conn, tx, novo ? "INSERIR" : "ALTERAR", "promocoes", p.Id, p.Nome);
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM promocoes WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("EXCLUIR", "promocoes", id, null);
        }

        /// <summary>Maior percentual de desconto vigente hoje para o produto (0 se não houver).</summary>
        public decimal PercentualVigente(int produtoId)
        {
            const string sql =
                "SELECT COALESCE(MAX(pr.desconto_percentual), 0) FROM promocoes pr " +
                "JOIN promocoes_produtos pp ON pp.promocao_id = pr.id " +
                "WHERE pp.produto_id = @p AND pr.ativo = 1 AND CURDATE() BETWEEN pr.data_inicio AND pr.data_fim";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@p", produtoId);
                return Convert.ToDecimal(cmd.ExecuteScalar());
            }
        }
    }
}

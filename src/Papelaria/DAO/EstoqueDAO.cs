using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.DAO
{
    /// <summary>Controle de estoque: entradas, saídas e histórico.</summary>
    public class EstoqueDAO
    {
        /// <summary>
        /// Registra uma movimentação manual (ENTRADA ou SAIDA) com transação e bloqueio da linha
        /// do estoque (SELECT ... FOR UPDATE) para evitar saldo negativo em acessos simultâneos.
        /// </summary>
        public void Movimentar(int produtoId, string tipo, int quantidade, string motivo)
        {
            if (quantidade <= 0) throw new ArgumentException("A quantidade deve ser maior que zero.");
            if (tipo != "ENTRADA" && tipo != "SAIDA") throw new ArgumentException("Tipo de movimentação inválido.");

            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    int saldo = ObterSaldoComBloqueio(conn, tx, produtoId);
                    if (tipo == "SAIDA" && quantidade > saldo)
                        throw new InvalidOperationException($"Estoque insuficiente. Saldo atual: {saldo}.");

                    AtualizarSaldo(conn, tx, produtoId, tipo == "ENTRADA" ? quantidade : -quantidade);
                    InserirMovimentacao(conn, tx, produtoId, tipo, quantidade, motivo);
                    AuditoriaDAO.Registrar(conn, tx, tipo, "estoque", produtoId, $"{quantidade} un. - {motivo}");
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public List<MovimentacaoEstoque> ListarMovimentacoes(int produtoId = 0, int limite = 200)
        {
            string sql =
                "SELECT m.*, p.nome AS produto_nome, u.login AS usuario_nome FROM movimentacoes_estoque m " +
                "JOIN produtos p ON p.id = m.produto_id JOIN usuarios u ON u.id = m.usuario_id " +
                (produtoId > 0 ? "WHERE m.produto_id = @p " : "") +
                "ORDER BY m.data_mov DESC, m.id DESC LIMIT @lim";
            var lista = new List<MovimentacaoEstoque>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (produtoId > 0) cmd.Parameters.AddWithValue("@p", produtoId);
                cmd.Parameters.AddWithValue("@lim", limite);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new MovimentacaoEstoque
                        {
                            Id = r.Inteiro("id"),
                            ProdutoId = r.Inteiro("produto_id"),
                            ProdutoNome = r.Texto("produto_nome"),
                            UsuarioNome = r.Texto("usuario_nome"),
                            Tipo = r.Texto("tipo"),
                            Quantidade = r.Inteiro("quantidade"),
                            Motivo = r.Texto("motivo"),
                            DataMov = r.Data("data_mov")
                        });
            }
            return lista;
        }

        // ----------------- Métodos usados dentro de transações (Venda, Compra, Produto) -----------------

        internal static int ObterSaldoComBloqueio(MySqlConnection conn, MySqlTransaction tx, int produtoId)
        {
            using (var cmd = new MySqlCommand("SELECT quantidade FROM estoque WHERE produto_id = @p FOR UPDATE", conn, tx))
            {
                cmd.Parameters.AddWithValue("@p", produtoId);
                object v = cmd.ExecuteScalar();
                if (v == null || v == DBNull.Value)
                {
                    // produto sem linha de estoque: cria com zero
                    using (var ins = new MySqlCommand("INSERT INTO estoque (produto_id, quantidade) VALUES (@p, 0)", conn, tx))
                    {
                        ins.Parameters.AddWithValue("@p", produtoId);
                        ins.ExecuteNonQuery();
                    }
                    return 0;
                }
                return Convert.ToInt32(v);
            }
        }

        /// <summary>Soma 'delta' ao saldo (positivo = entrada, negativo = saída).</summary>
        internal static void AtualizarSaldo(MySqlConnection conn, MySqlTransaction tx, int produtoId, int delta)
        {
            using (var cmd = new MySqlCommand("UPDATE estoque SET quantidade = quantidade + @d WHERE produto_id = @p", conn, tx))
            {
                cmd.Parameters.AddWithValue("@d", delta);
                cmd.Parameters.AddWithValue("@p", produtoId);
                cmd.ExecuteNonQuery();
            }
        }

        internal static void InserirMovimentacao(MySqlConnection conn, MySqlTransaction tx, int produtoId, string tipo, int quantidade, string motivo)
        {
            const string sql = "INSERT INTO movimentacoes_estoque (produto_id, usuario_id, tipo, quantidade, motivo) VALUES (@p, @u, @t, @q, @m)";
            using (var cmd = new MySqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@p", produtoId);
                cmd.Parameters.AddWithValue("@u", Sessao.UsuarioId ?? 1);
                cmd.Parameters.AddWithValue("@t", tipo);
                cmd.Parameters.AddWithValue("@q", quantidade);
                cmd.Parameters.AddWithValue("@m", string.IsNullOrWhiteSpace(motivo) ? "Não informado" : motivo.Trim());
                cmd.ExecuteNonQuery();
            }
        }
    }
}

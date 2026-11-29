using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.DAO
{
    public class PedidoCompraDAO
    {
        /// <summary>Grava o pedido e seus itens (N:N Pedido x Produto) em transação.</summary>
        public int Inserir(PedidoCompra pedido)
        {
            if (pedido.Itens.Count == 0) throw new InvalidOperationException("Adicione pelo menos um item ao pedido.");
            pedido.Total = pedido.Itens.Sum(i => i.Subtotal);

            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    using (var cmd = new MySqlCommand(
                        "INSERT INTO pedidos_compra (fornecedor_id, usuario_id, status, total) VALUES (@f, @u, 'ABERTO', @t)", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@f", pedido.FornecedorId);
                        cmd.Parameters.AddWithValue("@u", pedido.UsuarioId);
                        cmd.Parameters.AddWithValue("@t", pedido.Total);
                        cmd.ExecuteNonQuery();
                        pedido.Id = (int)cmd.LastInsertedId;
                    }

                    foreach (var item in pedido.Itens)
                    {
                        using (var cmd = new MySqlCommand(
                            "INSERT INTO itens_pedido_compra (pedido_id, produto_id, quantidade, custo_unitario) VALUES (@pe, @pr, @q, @c)", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@pe", pedido.Id);
                            cmd.Parameters.AddWithValue("@pr", item.ProdutoId);
                            cmd.Parameters.AddWithValue("@q", item.Quantidade);
                            cmd.Parameters.AddWithValue("@c", item.CustoUnitario);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    AuditoriaDAO.Registrar(conn, tx, "INSERIR", "pedidos_compra", pedido.Id, "Total " + pedido.Total.ToString("C2"));
                    tx.Commit();
                    return pedido.Id;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// Recebe o pedido: dá entrada no estoque de todos os itens, atualiza o preço de custo
        /// dos produtos e marca o pedido como RECEBIDO — tudo em uma transação.
        /// </summary>
        public void Receber(int pedidoId)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    string status = ObterStatusComBloqueio(conn, tx, pedidoId);
                    if (status != "ABERTO") throw new InvalidOperationException("Somente pedidos ABERTOS podem ser recebidos. Status atual: " + status);

                    var itens = new List<ItemPedidoCompra>();
                    using (var cmd = new MySqlCommand("SELECT produto_id, quantidade, custo_unitario FROM itens_pedido_compra WHERE pedido_id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", pedidoId);
                        using (var r = cmd.ExecuteReader())
                            while (r.Read())
                                itens.Add(new ItemPedidoCompra
                                {
                                    ProdutoId = r.Inteiro("produto_id"),
                                    Quantidade = r.Inteiro("quantidade"),
                                    CustoUnitario = r.Decimal("custo_unitario")
                                });
                    }

                    foreach (var item in itens)
                    {
                        EstoqueDAO.ObterSaldoComBloqueio(conn, tx, item.ProdutoId);
                        EstoqueDAO.AtualizarSaldo(conn, tx, item.ProdutoId, item.Quantidade);
                        EstoqueDAO.InserirMovimentacao(conn, tx, item.ProdutoId, "ENTRADA", item.Quantidade, "Pedido de compra #" + pedidoId);
                        using (var cmd = new MySqlCommand("UPDATE produtos SET preco_custo = @c WHERE id = @p", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@c", item.CustoUnitario);
                            cmd.Parameters.AddWithValue("@p", item.ProdutoId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    using (var cmd = new MySqlCommand("UPDATE pedidos_compra SET status = 'RECEBIDO', data_recebimento = NOW() WHERE id = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", pedidoId);
                        cmd.ExecuteNonQuery();
                    }

                    AuditoriaDAO.Registrar(conn, tx, "RECEBER", "pedidos_compra", pedidoId, itens.Count + " itens com entrada no estoque");
                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public void Cancelar(int pedidoId)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("UPDATE pedidos_compra SET status = 'CANCELADO' WHERE id = @id AND status = 'ABERTO'", conn))
            {
                cmd.Parameters.AddWithValue("@id", pedidoId);
                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Somente pedidos ABERTOS podem ser cancelados.");
            }
            AuditoriaDAO.Registrar("CANCELAR", "pedidos_compra", pedidoId, null);
        }

        public List<PedidoCompra> Listar(string status = "")
        {
            string sql =
                "SELECT pc.*, f.razao_social, u.login FROM pedidos_compra pc " +
                "JOIN fornecedores f ON f.id = pc.fornecedor_id JOIN usuarios u ON u.id = pc.usuario_id " +
                (string.IsNullOrEmpty(status) ? "" : "WHERE pc.status = @s ") +
                "ORDER BY pc.id DESC";
            var lista = new List<PedidoCompra>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (!string.IsNullOrEmpty(status)) cmd.Parameters.AddWithValue("@s", status);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new PedidoCompra
                        {
                            Id = r.Inteiro("id"),
                            FornecedorId = r.Inteiro("fornecedor_id"),
                            FornecedorNome = r.Texto("razao_social"),
                            UsuarioId = r.Inteiro("usuario_id"),
                            UsuarioNome = r.Texto("login"),
                            DataPedido = r.Data("data_pedido"),
                            DataRecebimento = r.DataNula("data_recebimento"),
                            Status = r.Texto("status"),
                            Total = r.Decimal("total")
                        });
            }
            return lista;
        }

        public List<ItemPedidoCompra> ListarItens(int pedidoId)
        {
            const string sql =
                "SELECT i.*, p.nome FROM itens_pedido_compra i JOIN produtos p ON p.id = i.produto_id WHERE i.pedido_id = @id ORDER BY p.nome";
            var lista = new List<ItemPedidoCompra>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", pedidoId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new ItemPedidoCompra
                        {
                            ProdutoId = r.Inteiro("produto_id"),
                            ProdutoNome = r.Texto("nome"),
                            Quantidade = r.Inteiro("quantidade"),
                            CustoUnitario = r.Decimal("custo_unitario")
                        });
            }
            return lista;
        }

        private static string ObterStatusComBloqueio(MySqlConnection conn, MySqlTransaction tx, int pedidoId)
        {
            using (var cmd = new MySqlCommand("SELECT status FROM pedidos_compra WHERE id = @id FOR UPDATE", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", pedidoId);
                object v = cmd.ExecuteScalar();
                if (v == null) throw new InvalidOperationException("Pedido não encontrado.");
                return v.ToString();
            }
        }
    }
}

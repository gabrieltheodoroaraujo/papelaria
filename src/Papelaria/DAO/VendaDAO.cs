using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.DAO
{
    public class VendaDAO
    {
        /// <summary>
        /// Registra a venda inteira em UMA transação:
        /// 1) trava e confere o estoque de cada item; 2) grava a venda; 3) grava os itens;
        /// 4) dá baixa automática no estoque; 5) registra a movimentação de saída.
        /// Se qualquer passo falhar, tudo é desfeito (rollback).
        /// </summary>
        public int Registrar(Venda venda)
        {
            if (venda.Itens.Count == 0) throw new InvalidOperationException("Adicione pelo menos um produto à venda.");
            venda.CalcularTotais();

            using (var conn = ConexaoBD.ObterConexao())
            using (var tx = conn.BeginTransaction())
            {
                try
                {
                    // 1) conferência de estoque com bloqueio das linhas
                    foreach (var item in venda.Itens)
                    {
                        int saldo = EstoqueDAO.ObterSaldoComBloqueio(conn, tx, item.ProdutoId);
                        if (item.Quantidade > saldo)
                            throw new InvalidOperationException(
                                $"Estoque insuficiente para \"{item.ProdutoNome}\". Disponível: {saldo}, solicitado: {item.Quantidade}.");
                    }

                    // 2) cabeçalho da venda
                    const string sqlVenda =
                        "INSERT INTO vendas (cliente_id, usuario_id, subtotal, desconto, total, forma_pagamento) " +
                        "VALUES (@cli, @usu, @sub, @desc, @total, @forma)";
                    using (var cmd = new MySqlCommand(sqlVenda, conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@cli", (object)venda.ClienteId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@usu", venda.UsuarioId);
                        cmd.Parameters.AddWithValue("@sub", venda.Subtotal);
                        cmd.Parameters.AddWithValue("@desc", venda.Desconto);
                        cmd.Parameters.AddWithValue("@total", venda.Total);
                        cmd.Parameters.AddWithValue("@forma", venda.FormaPagamento);
                        cmd.ExecuteNonQuery();
                        venda.Id = (int)cmd.LastInsertedId;
                    }

                    // 3, 4 e 5) itens + baixa no estoque + movimentação
                    const string sqlItem =
                        "INSERT INTO itens_venda (venda_id, produto_id, quantidade, preco_unitario, desconto, subtotal) " +
                        "VALUES (@venda, @prod, @qtd, @preco, @desc, @sub)";
                    foreach (var item in venda.Itens)
                    {
                        using (var cmd = new MySqlCommand(sqlItem, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@venda", venda.Id);
                            cmd.Parameters.AddWithValue("@prod", item.ProdutoId);
                            cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                            cmd.Parameters.AddWithValue("@preco", item.PrecoUnitario);
                            cmd.Parameters.AddWithValue("@desc", item.Desconto);
                            cmd.Parameters.AddWithValue("@sub", item.Subtotal);
                            cmd.ExecuteNonQuery();
                        }
                        EstoqueDAO.AtualizarSaldo(conn, tx, item.ProdutoId, -item.Quantidade);
                        EstoqueDAO.InserirMovimentacao(conn, tx, item.ProdutoId, "SAIDA", item.Quantidade, "Venda #" + venda.Id);
                    }

                    AuditoriaDAO.Registrar(conn, tx, "VENDA", "vendas", venda.Id, "Total " + venda.Total.ToString("C2"));
                    tx.Commit();
                    return venda.Id;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        /// <summary>Histórico de vendas por período e cliente.</summary>
        public List<Venda> Listar(DateTime de, DateTime ate, string cliente = "")
        {
            const string sql =
                "SELECT v.*, COALESCE(c.nome, 'Consumidor não identificado') AS cliente_nome, u.login AS usuario_nome " +
                "FROM vendas v LEFT JOIN clientes c ON c.id = v.cliente_id JOIN usuarios u ON u.id = v.usuario_id " +
                "WHERE v.data_venda >= @de AND v.data_venda < @ate " +
                "AND COALESCE(c.nome, 'Consumidor não identificado') LIKE @cli " +
                "ORDER BY v.data_venda DESC";
            var lista = new List<Venda>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@de", de.Date);
                cmd.Parameters.AddWithValue("@ate", ate.Date.AddDays(1));
                cmd.Parameters.AddWithValue("@cli", "%" + cliente + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new Venda
                        {
                            Id = r.Inteiro("id"),
                            ClienteId = r.InteiroNulo("cliente_id"),
                            ClienteNome = r.Texto("cliente_nome"),
                            UsuarioId = r.Inteiro("usuario_id"),
                            UsuarioNome = r.Texto("usuario_nome"),
                            DataVenda = r.Data("data_venda"),
                            Subtotal = r.Decimal("subtotal"),
                            Desconto = r.Decimal("desconto"),
                            Total = r.Decimal("total"),
                            FormaPagamento = r.Texto("forma_pagamento")
                        });
            }
            return lista;
        }

        public List<ItemVenda> ListarItens(int vendaId)
        {
            const string sql =
                "SELECT i.*, p.codigo, p.nome FROM itens_venda i JOIN produtos p ON p.id = i.produto_id " +
                "WHERE i.venda_id = @id ORDER BY p.nome";
            var lista = new List<ItemVenda>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", vendaId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new ItemVenda
                        {
                            ProdutoId = r.Inteiro("produto_id"),
                            ProdutoCodigo = r.Texto("codigo"),
                            ProdutoNome = r.Texto("nome"),
                            Quantidade = r.Inteiro("quantidade"),
                            PrecoUnitario = r.Decimal("preco_unitario"),
                            Desconto = r.Decimal("desconto"),
                            Subtotal = r.Decimal("subtotal")
                        });
            }
            return lista;
        }

        // ------------------------- Indicadores do Dashboard -------------------------

        public class Indicadores
        {
            public int VendasHoje { get; set; }
            public decimal FaturamentoHoje { get; set; }
            public decimal FaturamentoMes { get; set; }
            public int ProdutosEstoqueBaixo { get; set; }
            public int TotalClientes { get; set; }
            public int TotalProdutos { get; set; }
        }

        public Indicadores ObterIndicadores()
        {
            const string sql =
                "SELECT " +
                " (SELECT COUNT(*) FROM vendas WHERE DATE(data_venda) = CURDATE()) AS vendas_hoje, " +
                " (SELECT COALESCE(SUM(total),0) FROM vendas WHERE DATE(data_venda) = CURDATE()) AS fat_hoje, " +
                " (SELECT COALESCE(SUM(total),0) FROM vendas WHERE YEAR(data_venda) = YEAR(CURDATE()) AND MONTH(data_venda) = MONTH(CURDATE())) AS fat_mes, " +
                " (SELECT COUNT(*) FROM vw_estoque_baixo) AS estoque_baixo, " +
                " (SELECT COUNT(*) FROM clientes) AS clientes, " +
                " (SELECT COUNT(*) FROM produtos WHERE ativo = 1) AS produtos";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            using (var r = cmd.ExecuteReader())
            {
                r.Read();
                return new Indicadores
                {
                    VendasHoje = r.Inteiro("vendas_hoje"),
                    FaturamentoHoje = r.Decimal("fat_hoje"),
                    FaturamentoMes = r.Decimal("fat_mes"),
                    ProdutosEstoqueBaixo = r.Inteiro("estoque_baixo"),
                    TotalClientes = r.Inteiro("clientes"),
                    TotalProdutos = r.Inteiro("produtos")
                };
            }
        }

        /// <summary>Faturamento dos últimos 7 dias (inclui dias sem venda com valor zero).</summary>
        public List<KeyValuePair<string, decimal>> FaturamentoUltimos7Dias()
        {
            const string sql =
                "SELECT DATE(data_venda) AS dia, SUM(total) AS total FROM vendas " +
                "WHERE data_venda >= CURDATE() - INTERVAL 6 DAY GROUP BY DATE(data_venda)";
            var porDia = new Dictionary<DateTime, decimal>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) porDia[r.Data("dia").Date] = r.Decimal("total");

            var resultado = new List<KeyValuePair<string, decimal>>();
            for (int i = 6; i >= 0; i--)
            {
                DateTime d = DateTime.Today.AddDays(-i);
                resultado.Add(new KeyValuePair<string, decimal>(d.ToString("dd/MM"), porDia.TryGetValue(d, out var v) ? v : 0m));
            }
            return resultado;
        }
    }
}

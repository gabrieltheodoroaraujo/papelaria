using System.Data;
using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Util;

namespace Papelaria.DAO
{
    /// <summary>Registra as operações realizadas no sistema (diferencial: auditoria).</summary>
    public static class AuditoriaDAO
    {
        private const string SQL_INSERIR =
            "INSERT INTO auditoria (usuario_id, acao, tabela, registro_id, detalhes) " +
            "VALUES (@usuario, @acao, @tabela, @registro, @detalhes)";

        /// <summary>Registra dentro de uma transação já aberta (ex.: venda).</summary>
        public static void Registrar(MySqlConnection conn, MySqlTransaction tx, string acao, string tabela, int? registroId, string detalhes)
        {
            using (var cmd = new MySqlCommand(SQL_INSERIR, conn, tx))
            {
                cmd.Parameters.AddWithValue("@usuario", (object)Sessao.UsuarioId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@acao", acao);
                cmd.Parameters.AddWithValue("@tabela", tabela);
                cmd.Parameters.AddWithValue("@registro", (object)registroId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@detalhes", Truncar(detalhes, 255));
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Registra em conexão própria. Falhas de auditoria não interrompem a operação principal.</summary>
        public static void Registrar(string acao, string tabela, int? registroId, string detalhes)
        {
            try
            {
                using (var conn = ConexaoBD.ObterConexao())
                    Registrar(conn, null, acao, tabela, registroId, detalhes);
            }
            catch
            {
                // auditoria não deve impedir o uso do sistema
            }
        }

        public static DataTable Listar(DateTime de, DateTime ate)
        {
            const string sql =
                "SELECT a.data_hora AS 'Data/Hora', COALESCE(u.login, '-') AS 'Usuário', a.acao AS 'Ação', " +
                "a.tabela AS 'Tabela', a.registro_id AS 'Registro', a.detalhes AS 'Detalhes' " +
                "FROM auditoria a LEFT JOIN usuarios u ON u.id = a.usuario_id " +
                "WHERE a.data_hora >= @de AND a.data_hora < @ate ORDER BY a.id DESC";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@de", de.Date);
                cmd.Parameters.AddWithValue("@ate", ate.Date.AddDays(1));
                var dt = new DataTable();
                using (var da = new MySqlDataAdapter(cmd)) da.Fill(dt);
                return dt;
            }
        }

        private static string Truncar(string s, int max) =>
            s == null ? null : (s.Length > max ? s.Substring(0, max) : s);
    }
}

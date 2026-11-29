using MySql.Data.MySqlClient;

namespace Papelaria.Conexao
{
    /// <summary>
    /// Classe de conexão: centraliza a string de conexão e a abertura de conexões com o MySQL.
    /// AJUSTE usuário/senha conforme o seu MySQL local.
    /// </summary>
    public static class ConexaoBD
    {
        public static string StringConexao { get; set; } =
            "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=root;Charset=utf8mb4;";

        /// <summary>Cria e abre uma nova conexão. Use sempre dentro de um bloco using.</summary>
        public static MySqlConnection ObterConexao()
        {
            var conexao = new MySqlConnection(StringConexao);
            conexao.Open();
            return conexao;
        }

        /// <summary>Testa se é possível conectar ao banco.</summary>
        public static bool TestarConexao(out string erro)
        {
            try
            {
                using (ObterConexao()) { }
                erro = null;
                return true;
            }
            catch (Exception ex)
            {
                erro = ex.Message;
                return false;
            }
        }
    }
}

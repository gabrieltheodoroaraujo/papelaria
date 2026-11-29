using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class ClienteDAO
    {
        /// <summary>Pesquisa por nome, CPF ou e-mail.</summary>
        public List<Cliente> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM clientes WHERE nome LIKE @f OR cpf LIKE @fn OR email LIKE @f ORDER BY nome";
            var lista = new List<Cliente>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                string numeros = Util.Validacao.SomenteNumeros(filtro);
                cmd.Parameters.AddWithValue("@fn", numeros.Length > 0 ? "%" + numeros + "%" : "%" + filtro + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new Cliente
                        {
                            Id = r.Inteiro("id"),
                            Nome = r.Texto("nome"),
                            Cpf = r.Texto("cpf"),
                            Email = r.Texto("email"),
                            Telefone = r.Texto("telefone"),
                            Endereco = r.Texto("endereco")
                        });
            }
            return lista;
        }

        public void Inserir(Cliente c)
        {
            const string sql = "INSERT INTO clientes (nome, cpf, email, telefone, endereco) VALUES (@nome, @cpf, @email, @tel, @end)";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                Parametros(cmd, c);
                cmd.ExecuteNonQuery();
                c.Id = (int)cmd.LastInsertedId;
            }
            AuditoriaDAO.Registrar("INSERIR", "clientes", c.Id, c.Nome);
        }

        public void Atualizar(Cliente c)
        {
            const string sql = "UPDATE clientes SET nome = @nome, cpf = @cpf, email = @email, telefone = @tel, endereco = @end WHERE id = @id";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                Parametros(cmd, c);
                cmd.Parameters.AddWithValue("@id", c.Id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "clientes", c.Id, c.Nome);
        }

        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM clientes WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("EXCLUIR", "clientes", id, null);
        }

        private static void Parametros(MySqlCommand cmd, Cliente c)
        {
            cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
            cmd.Parameters.AddWithValue("@cpf", c.Cpf);
            cmd.Parameters.AddWithValue("@email", DbExtensoes.Nulo(c.Email));
            cmd.Parameters.AddWithValue("@tel", DbExtensoes.Nulo(c.Telefone));
            cmd.Parameters.AddWithValue("@end", DbExtensoes.Nulo(c.Endereco));
        }
    }
}

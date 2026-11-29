using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;

namespace Papelaria.DAO
{
    public class CategoriaDAO
    {
        public List<Categoria> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM categorias WHERE nome LIKE @f ORDER BY nome";
            var lista = new List<Categoria>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        lista.Add(new Categoria { Id = r.Inteiro("id"), Nome = r.Texto("nome"), Descricao = r.Texto("descricao") });
            }
            return lista;
        }

        public void Inserir(Categoria c)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("INSERT INTO categorias (nome, descricao) VALUES (@nome, @desc)", conn))
            {
                cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
                cmd.Parameters.AddWithValue("@desc", DbExtensoes.Nulo(c.Descricao));
                cmd.ExecuteNonQuery();
                c.Id = (int)cmd.LastInsertedId;
            }
            AuditoriaDAO.Registrar("INSERIR", "categorias", c.Id, c.Nome);
        }

        public void Atualizar(Categoria c)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("UPDATE categorias SET nome = @nome, descricao = @desc WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@nome", c.Nome.Trim());
                cmd.Parameters.AddWithValue("@desc", DbExtensoes.Nulo(c.Descricao));
                cmd.Parameters.AddWithValue("@id", c.Id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "categorias", c.Id, c.Nome);
        }

        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM categorias WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("EXCLUIR", "categorias", id, null);
        }
    }
}

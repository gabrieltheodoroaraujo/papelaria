using MySql.Data.MySqlClient;
using Papelaria.Conexao;
using Papelaria.Models;
using Papelaria.Util;

namespace Papelaria.DAO
{
    public class UsuarioDAO
    {
        /// <summary>Retorna o usuário se login/senha conferirem e ele estiver ativo; senão null.</summary>
        public Usuario Autenticar(string login, string senha)
        {
            const string sql = "SELECT * FROM usuarios WHERE login = @login AND senha_hash = @senha AND ativo = 1";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@login", login.Trim());
                cmd.Parameters.AddWithValue("@senha", Seguranca.Sha256(senha));
                using (var r = cmd.ExecuteReader())
                    return r.Read() ? Mapear(r) : null;
            }
        }

        public List<Usuario> Listar(string filtro = "")
        {
            const string sql = "SELECT * FROM usuarios WHERE nome LIKE @f OR login LIKE @f ORDER BY nome";
            var lista = new List<Usuario>();
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@f", "%" + filtro + "%");
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) lista.Add(Mapear(r));
            }
            return lista;
        }

        public void Inserir(Usuario u, string senha)
        {
            const string sql = "INSERT INTO usuarios (nome, login, senha_hash, perfil, ativo) VALUES (@nome, @login, @senha, @perfil, @ativo)";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@nome", u.Nome.Trim());
                cmd.Parameters.AddWithValue("@login", u.Login.Trim());
                cmd.Parameters.AddWithValue("@senha", Seguranca.Sha256(senha));
                cmd.Parameters.AddWithValue("@perfil", u.Perfil);
                cmd.Parameters.AddWithValue("@ativo", u.Ativo);
                cmd.ExecuteNonQuery();
                u.Id = (int)cmd.LastInsertedId;
            }
            AuditoriaDAO.Registrar("INSERIR", "usuarios", u.Id, "Login: " + u.Login);
        }

        /// <summary>Atualiza o usuário. Se 'novaSenha' vier vazia, mantém a senha atual.</summary>
        public void Atualizar(Usuario u, string novaSenha)
        {
            bool trocarSenha = !string.IsNullOrWhiteSpace(novaSenha);
            string sql = "UPDATE usuarios SET nome = @nome, login = @login, perfil = @perfil, ativo = @ativo" +
                         (trocarSenha ? ", senha_hash = @senha" : "") + " WHERE id = @id";
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@nome", u.Nome.Trim());
                cmd.Parameters.AddWithValue("@login", u.Login.Trim());
                cmd.Parameters.AddWithValue("@perfil", u.Perfil);
                cmd.Parameters.AddWithValue("@ativo", u.Ativo);
                cmd.Parameters.AddWithValue("@id", u.Id);
                if (trocarSenha) cmd.Parameters.AddWithValue("@senha", Seguranca.Sha256(novaSenha));
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("ALTERAR", "usuarios", u.Id, "Login: " + u.Login + (trocarSenha ? " (senha alterada)" : ""));
        }

        public void Excluir(int id)
        {
            using (var conn = ConexaoBD.ObterConexao())
            using (var cmd = new MySqlCommand("DELETE FROM usuarios WHERE id = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            AuditoriaDAO.Registrar("EXCLUIR", "usuarios", id, null);
        }

        private static Usuario Mapear(MySqlDataReader r) => new Usuario
        {
            Id = r.Inteiro("id"),
            Nome = r.Texto("nome"),
            Login = r.Texto("login"),
            Perfil = r.Texto("perfil"),
            Ativo = r.Booleano("ativo"),
            CriadoEm = r.Data("criado_em")
        };
    }
}

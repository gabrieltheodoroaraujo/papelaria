using Papelaria.Models;

namespace Papelaria.Util
{
    /// <summary>Guarda o usuário logado e controla as permissões por perfil.</summary>
    public static class Sessao
    {
        public static Usuario UsuarioLogado { get; set; }

        public static int? UsuarioId => UsuarioLogado?.Id;

        // Módulos do sistema
        public const string VENDAS = "VENDAS";
        public const string RELATORIOS = "RELATORIOS";
        public const string CLIENTES = "CLIENTES";
        public const string PRODUTOS = "PRODUTOS";
        public const string CATEGORIAS = "CATEGORIAS";
        public const string FORNECEDORES = "FORNECEDORES";
        public const string ESTOQUE = "ESTOQUE";
        public const string COMPRAS = "COMPRAS";
        public const string PROMOCOES = "PROMOCOES";
        public const string USUARIOS = "USUARIOS";
        public const string AUDITORIA = "AUDITORIA";

        /// <summary>Controle de permissões por perfil de usuário.</summary>
        public static bool Pode(string modulo)
        {
            if (UsuarioLogado == null) return false;
            switch (UsuarioLogado.Perfil)
            {
                case "ADMIN":
                    return true;
                case "VENDEDOR":
                    return modulo == VENDAS || modulo == RELATORIOS || modulo == CLIENTES;
                case "ESTOQUISTA":
                    return modulo == PRODUTOS || modulo == CATEGORIAS || modulo == FORNECEDORES
                        || modulo == ESTOQUE || modulo == COMPRAS;
                default:
                    return false;
            }
        }
    }
}

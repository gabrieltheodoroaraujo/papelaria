using System.Security.Cryptography;
using System.Text;

namespace Papelaria.Util
{
    public static class Seguranca
    {
        /// <summary>Gera o hash SHA-256 (hexadecimal minúsculo), igual à função SHA2(texto, 256) do MySQL.</summary>
        public static string Sha256(string texto)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(texto ?? ""));
                var sb = new StringBuilder();
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}

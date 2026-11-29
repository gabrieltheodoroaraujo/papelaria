using MySql.Data.MySqlClient;

namespace Papelaria.DAO
{
    /// <summary>Métodos auxiliares para leitura segura de valores (tratando NULL).</summary>
    public static class DbExtensoes
    {
        public static string Texto(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? "" : r.GetValue(i).ToString();
        }

        public static int Inteiro(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? 0 : Convert.ToInt32(r.GetValue(i));
        }

        public static int? InteiroNulo(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? (int?)null : Convert.ToInt32(r.GetValue(i));
        }

        public static decimal Decimal(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? 0m : Convert.ToDecimal(r.GetValue(i));
        }

        public static bool Booleano(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return !r.IsDBNull(i) && Convert.ToBoolean(r.GetValue(i));
        }

        public static DateTime Data(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? DateTime.MinValue : Convert.ToDateTime(r.GetValue(i));
        }

        public static DateTime? DataNula(this MySqlDataReader r, string coluna)
        {
            int i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(i));
        }

        /// <summary>Converte string vazia em NULL para gravação.</summary>
        public static object Nulo(string valor) =>
            string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
    }
}

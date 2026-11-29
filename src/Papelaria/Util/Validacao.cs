using System.Text.RegularExpressions;

namespace Papelaria.Util
{
    /// <summary>Validações de campos usadas pelos formulários.</summary>
    public static class Validacao
    {
        public static string SomenteNumeros(string texto) =>
            new string((texto ?? "").Where(char.IsDigit).ToArray());

        public static bool Preenchido(string texto) => !string.IsNullOrWhiteSpace(texto);

        public static bool EmailValido(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return true; // campo opcional
            return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        /// <summary>Valida CPF pelos dígitos verificadores.</summary>
        public static bool CpfValido(string cpf)
        {
            cpf = SomenteNumeros(cpf);
            if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;

            int[] m1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] m2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

            int soma = 0;
            for (int i = 0; i < 9; i++) soma += (cpf[i] - '0') * m1[i];
            int resto = soma % 11;
            int d1 = resto < 2 ? 0 : 11 - resto;

            soma = 0;
            for (int i = 0; i < 10; i++) soma += (cpf[i] - '0') * m2[i];
            resto = soma % 11;
            int d2 = resto < 2 ? 0 : 11 - resto;

            return cpf[9] - '0' == d1 && cpf[10] - '0' == d2;
        }

        /// <summary>Valida CNPJ pelos dígitos verificadores.</summary>
        public static bool CnpjValido(string cnpj)
        {
            cnpj = SomenteNumeros(cnpj);
            if (cnpj.Length != 14 || cnpj.Distinct().Count() == 1) return false;

            int[] m1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] m2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

            int soma = 0;
            for (int i = 0; i < 12; i++) soma += (cnpj[i] - '0') * m1[i];
            int resto = soma % 11;
            int d1 = resto < 2 ? 0 : 11 - resto;

            soma = 0;
            for (int i = 0; i < 13; i++) soma += (cnpj[i] - '0') * m2[i];
            resto = soma % 11;
            int d2 = resto < 2 ? 0 : 11 - resto;

            return cnpj[12] - '0' == d1 && cnpj[13] - '0' == d2;
        }
    }
}

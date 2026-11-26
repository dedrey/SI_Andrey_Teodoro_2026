namespace SI_Andrey_Teodoro_2026.Helpers;

public static class ChaveNfeHelper
{
    public static bool Validar(string? chave)
    {
        if (chave == null || chave.Length != 44 || !chave.All(char.IsDigit)) return false;
        return CalcularDigito(chave[..43]) == chave[43] - '0';
    }

    public static int CalcularDigito(string chave43)
    {
        int soma = 0, peso = 2;
        for (int i = chave43.Length - 1; i >= 0; i--)
        {
            soma += (chave43[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    private static readonly Dictionary<string, string> CodigosUf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["RO"] = "11", ["AC"] = "12", ["AM"] = "13", ["RR"] = "14", ["PA"] = "15", ["AP"] = "16", ["TO"] = "17",
        ["MA"] = "21", ["PI"] = "22", ["CE"] = "23", ["RN"] = "24", ["PB"] = "25", ["PE"] = "26", ["AL"] = "27",
        ["SE"] = "28", ["BA"] = "29", ["MG"] = "31", ["ES"] = "32", ["RJ"] = "33", ["SP"] = "35", ["PR"] = "41",
        ["SC"] = "42", ["RS"] = "43", ["MS"] = "50", ["MT"] = "51", ["GO"] = "52", ["DF"] = "53"
    };

    public static string Gerar(string? ufEmitente, DateTime emissao, string? cnpjEmitente, short serie, int numero)
    {
        var cUf = ufEmitente != null && CodigosUf.TryGetValue(ufEmitente.Trim(), out var codigo) ? codigo : "00";
        var cnpj = DocumentoHelper.SomenteDigitos(cnpjEmitente).PadLeft(14, '0');
        if (cnpj.Length > 14) cnpj = cnpj[^14..];
        var codigoNumerico = Random.Shared.Next(10000000, 100000000).ToString();
        var chave43 = $"{cUf}{emissao:yyMM}{cnpj}55{serie:D3}{numero:D9}1{codigoNumerico}";
        return chave43 + CalcularDigito(chave43);
    }

    public static string Formatar(string? chave)
    {
        var digitos = DocumentoHelper.SomenteDigitos(chave);
        return string.Join(" ", Enumerable.Range(0, (digitos.Length + 3) / 4)
            .Select(i => digitos.Substring(i * 4, Math.Min(4, digitos.Length - i * 4))));
    }
}

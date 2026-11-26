using SI_Andrey_Teodoro_2026.DTOs;

namespace SI_Andrey_Teodoro_2026.Helpers;

public static class NfeHelper
{
    public const string NaturezaVenda = "VENDA DE MERCADORIA";
    public const string NaturezaDevolucaoVenda = "DEVOLUÇÃO DE VENDA";
    public const int TamanhoMinimoMotivo = 15;

    public static string CfopVenda(string? ufEmitente, string? ufCliente, bool estrangeiro) =>
        Cfop("5102", "6102", "7102", ufEmitente, ufCliente, estrangeiro);

    public static string CfopDevolucaoVenda(string? ufEmitente, string? ufCliente, bool estrangeiro) =>
        Cfop("1202", "2202", "3202", ufEmitente, ufCliente, estrangeiro);

    private static string Cfop(string mesmaUf, string outraUf, string exterior, string? ufEmitente, string? ufCliente, bool estrangeiro)
    {
        if (estrangeiro) return exterior;
        if (string.IsNullOrWhiteSpace(ufCliente) || string.IsNullOrWhiteSpace(ufEmitente)) return mesmaUf;
        return string.Equals(ufEmitente.Trim(), ufCliente.Trim(), StringComparison.OrdinalIgnoreCase) ? mesmaUf : outraUf;
    }

    public static decimal[] RatearTotalVenda(decimal valorTotal, IReadOnlyList<VendaItemParaNfeDto> itens)
    {
        if (itens.Count == 0) return Array.Empty<decimal>();
        var sobra = ValorHelper.IndiceMaiorTamanho(itens.Select(i => (i.TamanhoOrdem, i.ValorTotal, i.VendaItemId)).ToList());
        return ValorHelper.Ratear(valorTotal, itens.Select(i => i.ValorTotal).ToList(), sobra);
    }

    public static decimal[] ValoresDevolucao(DevolucaoVendaDto dto)
    {
        var itens = dto.Itens;
        var valores = itens.Select(i => ValorHelper.Moeda(i.QuantidadeDevolver * i.ValorUnitarioDevolucao)).ToArray();
        var comQuantidade = Enumerable.Range(0, itens.Count).Where(n => itens[n].QuantidadeDevolver > 0).ToList();
        if (comQuantidade.Count == 0 || !itens.All(i => i.QuantidadeDevolver == i.Saldo)) return valores;

        var diferenca = dto.ValorTotalVenda - dto.ValorDevolvidoAnterior - valores.Sum();
        if (diferenca == 0) return valores;
        var indice = comQuantidade[ValorHelper.IndiceMaiorTamanho(comQuantidade
            .Select(n => (itens[n].TamanhoOrdem, valores[n], itens[n].VendaItemId)).ToList())];
        valores[indice] += diferenca;
        return valores;
    }
}

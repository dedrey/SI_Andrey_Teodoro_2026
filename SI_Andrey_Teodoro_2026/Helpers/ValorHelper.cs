namespace SI_Andrey_Teodoro_2026.Helpers;

public static class ValorHelper
{
    public static decimal Unit(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
    public static decimal Moeda(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
    public static decimal Perc(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static decimal BrutoLinha(int quantidade, decimal valorUnitario) => Moeda(quantidade * valorUnitario);
    public static decimal DescontoLinha(int quantidade, decimal descontoUnitario) => Moeda(quantidade * Unit(descontoUnitario));

    public static decimal DescontoPorPercentual(decimal valorUnitario, decimal percentual) => Unit(valorUnitario * percentual / 100);
    public static decimal DescontoLinhaPorPercentual(int quantidade, decimal valorUnitario, decimal percentual) =>
        Moeda(quantidade * valorUnitario * percentual / 100);
    public static decimal DescontoUnitarioPorLinha(decimal descontoLinha, int quantidade, decimal valorUnitario, decimal percentual) =>
        quantidade > 0 ? Unit(descontoLinha / quantidade) : DescontoPorPercentual(valorUnitario, percentual);
    public static decimal PercentualPorDesconto(decimal valorUnitario, decimal descontoUnitario) =>
        valorUnitario > 0 ? Perc(descontoUnitario / valorUnitario * 100) : 0;

    public static int IndiceMaiorTamanho(IReadOnlyList<(int Ordem, decimal Valor, int Id)> linhas) =>
        linhas.Select((l, n) => (l, n))
            .OrderByDescending(x => x.l.Ordem)
            .ThenByDescending(x => x.l.Valor)
            .ThenByDescending(x => x.l.Id)
            .First().n;

    public static decimal[] Ratear(decimal total, IReadOnlyList<decimal> pesos, int indiceSobra)
    {
        var soma = pesos.Sum();
        var partes = pesos.Select(p => soma > 0 ? Moeda(total * p / soma) : 0m).ToArray();
        if (partes.Length > 0) partes[indiceSobra] += total - partes.Sum();
        return partes;
    }
}

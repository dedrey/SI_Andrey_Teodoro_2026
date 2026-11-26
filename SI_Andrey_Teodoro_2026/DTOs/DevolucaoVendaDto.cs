namespace SI_Andrey_Teodoro_2026.DTOs;

public class DevolucaoVendaDto
{
    public int VendaId { get; set; }
    public int NfeId { get; set; }
    public int NumeroNfe { get; set; }
    public short SerieNfe { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public decimal ValorTotalVenda { get; set; }
    public decimal ValorDevolvidoAnterior { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public List<DevolucaoItemDto> Itens { get; set; } = new();
}

public class DevolucaoItemDto
{
    public int VendaItemId { get; set; }
    public int ProdutoVariacaoId { get; set; }
    public string NomeProduto { get; set; } = string.Empty;
    public string Cor { get; set; } = string.Empty;
    public string Tamanho { get; set; } = string.Empty;
    public int TamanhoOrdem { get; set; }
    public int UnidadeMedidaId { get; set; }
    public string? SiglaUnidade { get; set; }
    public int QuantidadeVendida { get; set; }
    public int QuantidadeDevolvida { get; set; }
    public int Saldo => QuantidadeVendida - QuantidadeDevolvida;
    public int QuantidadeDevolver { get; set; }
    public decimal ValorUnitarioDevolucao { get; set; }
}

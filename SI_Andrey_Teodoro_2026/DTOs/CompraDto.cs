namespace SI_Andrey_Teodoro_2026.DTOs;

public class CompraDto
{
    public int Id { get; set; }
    public int IdOriginal { get; set; }

    public int? FornecedorId { get; set; }
    public string NomeFornecedor { get; set; } = string.Empty;

    public int? TransportadoraId { get; set; }
    public string NomeTransportadora { get; set; } = string.Empty;

    public string ModeloNf { get; set; } = string.Empty;
    public int? SerieNf { get; set; }
    public string? NumeroNf { get; set; }
    public string? ChaveAcesso { get; set; }
    public DateTime? DataEmissao { get; set; }
    public DateTime? DataChegada { get; set; }

    public int? CondicaoPagamentoId { get; set; }
    public string NomeCondicaoPagamento { get; set; } = string.Empty;

    public decimal ValorSubtotal { get; set; }
    public decimal ValorFrete { get; set; }
    public decimal ValorSeguro { get; set; }
    public decimal ValorOutrosAcrescimos { get; set; }
    public decimal ValorDesconto { get; set; }
    public decimal ValorTotal { get; set; }

    public string StatusCompra { get; set; } = "LANCADO";
    public string? MotivoCancelamento { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime? AtualizadoEm { get; set; }

    public List<CompraItemDto> Itens { get; set; } = new();
}

public class CompraXmlDto
{
    public string ChaveAcesso { get; set; } = string.Empty;
    public string ModeloNf { get; set; } = string.Empty;
    public int SerieNf { get; set; }
    public string NumeroNf { get; set; } = string.Empty;
    public DateTime DataEmissao { get; set; }
    public string CnpjEmitente { get; set; } = string.Empty;
    public string NomeEmitente { get; set; } = string.Empty;
    public string? CnpjTransportadora { get; set; }
    public string? NomeTransportadora { get; set; }
    public decimal ValorFrete { get; set; }
    public decimal ValorSeguro { get; set; }
    public decimal ValorOutros { get; set; }
    public decimal ValorTotalNota { get; set; }
    public int? FornecedorId { get; set; }
    public int? TransportadoraId { get; set; }
}

public class CompraParcelaDto
{
    public int Numero { get; set; }
    public DateTime? DataVencimento { get; set; }
    public decimal Valor { get; set; }
}

public class CompraItemDto
{
    public const int QuantidadeMaxima = 999_999;

    public int Id { get; set; }
    public int CompraId { get; set; }
    public int ProdutoVariacaoId { get; set; }
    public int Quantidade { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal DescontoUnitario { get; set; }
    public decimal ValorDesconto { get; set; }
    public decimal DescontoPercentual { get; set; }
    public bool DescontoOrigemPercentual { get; set; }
    public decimal ValorTotal => Helpers.ValorHelper.BrutoLinha(Quantidade, ValorUnitario) - ValorDesconto;

    public decimal CustoUnitarioEfetivo { get; set; }

    public int ProdutoId { get; set; }
    public string NomeProduto { get; set; } = string.Empty;
    public string Cor { get; set; } = string.Empty;
    public string Tamanho { get; set; } = string.Empty;
    public bool Removido { get; set; } = false;
}
using System.Data;
using Dapper;
using SI_Andrey_Teodoro_2026.Data;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Models;
using SI_Andrey_Teodoro_2026.Repositories.Interfaces;

namespace SI_Andrey_Teodoro_2026.Repositories;

public class VendaRepository : BaseRepository, IVendaRepository
{
    public VendaRepository(DbConnectionFactory factory) : base(factory) { }

    protected override string Tabela => "vendas";

    public async Task<PaginacaoDto<VendaListDto>> ObterTodosAsync(FiltroConsultaDto filtro)
    {
        using var conn = _factory.CreateConnection();
        var where = new List<string>();

        if (!string.IsNullOrWhiteSpace(filtro.Busca))
            where.Add(@"(c.nome_razaosocial LIKE @Busca OR CAST(v.id AS CHAR) = @BuscaExata)");

        where.Add(filtro.StatusFiltro switch
        {
            "ABERTA" => "v.status_venda = 'ABERTA'",
            "FINALIZADA" => "v.status_venda = 'FINALIZADA'",
            "CANCELADA" => "v.status_venda = 'CANCELADA'",
            _ => "1=1"
        });

        var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
        var orderBy = filtro.OrdenarPor switch
        {
            "id" => "v.id",
            "total" => "v.valor_total DESC",
            _ => "v.criado_em DESC"
        };

        var sqlCount = $@"SELECT COUNT(*) FROM vendas v
                          LEFT JOIN clientes c ON c.id = v.cliente_id
                          {whereClause}";

        var sqlData = $@"SELECT v.id,
                                COALESCE(c.nome_razaosocial, 'Sem cliente') AS NomeCliente,
                                cp.condicao_pagamento          AS NomeCondicao,
                                COUNT(vi.id)                   AS TotalItens,
                                v.valor_subtotal               AS ValorSubtotal,
                                v.valor_desconto               AS ValorDesconto,
                                v.valor_total                  AS ValorTotal,
                                COALESCE(cp.desconto_percentual,   0) AS DescontoPercentual,
                                COALESCE(cp.acrescimo_percentual,  0) AS AcrescimoPercentual,
                                COALESCE(cp.taxa_juros_percentual, 0) AS TaxaJurosPercentual,
                                COALESCE(cp.numero_parcelas,       1) AS NumeroParcelas,
                                v.status_venda                 AS StatusVenda,
                                v.motivo_cancelamento          AS MotivoCancelamento,
                                v.nfe_id                       AS NfeId,
                                nv.status_nfe                  AS StatusNfe,
                                COALESCE(SUM(vi.quantidade), 0) AS QuantidadeVendida,
                                (SELECT COALESCE(SUM(np.quantidade), 0)
                                   FROM nfes_produtos np
                                   INNER JOIN nfes nd ON nd.id = np.nfe_id
                                   INNER JOIN vendas_itens vd ON vd.id = np.venda_item_id
                                   WHERE vd.venda_id = v.id
                                     AND nd.finalidade = 'DEVOLUCAO'
                                     AND nd.status_nfe <> 'CANCELADA') AS QuantidadeDevolvida,
                                v.criado_em                    AS CriadoEm
                         FROM vendas v
                         LEFT JOIN clientes             c  ON c.id  = v.cliente_id
                         LEFT JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
                         LEFT JOIN vendas_itens         vi ON vi.venda_id = v.id
                         LEFT JOIN nfes                 nv ON nv.id = v.nfe_id
                         {whereClause}
                         GROUP BY v.id, c.nome_razaosocial, cp.condicao_pagamento,
                                  v.valor_subtotal, v.valor_desconto, v.valor_total,
                                  cp.desconto_percentual, cp.acrescimo_percentual,
                                  cp.taxa_juros_percentual, cp.numero_parcelas,
                                  v.status_venda, v.motivo_cancelamento, v.criado_em,
                                  v.nfe_id, nv.status_nfe
                         ORDER BY {orderBy}
                         LIMIT @Limit OFFSET @Offset";

        var param = new
        {
            Busca = $"%{filtro.Busca}%",
            BuscaExata = filtro.Busca,
            Limit = filtro.TamanhoPagina,
            Offset = (filtro.Pagina - 1) * filtro.TamanhoPagina
        };

        var total = await conn.ExecuteScalarAsync<int>(sqlCount, param);
        var itens = await conn.QueryAsync<VendaListDto>(sqlData, param);
        return new PaginacaoDto<VendaListDto>
        {
            Itens = itens.ToList(),
            TotalItens = total,
            Pagina = filtro.Pagina,
            TamanhoPagina = filtro.TamanhoPagina
        };
    }

    public async Task<Venda?> ObterPorIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Venda>(
            @"SELECT v.id,
                     v.cliente_id            AS ClienteId,
                     COALESCE(c.nome_razaosocial, '') AS NomeCliente,
                     v.condicao_pagamento_id AS CondicaoPagamentoId,
                     cp.condicao_pagamento   AS NomeCondicao,
                     v.movimentacao_id       AS MovimentacaoId,
                     v.nfe_id                AS NfeId,
                     nv.status_nfe           AS StatusNfe,
                     (SELECT COALESCE(SUM(vq.quantidade), 0) FROM vendas_itens vq WHERE vq.venda_id = v.id) AS QuantidadeVendida,
                     (SELECT COALESCE(SUM(np.quantidade), 0)
                      FROM nfes_produtos np
                      INNER JOIN nfes nd ON nd.id = np.nfe_id
                      INNER JOIN vendas_itens vd ON vd.id = np.venda_item_id
                      WHERE vd.venda_id = v.id
                        AND nd.finalidade = 'DEVOLUCAO'
                        AND nd.status_nfe <> 'CANCELADA') AS QuantidadeDevolvida,
                     v.valor_subtotal        AS ValorSubtotal,
                     v.desconto_percentual_aplicado AS DescontoPercentualAplicado,
                     v.valor_desconto        AS ValorDesconto,
                     v.valor_total           AS ValorTotal,
                     v.status_venda          AS StatusVenda,
                     v.criado_em             AS CriadoEm,
                     v.atualizado_em         AS AtualizadoEm
              FROM vendas v
              LEFT JOIN clientes            c  ON c.id  = v.cliente_id
              LEFT JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
              LEFT JOIN nfes                nv ON nv.id = v.nfe_id
              WHERE v.id = @id", new { id });
    }

    public async Task<string?> TravarEObterStatusNfeAsync(int vendaId, IDbTransaction tx)
    {
        return await tx.Connection!.ExecuteScalarAsync<string?>(
            @"SELECT (SELECT n.status_nfe FROM nfes n WHERE n.id = v.nfe_id)
              FROM vendas v
              WHERE v.id = @vendaId
              FOR UPDATE", new { vendaId }, tx);
    }

    public async Task<List<VendaItemListDto>> ObterItensPorVendaAsync(int vendaId)
    {
        using var conn = _factory.CreateConnection();
        var result = await conn.QueryAsync<VendaItemListDto>(
            @"SELECT vi.id,
                     vi.venda_id             AS VendaId,
                     vi.produto_variacao_id  AS ProdutoVariacaoId,
                     pv.produto_id           AS ProdutoId,
                     p.produto               AS NomeProduto,
                     pv.cor                  AS Cor,
                     pv.tamanho              AS Tamanho,
                     vi.quantidade,
                     vi.valor_unitario       AS ValorUnitario,
                     vi.valor_desconto       AS ValorDesconto,
                     vi.valor_total          AS ValorTotal
              FROM vendas_itens vi
              INNER JOIN produto_variacoes pv ON pv.id = vi.produto_variacao_id
              INNER JOIN produtos          p  ON p.id  = pv.produto_id
              WHERE vi.venda_id = @vendaId
              ORDER BY p.produto, pv.cor, pv.tamanho", new { vendaId });
        return result.ToList();
    }

    public async Task<int> InserirAsync(VendaDto dto)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO vendas (cliente_id, condicao_pagamento_id,
                                  valor_subtotal, desconto_percentual_aplicado, valor_desconto, valor_total, status_venda)
              VALUES (@ClienteId, @CondicaoPagamentoId,
                      @ValorSubtotal, @DescontoPercentualAplicado, @ValorDesconto, @ValorTotal, 'ABERTA');
              SELECT LAST_INSERT_ID();",
            new
            {
                dto.ClienteId,
                dto.CondicaoPagamentoId,
                dto.ValorSubtotal,
                dto.DescontoPercentualAplicado,
                dto.ValorDesconto,
                dto.ValorTotal
            });
    }

    public async Task AtualizarAsync(VendaDto dto)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"UPDATE vendas
              SET cliente_id            = @ClienteId,
                  condicao_pagamento_id = @CondicaoPagamentoId,
                  valor_subtotal        = @ValorSubtotal,
                  desconto_percentual_aplicado = @DescontoPercentualAplicado,
                  valor_desconto        = @ValorDesconto,
                  valor_total           = @ValorTotal,
                  atualizado_em         = NOW()
              WHERE id = @IdOriginal",
            new
            {
                dto.ClienteId,
                dto.CondicaoPagamentoId,
                dto.ValorSubtotal,
                dto.DescontoPercentualAplicado,
                dto.ValorDesconto,
                dto.ValorTotal,
                dto.IdOriginal
            });
    }

    public async Task InserirItemAsync(VendaItemDto item, int vendaId)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO vendas_itens (venda_id, produto_variacao_id, quantidade,
                                        valor_unitario, valor_desconto, valor_total)
              VALUES (@VendaId, @ProdutoVariacaoId, @Quantidade,
                      @ValorUnitario, @ValorDesconto, @ValorTotalItem)",
            new
            {
                VendaId = vendaId,
                item.ProdutoVariacaoId,
                item.Quantidade,
                item.ValorUnitario,
                item.ValorDesconto,
                ValorTotalItem = item.ValorTotal
            });
    }

    public async Task RemoverItensAsync(int vendaId)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM vendas_itens WHERE venda_id = @vendaId", new { vendaId });
    }

    public async Task AtualizarStatusAsync(int vendaId, string status, IDbTransaction tx,
        int? movimentacaoId = null, string? motivoCancelamento = null)
    {
        await tx.Connection!.ExecuteAsync(
            @"UPDATE vendas
              SET status_venda        = @status,
                  movimentacao_id     = COALESCE(@movimentacaoId, movimentacao_id),
                  motivo_cancelamento = COALESCE(@motivoCancelamento, motivo_cancelamento),
                  atualizado_em       = NOW()
              WHERE id = @vendaId",
            new { vendaId, status, movimentacaoId, motivoCancelamento }, tx);
    }

    public async Task<int> ObterEstoqueAtualAsync(int variacaoId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(quantidade, 0) FROM estoque WHERE produto_variacao_id = @variacaoId",
            new { variacaoId });
    }

    private class CustoVariacaoRow
    {
        public decimal PrecoCusto { get; set; }
        public DateTime? DataUltimaCompra { get; set; }
    }

    public async Task<(decimal PrecoCusto, DateTime? DataUltimaCompra)?> ObterCustoVariacaoAsync(int variacaoId)
    {
        using var conn = _factory.CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync<CustoVariacaoRow>(
            @"SELECT preco_custo AS PrecoCusto, data_ultima_compra AS DataUltimaCompra
              FROM produto_variacoes WHERE id = @variacaoId", new { variacaoId });
        return row == null ? null : (row.PrecoCusto, row.DataUltimaCompra);
    }

    public async Task<int> InserirContaReceberAsync(int clienteId, int vendaId,
        string descricao, DateTime vencimento, decimal valor, IDbTransaction tx, DateTime? dataRecebimento = null)
    {
        var conn = tx.Connection!;
        var jaRecebida = dataRecebimento.HasValue;
        var status = jaRecebida ? "RECEBIDA" : "ABERTA";
        var saldo = jaRecebida ? 0m : valor;

        var contaId = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO contas_receber (cliente_id, venda_id, descricao,
                                          data_vencimento, valor_original, valor_saldo, status)
              VALUES (@clienteId, @vendaId, @descricao,
                      @vencimento, @valor, @saldo, @status);
              SELECT LAST_INSERT_ID();",
            new { clienteId, vendaId, descricao, vencimento, valor, saldo, status }, tx);
        if (jaRecebida)
        {
            await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO contas_receber_baixas
                    (conta_receber_id, data_recebimento, valor_recebido, observacao)
                  VALUES (@contaId, @dataRecebimento, @valor, 'PAGAMENTO INSTANTÂNEO NO ATO DA VENDA');
                  SELECT LAST_INSERT_ID();",
                new { contaId, dataRecebimento = dataRecebimento!.Value.Date, valor }, tx);
        }

        return contaId;
    }
}
using System.Data;
using Dapper;
using SI_Andrey_Teodoro_2026.Data;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Models;
using SI_Andrey_Teodoro_2026.Repositories.Interfaces;

namespace SI_Andrey_Teodoro_2026.Repositories;

public class MovimentacaoEstoqueRepository : BaseRepository, IMovimentacaoEstoqueRepository
{
    public MovimentacaoEstoqueRepository(DbConnectionFactory factory) : base(factory) { }

    protected override string Tabela => "movimentacoes_estoque";

    public async Task<PaginacaoDto<MovimentacaoEstoqueListDto>> ObterTodosAsync(FiltroConsultaDto filtro)
    {
        using var conn = _factory.CreateConnection();
        var where = new List<string>();
        if (!string.IsNullOrWhiteSpace(filtro.Busca))
            where.Add(@"(m.tipo_movimentacao LIKE @Busca
                      OR m.observacao        LIKE @Busca
                      OR CAST(m.id AS CHAR) = @BuscaExata
                      OR CAST(m.compra_id AS CHAR) = @BuscaExata
                      OR CAST(m.venda_id AS CHAR) = @BuscaExata)");
        if (filtro.StatusFiltro is "ENTRADA" or "SAIDA" or "AJUSTE")
            where.Add("m.tipo_movimentacao = @StatusFiltro");
        var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
        var orderBy = filtro.OrdenarPor switch
        {
            "tipo" => "m.tipo_movimentacao",
            "id" => "m.id",
            _ => "m.criado_em DESC"
        };
        var param = new
        {
            Busca = $"%{filtro.Busca}%",
            BuscaExata = filtro.Busca,
            StatusFiltro = filtro.StatusFiltro,
            Limit = filtro.TamanhoPagina,
            Offset = (filtro.Pagina - 1) * filtro.TamanhoPagina
        };
        var total = await conn.ExecuteScalarAsync<int>(
            $@"SELECT COUNT(*) FROM movimentacoes_estoque m
               {whereClause}", param);
        var itens = await conn.QueryAsync<MovimentacaoEstoqueListDto>(
            $@"SELECT m.id,
                      m.tipo_movimentacao  AS TipoMovimentacao,
                      m.observacao,
                      m.compra_id          AS CompraId,
                      m.venda_id           AS VendaId,
                      COUNT(i.id)          AS TotalItens,
                      COALESCE(SUM(CASE WHEN i.sentido = 'S' THEN -i.quantidade ELSE i.quantidade END), 0) AS TotalQuantidade,
                      COALESCE(SUM(i.quantidade * i.valor_unitario), 0) AS ValorTotal,
                      m.criado_em          AS CriadoEm,
                      u.nome               AS NomeCriadoPor
               FROM movimentacoes_estoque m
               LEFT JOIN movimentacoes_estoque_itens i ON i.movimentacao_id = m.id
               LEFT JOIN usuarios     u ON u.id = m.criado_por
               {whereClause}
               GROUP BY m.id, m.tipo_movimentacao, m.observacao, m.compra_id, m.venda_id, m.criado_em, u.nome
               ORDER BY {orderBy} LIMIT @Limit OFFSET @Offset", param);
        return new PaginacaoDto<MovimentacaoEstoqueListDto>
        { Itens = itens.ToList(), TotalItens = total, Pagina = filtro.Pagina, TamanhoPagina = filtro.TamanhoPagina };
    }

    public async Task<MovimentacaoEstoque?> ObterPorIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<MovimentacaoEstoque>(
            @"SELECT m.id,
                     m.tipo_movimentacao AS TipoMovimentacao,
                     m.observacao,
                     m.compra_id         AS CompraId,
                     m.venda_id          AS VendaId,
                     m.criado_em         AS CriadoEm,
                     m.criado_por        AS CriadoPor,
                     u.nome              AS NomeCriadoPor
              FROM movimentacoes_estoque m
              LEFT JOIN usuarios     u ON u.id  = m.criado_por
              WHERE m.id = @id", new { id });
    }

    public async Task<List<MovimentacaoEstoqueItemListDto>> ObterItensPorMovimentacaoAsync(int movimentacaoId)
    {
        using var conn = _factory.CreateConnection();
        var result = await conn.QueryAsync<MovimentacaoEstoqueItemListDto>(
            @"SELECT i.id, i.movimentacao_id AS MovimentacaoId,
                     i.produto_variacao_id AS ProdutoVariacaoId,
                     p.produto AS NomeProduto, pv.cor AS Cor, pv.tamanho AS Tamanho,
                     i.quantidade, i.sentido, i.valor_unitario AS ValorUnitario,
                     (i.quantidade * i.valor_unitario) AS ValorTotal
              FROM movimentacoes_estoque_itens i
              INNER JOIN produto_variacoes pv ON pv.id = i.produto_variacao_id
              INNER JOIN produtos          p  ON p.id  = pv.produto_id
              WHERE i.movimentacao_id = @movimentacaoId
              ORDER BY p.produto, pv.cor, pv.tamanho", new { movimentacaoId });
        return result.ToList();
    }

    public async Task<int> ObterEstoqueAtualAsync(int variacaoId, IDbTransaction? tx = null)
    {
        if (tx != null)
            return await tx.Connection!.ExecuteScalarAsync<int>(
                "SELECT COALESCE(quantidade, 0) FROM estoque WHERE produto_variacao_id = @variacaoId FOR UPDATE",
                new { variacaoId }, tx);

        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(quantidade, 0) FROM estoque WHERE produto_variacao_id = @variacaoId",
            new { variacaoId });
    }

    public async Task<int> InserirAsync(string tipoMovimentacao, string? observacao, int? compraId, IDbTransaction tx,
        int? vendaId = null)
    {
        return await tx.Connection!.ExecuteScalarAsync<int>(
            @"INSERT INTO movimentacoes_estoque (tipo_movimentacao, observacao, compra_id, venda_id)
              VALUES (@tipoMovimentacao, @observacao, @compraId, @vendaId);
              SELECT LAST_INSERT_ID();",
            new { tipoMovimentacao, observacao, compraId, vendaId }, tx);
    }

    public async Task InserirItemAsync(int movimentacaoId, int variacaoId, int quantidade, decimal valorUnitario, IDbTransaction tx,
        string? sentido = null)
    {
        await tx.Connection!.ExecuteAsync(
            @"INSERT INTO movimentacoes_estoque_itens
                (movimentacao_id, produto_variacao_id, quantidade, sentido, valor_unitario)
              VALUES (@movimentacaoId, @variacaoId, @quantidade, @sentido, @valorUnitario)",
            new { movimentacaoId, variacaoId, quantidade, sentido, valorUnitario }, tx);
    }

    public async Task GarantirRegistroEstoqueAsync(int variacaoId, IDbTransaction tx)
    {
        await tx.Connection!.ExecuteAsync(
            "INSERT IGNORE INTO estoque (produto_variacao_id, quantidade) VALUES (@variacaoId, 0)",
            new { variacaoId }, tx);
    }

    public async Task<bool> AtualizarEstoqueAsync(int variacaoId, int delta, IDbTransaction tx)
    {
        var linhas = await tx.Connection!.ExecuteAsync(
            @"UPDATE estoque
              SET quantidade = quantidade + @delta, atualizado_em = NOW()
              WHERE produto_variacao_id = @variacaoId
                AND quantidade >= -@delta",
            new { delta, variacaoId }, tx);
        return linhas > 0;
    }
}
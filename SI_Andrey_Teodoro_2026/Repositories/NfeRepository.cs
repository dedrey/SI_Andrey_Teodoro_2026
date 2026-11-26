using System.Data;
using Dapper;
using SI_Andrey_Teodoro_2026.Data;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Helpers;
using SI_Andrey_Teodoro_2026.Models;
using SI_Andrey_Teodoro_2026.Repositories.Interfaces;

namespace SI_Andrey_Teodoro_2026.Repositories;

public class NfeRepository : BaseRepository, INfeRepository
{
    public NfeRepository(DbConnectionFactory factory) : base(factory) { }

    protected override string Tabela => "nfes";

    public async Task<PaginacaoDto<NfeListDto>> ObterTodosAsync(FiltroConsultaDto filtro)
    {
        using var conn = _factory.CreateConnection();
        var where = new List<string>();
        if (!string.IsNullOrWhiteSpace(filtro.Busca))
            where.Add(@"(c.nome_razaosocial LIKE @Busca
                      OR f.razaosocial LIKE @Busca
                      OR e.nome_razaosocial LIKE @Busca
                      OR n.chave_acesso LIKE @Busca
                      OR CAST(n.numero AS CHAR) = @BuscaExata
                      OR CAST(n.id AS CHAR) = @BuscaExata)");
        where.Add(filtro.StatusFiltro switch
        {
            "emitida" => "n.status_nfe = 'EMITIDA'",
            "cancelada" => "n.status_nfe = 'CANCELADA'",
            _ => "1=1"
        });
        var whereClause = "WHERE " + string.Join(" AND ", where);
        var orderBy = filtro.OrdenarPor switch
        {
            "id" => "n.id",
            "numero" => "n.numero DESC",
            _ => "n.data_emissao DESC"
        };

        var sqlCount = $@"SELECT COUNT(*) FROM nfes n
                          INNER JOIN emitentes e ON e.id = n.emitente_id
                          LEFT JOIN clientes  c ON c.id = n.cliente_id
                          LEFT JOIN fornecedores f ON f.id = n.fornecedor_id
                          {whereClause}";

        var sqlData = $@"SELECT n.id, n.numero, n.serie, n.data_emissao AS DataEmissao,
                                 n.chave_acesso AS ChaveAcesso,
                                 n.tipo_operacao AS TipoOperacao,
                                 n.finalidade AS Finalidade,
                                 n.cfop AS Cfop,
                                 n.nfe_referenciada_id AS NfeReferenciadaId,
                                 r.numero AS NumeroReferenciada,
                                 r.serie AS SerieReferenciada,
                                 r.venda_id AS VendaIdReferenciada,
                                 EXISTS (SELECT 1 FROM nfes d
                                         WHERE d.nfe_referenciada_id = n.id
                                           AND d.finalidade = 'DEVOLUCAO'
                                           AND d.status_nfe <> 'CANCELADA') AS PossuiDevolucao,
                                 n.motivo_cancelamento AS MotivoCancelamento,
                                 e.nome_razaosocial AS NomeEmitente,
                                 COALESCE(c.nome_razaosocial, f.razaosocial, '') AS NomeCliente,
                                 n.venda_id AS VendaId,
                                 t.razaosocial AS NomeTransportadora,
                                 n.status_nfe AS StatusNfe,
                                 n.valor_total AS ValorTotal,
                                 n.criado_em AS CriadoEm
                          FROM nfes n
                          INNER JOIN emitentes e ON e.id = n.emitente_id
                          LEFT JOIN clientes  c ON c.id = n.cliente_id
                          LEFT JOIN fornecedores f ON f.id = n.fornecedor_id
                          LEFT JOIN transportadoras t ON t.id = n.transportadora_id
                          LEFT JOIN nfes r ON r.id = n.nfe_referenciada_id
                          {whereClause}
                          ORDER BY {orderBy} LIMIT @Limit OFFSET @Offset";

        var param = new
        {
            Busca = $"%{filtro.Busca}%",
            BuscaExata = filtro.Busca,
            Limit = filtro.TamanhoPagina,
            Offset = (filtro.Pagina - 1) * filtro.TamanhoPagina
        };

        var total = await conn.ExecuteScalarAsync<int>(sqlCount, param);
        var itens = await conn.QueryAsync<NfeListDto>(sqlData, param);
        return new PaginacaoDto<NfeListDto>
        { Itens = itens.ToList(), TotalItens = total, Pagina = filtro.Pagina, TamanhoPagina = filtro.TamanhoPagina };
    }

    public async Task<NfeDto?> ObterPorIdAsync(int id)
    {
        using var conn = _factory.CreateConnection();
        var nfe = await conn.QueryFirstOrDefaultAsync<Nfe>(
            @"SELECT n.id, n.numero, n.serie,
                     n.chave_acesso AS ChaveAcesso,
                     n.tipo_operacao AS TipoOperacao,
                     n.finalidade AS Finalidade,
                     n.cfop AS Cfop,
                     n.natureza_operacao AS NaturezaOperacao,
                     n.nfe_referenciada_id AS NfeReferenciadaId,
                     r.numero AS NumeroReferenciada,
                     r.serie AS SerieReferenciada,
                     COALESCE(n.chave_referenciada, r.chave_acesso) AS ChaveReferenciada,
                     r.venda_id AS VendaIdReferenciada,
                     n.motivo_cancelamento AS MotivoCancelamento,
                     n.informacoes_complementares AS InformacoesComplementares,
                     n.data_emissao AS DataEmissao, n.data_saida AS DataSaida,
                     n.emitente_id AS EmitenteId,
                     e.nome_razaosocial AS NomeEmitente, e.cnpj AS CnpjEmitente,
                     e.inscricao_estadual AS InscricaoEstadualEmitente,
                     e.endereco AS EnderecoEmitente, e.numero AS NumeroEmitente,
                     e.complemento AS ComplementoEmitente, e.bairro AS BairroEmitente, e.cep AS CepEmitente,
                     ce.cidade AS CidadeEmitente, ee.uf AS UfEmitente,
                     e.regime_tributario AS RegimeTributarioEmitente,
                     n.cliente_id AS ClienteId,
                     c.nome_razaosocial AS NomeCliente, c.cpf_cnpj AS CpfCnpjCliente,
                     COALESCE(c.estrangeiro, 0) AS EstrangeiroCliente,
                     c.endereco AS EnderecoCliente, c.numero AS NumeroCliente,
                     c.complemento AS ComplementoCliente, c.bairro AS BairroCliente, c.cep AS CepCliente,
                     cc.cidade AS CidadeCliente, ec.uf AS UfCliente, pc.pais AS PaisCliente,
                     n.venda_id AS VendaId,
                     cp.condicao_pagamento AS NomeCondicao,
                     n.transportadora_id AS TransportadoraId, t.razaosocial AS NomeTransportadora,
                     t.cnpj AS CnpjTransportadora,
                     t.endereco AS EnderecoTransportadora, t.numero AS NumeroTransportadora,
                     t.complemento AS ComplementoTransportadora, t.bairro AS BairroTransportadora, t.cep AS CepTransportadora,
                     ct.cidade AS CidadeTransportadora, et.uf AS UfTransportadora,
                     n.status_nfe AS StatusNfe,
                     n.valor_produtos AS ValorProdutos, n.valor_desconto AS ValorDesconto,
                     n.valor_total AS ValorTotal,
                     n.criado_em AS CriadoEm
              FROM nfes n
              INNER JOIN emitentes e ON e.id = n.emitente_id
              LEFT  JOIN cidades   ce ON ce.id = e.cidade_id
              LEFT  JOIN estados   ee ON ee.id = ce.estado_id
              LEFT  JOIN clientes  c ON c.id = n.cliente_id
              LEFT  JOIN cidades   cc ON cc.id = c.cidade_id
              LEFT  JOIN estados   ec ON ec.id = cc.estado_id
              LEFT  JOIN paises    pc ON pc.id = ec.pais_id
              LEFT  JOIN transportadoras t ON t.id = n.transportadora_id
              LEFT  JOIN cidades   ct ON ct.id = t.cidade_id
              LEFT  JOIN estados   et ON et.id = ct.estado_id
              LEFT  JOIN vendas    v ON v.id = n.venda_id
              LEFT  JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
              LEFT  JOIN nfes      r ON r.id = n.nfe_referenciada_id
              WHERE n.id = @id", new { id });

        if (nfe == null) return null;

        var itensModel = await conn.QueryAsync<NfeProduto>(
            @"SELECT np.id, np.nfe_id AS NfeId, np.numero_item AS NumeroItem,
                     np.produto_variacao_id AS ProdutoVariacaoId,
                     np.descricao_item AS DescricaoItem,
                     np.unidade_medida_id AS UnidadeMedidaId,
                     u.unidade_medida AS SiglaUnidade,
                     np.quantidade, np.valor_unitario AS ValorUnitario,
                     np.valor_desconto AS ValorDesconto, np.valor_total AS ValorTotal,
                     pv.cor AS Cor, pv.tamanho AS Tamanho
              FROM nfes_produtos np
              INNER JOIN unidades_medida u ON u.id = np.unidade_medida_id
              LEFT  JOIN produto_variacoes pv ON pv.id = np.produto_variacao_id
              WHERE np.nfe_id = @id
              ORDER BY np.numero_item", new { id });

        return new NfeDto
        {
            Id = nfe.Id,
            Numero = nfe.Numero,
            Serie = nfe.Serie,
            ChaveAcesso = nfe.ChaveAcesso,
            TipoOperacao = nfe.TipoOperacao,
            Finalidade = nfe.Finalidade,
            Cfop = nfe.Cfop,
            NaturezaOperacao = nfe.NaturezaOperacao,
            NfeReferenciadaId = nfe.NfeReferenciadaId,
            NumeroReferenciada = nfe.NumeroReferenciada,
            SerieReferenciada = nfe.SerieReferenciada,
            ChaveReferenciada = nfe.ChaveReferenciada,
            VendaIdReferenciada = nfe.VendaIdReferenciada,
            MotivoCancelamento = nfe.MotivoCancelamento,
            InformacoesComplementares = nfe.InformacoesComplementares,
            DataEmissao = nfe.DataEmissao,
            DataSaida = nfe.DataSaida,
            EmitenteId = nfe.EmitenteId,
            NomeEmitente = nfe.NomeEmitente,
            CnpjEmitente = nfe.CnpjEmitente,
            InscricaoEstadualEmitente = nfe.InscricaoEstadualEmitente,
            EnderecoEmitente = EnderecoHelper.Formatar(nfe.EnderecoEmitente, nfe.NumeroEmitente, nfe.ComplementoEmitente,
                nfe.BairroEmitente, nfe.CidadeEmitente, nfe.UfEmitente, nfe.CepEmitente),
            RegimeTributarioEmitente = nfe.RegimeTributarioEmitente,
            ClienteId = nfe.ClienteId,
            NomeCliente = nfe.NomeCliente,
            CpfCnpjCliente = nfe.CpfCnpjCliente,
            EnderecoCliente = nfe.EstrangeiroCliente
                ? EnderecoHelper.FormatarEstrangeiro(nfe.EnderecoCliente, nfe.NumeroCliente, nfe.ComplementoCliente,
                    nfe.BairroCliente, nfe.CidadeCliente, nfe.PaisCliente)
                : EnderecoHelper.Formatar(nfe.EnderecoCliente, nfe.NumeroCliente, nfe.ComplementoCliente,
                    nfe.BairroCliente, nfe.CidadeCliente, nfe.UfCliente, nfe.CepCliente),
            VendaId = nfe.VendaId,
            NomeCondicao = nfe.NomeCondicao,
            TransportadoraId = nfe.TransportadoraId,
            NomeTransportadora = nfe.NomeTransportadora,
            CnpjTransportadora = nfe.CnpjTransportadora,
            EnderecoTransportadora = EnderecoHelper.Formatar(nfe.EnderecoTransportadora, nfe.NumeroTransportadora,
                nfe.ComplementoTransportadora, nfe.BairroTransportadora, nfe.CidadeTransportadora,
                nfe.UfTransportadora, nfe.CepTransportadora),
            StatusNfe = nfe.StatusNfe,
            ValorProdutos = nfe.ValorProdutos,
            ValorDesconto = nfe.ValorDesconto,
            ValorTotal = nfe.ValorTotal,
            CriadoEm = nfe.CriadoEm,
            Itens = itensModel.Select(i => new NfeProdutoDto
            {
                Id = i.Id,
                NfeId = i.NfeId,
                NumeroItem = i.NumeroItem,
                ProdutoVariacaoId = i.ProdutoVariacaoId,
                DescricaoItem = i.DescricaoItem,
                UnidadeMedidaId = i.UnidadeMedidaId,
                SiglaUnidade = i.SiglaUnidade,
                Quantidade = i.Quantidade,
                ValorUnitario = i.ValorUnitario,
                ValorDesconto = i.ValorDesconto,
                ValorTotal = i.ValorTotal,
                Cor = i.Cor,
                Tamanho = i.Tamanho
            }).ToList()
        };
    }

    public async Task<IEnumerable<VendaParaNfeDto>> ObterVendasDisponiveisAsync()
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryAsync<VendaParaNfeDto>(
            @"SELECT v.id, v.cliente_id AS ClienteId,
                     COALESCE(c.nome_razaosocial, 'Sem cliente') AS NomeCliente,
                     cp.condicao_pagamento AS NomeCondicao,
                     v.valor_subtotal AS ValorSubtotal,
                     v.valor_desconto AS ValorDesconto,
                     v.valor_total AS ValorTotal,
                     v.criado_em AS CriadoEm
              FROM vendas v
              LEFT JOIN clientes c ON c.id = v.cliente_id
              LEFT JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
              WHERE v.status_venda = 'FINALIZADA'
                AND v.nfe_id IS NULL
              ORDER BY v.criado_em DESC");
    }

    public async Task<PaginacaoDto<VendaParaNfeDto>> ObterVendasDisponiveisAsync(FiltroConsultaDto filtro)
    {
        using var conn = _factory.CreateConnection();
        var where = new List<string> { "v.status_venda = 'FINALIZADA'", "v.nfe_id IS NULL" };
        if (!string.IsNullOrWhiteSpace(filtro.Busca))
            where.Add(@"(c.nome_razaosocial     LIKE @Busca
                      OR cp.condicao_pagamento LIKE @Busca
                      OR CAST(v.id AS CHAR) = @BuscaExata)");
        var whereClause = "WHERE " + string.Join(" AND ", where);

        var sqlCount = $@"SELECT COUNT(*) FROM vendas v
                          LEFT JOIN clientes c ON c.id = v.cliente_id
                          LEFT JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
                          {whereClause}";

        var sqlData = $@"SELECT v.id, v.cliente_id AS ClienteId,
                                 COALESCE(c.nome_razaosocial, 'Sem cliente') AS NomeCliente,
                                 cp.condicao_pagamento AS NomeCondicao,
                                 v.valor_subtotal AS ValorSubtotal,
                                 v.valor_desconto AS ValorDesconto,
                                 v.valor_total AS ValorTotal,
                                 v.criado_em AS CriadoEm
                          FROM vendas v
                          LEFT JOIN clientes c ON c.id = v.cliente_id
                          LEFT JOIN condicoes_pagamentos cp ON cp.id = v.condicao_pagamento_id
                          {whereClause}
                          ORDER BY v.criado_em DESC LIMIT @Limit OFFSET @Offset";

        var param = new
        {
            Busca = $"%{filtro.Busca}%",
            BuscaExata = filtro.Busca,
            Limit = filtro.TamanhoPagina,
            Offset = (filtro.Pagina - 1) * filtro.TamanhoPagina
        };

        var total = await conn.ExecuteScalarAsync<int>(sqlCount, param);
        var itens = await conn.QueryAsync<VendaParaNfeDto>(sqlData, param);
        return new PaginacaoDto<VendaParaNfeDto>
        { Itens = itens.ToList(), TotalItens = total, Pagina = filtro.Pagina, TamanhoPagina = filtro.TamanhoPagina };
    }

    private const string SqlItensVenda =
        @"SELECT vi.id AS VendaItemId,
                 COALESCE(t.ordem, 0) AS TamanhoOrdem,
                 vi.produto_variacao_id AS ProdutoVariacaoId,
                 p.produto AS NomeProduto,
                 pv.cor AS Cor, pv.tamanho AS Tamanho,
                 p.unidade_medida_id AS UnidadeMedidaId,
                 u.unidade_medida AS SiglaUnidade,
                 vi.quantidade AS Quantidade,
                 vi.valor_unitario AS ValorUnitario,
                 vi.valor_desconto AS ValorDesconto,
                 vi.valor_total AS ValorTotal
          FROM vendas_itens vi
          INNER JOIN produto_variacoes pv ON pv.id = vi.produto_variacao_id
          INNER JOIN produtos p ON p.id = pv.produto_id
          INNER JOIN unidades_medida u ON u.id = p.unidade_medida_id
          LEFT JOIN tamanhos t ON t.id = pv.tamanho_id OR (pv.tamanho_id IS NULL AND t.nome = pv.tamanho)
          WHERE vi.venda_id = @vendaId
          ORDER BY p.produto, pv.cor, COALESCE(t.ordem, 0), pv.tamanho, vi.id";

    public async Task<List<VendaItemParaNfeDto>> ObterItensVendaParaNfeAsync(int vendaId, IDbTransaction? tx = null)
    {
        if (tx != null)
            return (await tx.Connection!.QueryAsync<VendaItemParaNfeDto>(SqlItensVenda, new { vendaId }, tx)).ToList();
        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<VendaItemParaNfeDto>(SqlItensVenda, new { vendaId })).ToList();
    }

    private const string SqlQuantidadesDevolvidas =
        @"SELECT np.venda_item_id AS VendaItemId, COALESCE(SUM(np.quantidade), 0) AS Quantidade
          FROM nfes_produtos np
          INNER JOIN nfes nd ON nd.id = np.nfe_id
          INNER JOIN vendas_itens vi ON vi.id = np.venda_item_id
          WHERE vi.venda_id = @vendaId
            AND nd.finalidade = 'DEVOLUCAO'
            AND nd.status_nfe <> 'CANCELADA'
          GROUP BY np.venda_item_id";

    private class QuantidadeDevolvidaRow
    {
        public int VendaItemId { get; set; }
        public decimal Quantidade { get; set; }
    }

    public async Task<Dictionary<int, int>> ObterQuantidadesDevolvidasAsync(int vendaId, IDbTransaction? tx = null)
    {
        IEnumerable<QuantidadeDevolvidaRow> linhas;
        if (tx != null)
            linhas = await tx.Connection!.QueryAsync<QuantidadeDevolvidaRow>(SqlQuantidadesDevolvidas, new { vendaId }, tx);
        else
        {
            using var conn = _factory.CreateConnection();
            linhas = await conn.QueryAsync<QuantidadeDevolvidaRow>(SqlQuantidadesDevolvidas, new { vendaId });
        }
        return linhas.ToDictionary(l => l.VendaItemId, l => (int)l.Quantidade);
    }

    private const string SqlValorDevolvido =
        @"SELECT COALESCE(SUM(nd.valor_total), 0)
          FROM nfes nd
          INNER JOIN nfes nv ON nv.id = nd.nfe_referenciada_id
          WHERE nv.venda_id = @vendaId
            AND nd.finalidade = 'DEVOLUCAO'
            AND nd.status_nfe <> 'CANCELADA'";

    public async Task<decimal> ObterValorDevolvidoAsync(int vendaId, IDbTransaction? tx = null)
    {
        if (tx != null)
            return await tx.Connection!.ExecuteScalarAsync<decimal>(SqlValorDevolvido, new { vendaId }, tx);
        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<decimal>(SqlValorDevolvido, new { vendaId });
    }

    public async Task<NfeDto?> ObterCabecalhoAsync(int id, IDbTransaction? tx = null)
    {
        const string sql =
            @"SELECT n.id, n.numero, n.serie, n.emitente_id AS EmitenteId, n.cliente_id AS ClienteId,
                     n.venda_id AS VendaId, n.status_nfe AS StatusNfe, n.finalidade AS Finalidade,
                     n.tipo_operacao AS TipoOperacao, n.valor_total AS ValorTotal
              FROM nfes n
              WHERE n.id = @id";
        if (tx != null)
            return await tx.Connection!.QueryFirstOrDefaultAsync<NfeDto>(sql + " FOR UPDATE", new { id }, tx);
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<NfeDto>(sql, new { id });
    }

    public async Task<bool> ExisteNfeEmitidaDaVendaAsync(int vendaId, IDbTransaction tx)
    {
        return await tx.Connection!.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM nfes
              WHERE venda_id = @vendaId AND finalidade = 'NORMAL' AND status_nfe = 'EMITIDA'",
            new { vendaId }, tx) > 0;
    }

    public async Task<bool> ExisteDevolucaoAsync(int nfeId, IDbTransaction tx)
    {
        return await tx.Connection!.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM nfes
              WHERE nfe_referenciada_id = @nfeId AND finalidade = 'DEVOLUCAO' AND status_nfe <> 'CANCELADA'",
            new { nfeId }, tx) > 0;
    }

    public async Task<DadosFiscaisNfeDto> ObterDadosFiscaisAsync(int emitenteId, int clienteId, IDbTransaction tx)
    {
        return await tx.Connection!.QueryFirstOrDefaultAsync<DadosFiscaisNfeDto>(
            @"SELECT ee.uf AS UfEmitente, e.cnpj AS CnpjEmitente,
                     (SELECT ec.uf FROM clientes c
                      LEFT JOIN cidades cc ON cc.id = c.cidade_id
                      LEFT JOIN estados ec ON ec.id = cc.estado_id
                      WHERE c.id = @clienteId) AS UfCliente,
                     COALESCE((SELECT c.estrangeiro FROM clientes c WHERE c.id = @clienteId), 0) AS EstrangeiroCliente
              FROM emitentes e
              LEFT JOIN cidades ce ON ce.id = e.cidade_id
              LEFT JOIN estados ee ON ee.id = ce.estado_id
              WHERE e.id = @emitenteId", new { emitenteId, clienteId }, tx)
            ?? new DadosFiscaisNfeDto();
    }

    public async Task<int> ProximoNumeroAsync(int emitenteId, short serie, IDbTransaction tx)
    {
        await tx.Connection!.ExecuteScalarAsync<int?>(
            "SELECT id FROM emitentes WHERE id = @emitenteId FOR UPDATE", new { emitenteId }, tx);
        return await tx.Connection!.ExecuteScalarAsync<int>(
            @"SELECT COALESCE(MAX(numero), 0) + 1 FROM nfes
              WHERE emitente_id = @emitenteId AND serie = @serie
              FOR UPDATE",
            new { emitenteId, serie }, tx);
    }

    public async Task<int> InserirAsync(NfeDto dto, List<NfeProdutoDto> itens, IDbTransaction tx)
    {
        var conn = tx.Connection!;
        var novoId = await conn.ExecuteScalarAsync<int>(
            @"INSERT INTO nfes
                (chave_acesso, numero, serie, data_emissao, data_saida, emitente_id, cliente_id,
                 venda_id, transportadora_id, tipo_operacao, finalidade, nfe_referenciada_id,
                 cfop, natureza_operacao, status_nfe, informacoes_complementares,
                 valor_produtos, valor_desconto, valor_total)
              VALUES
                (@ChaveAcesso, @Numero, @Serie, @DataEmissao, @DataSaida, @EmitenteId, @ClienteId,
                 @VendaId, @TransportadoraId, @TipoOperacao, @Finalidade, @NfeReferenciadaId,
                 @Cfop, @NaturezaOperacao, @StatusNfe, @InformacoesComplementares,
                 @ValorProdutos, @ValorDesconto, @ValorTotal);
              SELECT LAST_INSERT_ID();",
            new
            {
                dto.ChaveAcesso,
                dto.Numero,
                dto.Serie,
                dto.DataEmissao,
                dto.DataSaida,
                dto.EmitenteId,
                dto.ClienteId,
                dto.VendaId,
                dto.TransportadoraId,
                dto.TipoOperacao,
                dto.Finalidade,
                dto.NfeReferenciadaId,
                dto.Cfop,
                dto.NaturezaOperacao,
                dto.StatusNfe,
                dto.InformacoesComplementares,
                dto.ValorProdutos,
                dto.ValorDesconto,
                dto.ValorTotal
            }, tx);

        var numeroItem = 1;
        foreach (var item in itens)
        {
            await conn.ExecuteAsync(
                @"INSERT INTO nfes_produtos
                    (nfe_id, numero_item, produto_variacao_id, venda_item_id, descricao_item,
                     unidade_medida_id, quantidade, valor_unitario, valor_desconto, valor_total)
                  VALUES
                    (@nfeId, @numeroItem, @ProdutoVariacaoId, @VendaItemId, @DescricaoItem,
                     @UnidadeMedidaId, @Quantidade, @ValorUnitario, @ValorDesconto, @ValorTotal)",
                new
                {
                    nfeId = novoId,
                    numeroItem,
                    item.ProdutoVariacaoId,
                    item.VendaItemId,
                    item.DescricaoItem,
                    item.UnidadeMedidaId,
                    item.Quantidade,
                    item.ValorUnitario,
                    item.ValorDesconto,
                    item.ValorTotal
                }, tx);
            numeroItem++;
        }

        if (dto.VendaId.HasValue && dto.Finalidade == "NORMAL")
            await conn.ExecuteAsync(
                "UPDATE vendas SET nfe_id = @novoId, atualizado_em = NOW() WHERE id = @vendaId",
                new { novoId, vendaId = dto.VendaId.Value }, tx);

        return novoId;
    }

    public async Task CancelarAsync(int id, string motivo, IDbTransaction tx)
    {
        await tx.Connection!.ExecuteAsync(
            @"UPDATE nfes
              SET status_nfe = 'CANCELADA', motivo_cancelamento = @motivo, atualizado_em = NOW()
              WHERE id = @id",
            new { id, motivo }, tx);
        await tx.Connection!.ExecuteAsync(
            "UPDATE vendas SET nfe_id = NULL, atualizado_em = NOW() WHERE nfe_id = @id",
            new { id }, tx);
    }
}

using System.Data;
using SI_Andrey_Teodoro_2026.Data;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Helpers;
using SI_Andrey_Teodoro_2026.Models;
using SI_Andrey_Teodoro_2026.Repositories.Interfaces;
using SI_Andrey_Teodoro_2026.Services.Interfaces;

namespace SI_Andrey_Teodoro_2026.Services;

public class NfeService : INfeService
{
    private readonly INfeRepository _repo;
    private readonly IVendaRepository _vendaRepo;
    private readonly IContaReceberService _contaReceberService;
    private readonly IContaReceberRepository _contaReceberRepo;
    private readonly IContaPagarRepository _contaPagarRepo;
    private readonly IMovimentacaoEstoqueRepository _movRepo;
    private readonly DbConnectionFactory _factory;

    public NfeService(INfeRepository repo, IVendaRepository vendaRepo, IContaReceberService contaReceberService,
        IContaReceberRepository contaReceberRepo, IContaPagarRepository contaPagarRepo,
        IMovimentacaoEstoqueRepository movRepo, DbConnectionFactory factory)
    {
        _repo = repo;
        _vendaRepo = vendaRepo;
        _contaReceberService = contaReceberService;
        _contaReceberRepo = contaReceberRepo;
        _contaPagarRepo = contaPagarRepo;
        _movRepo = movRepo;
        _factory = factory;
    }

    public Task<PaginacaoDto<NfeListDto>> ObterTodosAsync(FiltroConsultaDto filtro)
        => _repo.ObterTodosAsync(filtro);

    public Task<NfeDto?> ObterPorIdAsync(int id)
        => _repo.ObterPorIdAsync(id);

    public Task<IEnumerable<VendaParaNfeDto>> ObterVendasDisponiveisAsync()
        => _repo.ObterVendasDisponiveisAsync();

    public Task<PaginacaoDto<VendaParaNfeDto>> ObterVendasDisponiveisAsync(FiltroConsultaDto filtro)
        => _repo.ObterVendasDisponiveisAsync(filtro);

    public async Task<(bool sucesso, string mensagem, int id)> GerarAsync(int vendaId, int emitenteId, int? transportadoraId)
    {
        int novoId, numero;
        try
        {
            using var conn = _factory.CreateConnection();
            if (conn.State != ConnectionState.Open) conn.Open();
            using var tx = conn.BeginTransaction();

            await _vendaRepo.TravarEObterStatusNfeAsync(vendaId, tx);
            var venda = await _vendaRepo.ObterPorIdAsync(vendaId);
            if (venda == null)
                return (false, "Venda não encontrada.", 0);
            if (venda.StatusVenda != "FINALIZADA")
                return (false, "Apenas vendas finalizadas podem gerar Nota Fiscal.", 0);
            if (!venda.ClienteId.HasValue)
                return (false, "A venda não possui cliente vinculado.", 0);
            if (await _repo.ExisteNfeEmitidaDaVendaAsync(vendaId, tx))
                return (false, "Esta venda já possui Nota Fiscal emitida.", 0);

            var itensOrigem = await _repo.ObterItensVendaParaNfeAsync(vendaId, tx);
            if (itensOrigem.Count == 0)
                return (false, "A venda não possui itens.", 0);

            const short serie = 1;
            numero = await _repo.ProximoNumeroAsync(emitenteId, serie, tx);
            var fiscais = await _repo.ObterDadosFiscaisAsync(emitenteId, venda.ClienteId.Value, tx);
            var emissao = DateTime.Now;

            var nfeDto = new NfeDto
            {
                ChaveAcesso = ChaveNfeHelper.Gerar(fiscais.UfEmitente, emissao, fiscais.CnpjEmitente, serie, numero),
                Numero = numero,
                Serie = serie,
                DataEmissao = emissao,
                EmitenteId = emitenteId,
                ClienteId = venda.ClienteId.Value,
                VendaId = vendaId,
                TransportadoraId = transportadoraId,
                TipoOperacao = "SAIDA",
                Finalidade = "NORMAL",
                Cfop = NfeHelper.CfopVenda(fiscais.UfEmitente, fiscais.UfCliente, fiscais.EstrangeiroCliente),
                NaturezaOperacao = NfeHelper.NaturezaVenda,
                StatusNfe = "EMITIDA",
                ValorProdutos = venda.ValorSubtotal,
                ValorDesconto = venda.ValorSubtotal - venda.ValorTotal,
                ValorTotal = venda.ValorTotal
            };

            novoId = await _repo.InserirAsync(nfeDto, MontarItensSaida(itensOrigem, venda.ValorTotal), tx);
            tx.Commit();
        }
        catch (Exception ex) { return (false, ErroBancoHelper.Mensagem(ex, "gerar a nota fiscal"), 0); }

        await BaixarEntradaAutomaticamenteAsync(vendaId);
        return (true, $"Nota Fiscal nº {numero} gerada com sucesso!", novoId);
    }

    private async Task BaixarEntradaAutomaticamenteAsync(int vendaId)
    {
        try
        {
            var contas = await _contaReceberService.ObterContasDaVendaAsync(vendaId);
            var entrada = contas.FirstOrDefault(c =>
                c.Status == "ABERTA" && c.Descricao.Contains("Entrada", StringComparison.OrdinalIgnoreCase));

            if (entrada != null)
            {
                await _contaReceberService.RegistrarRecebimentoAsync(
                    entrada.Id, DateTime.Today, entrada.ValorSaldo,
                    null, "Baixa automática — entrada quitada na emissão da Nota Fiscal");
            }
        }
        catch
        {
        }
    }

    private static string? ValidarMotivo(ref string motivo, string acao)
    {
        motivo = (motivo ?? string.Empty).Trim().ToUpperInvariant();
        if (motivo.Length == 0) return $"Informe o motivo {acao}.";
        if (motivo.Length < NfeHelper.TamanhoMinimoMotivo)
            return $"O motivo {acao} deve ter no mínimo {NfeHelper.TamanhoMinimoMotivo} caracteres.";
        if (motivo.Length > 255) return $"O motivo {acao} deve ter no máximo 255 caracteres.";
        return null;
    }

    public async Task<(bool sucesso, string mensagem)> CancelarAsync(int id, string motivo)
    {
        try
        {
            var erro = ValidarMotivo(ref motivo, "do cancelamento");
            if (erro != null) return (false, erro);

            var previa = await _repo.ObterCabecalhoAsync(id);
            if (previa == null) return (false, "Nota Fiscal não encontrada.");

            using var conn = _factory.CreateConnection();
            if (conn.State != ConnectionState.Open) conn.Open();
            using var tx = conn.BeginTransaction();

            if (previa.VendaId.HasValue)
                await _vendaRepo.TravarEObterStatusNfeAsync(previa.VendaId.Value, tx);
            var nfe = await _repo.ObterCabecalhoAsync(id, tx);
            if (nfe == null) return (false, "Nota Fiscal não encontrada.");
            if (nfe.StatusNfe == "CANCELADA") return (false, "Nota Fiscal já está cancelada.");
            if (nfe.Finalidade == "DEVOLUCAO") return (false, "Nota Fiscal de devolução não pode ser cancelada.");
            if (await _repo.ExisteDevolucaoAsync(id, tx))
                return (false, "Esta Nota Fiscal possui devolução e não pode ser cancelada.");

            await _repo.CancelarAsync(id, motivo, tx);
            tx.Commit();
            return (true, nfe.VendaId.HasValue
                ? $"Nota Fiscal cancelada. A venda #{nfe.VendaId} voltou a ficar disponível para gerar uma nova NF."
                : "Nota Fiscal cancelada.");
        }
        catch (Exception ex) { return (false, ErroBancoHelper.Mensagem(ex, "cancelar a nota fiscal")); }
    }

    public async Task<DevolucaoVendaDto?> ObterDevolucaoVendaAsync(int vendaId)
    {
        var venda = await _vendaRepo.ObterPorIdAsync(vendaId);
        if (venda == null || venda.StatusVenda != "FINALIZADA" || venda.StatusNfe != "EMITIDA" || !venda.NfeId.HasValue)
            return null;
        var nfe = await _repo.ObterCabecalhoAsync(venda.NfeId.Value);
        if (nfe == null) return null;

        var dto = MontarDevolucao(venda, nfe,
            await _repo.ObterItensVendaParaNfeAsync(vendaId),
            await _repo.ObterQuantidadesDevolvidasAsync(vendaId),
            await _repo.ObterValorDevolvidoAsync(vendaId));
        foreach (var item in dto.Itens) item.QuantidadeDevolver = item.Saldo;
        return dto;
    }

    public async Task<(bool sucesso, string mensagem, int id)> DevolverVendaAsync(DevolucaoVendaDto entrada)
    {
        try
        {
            var motivo = entrada.Motivo;
            var erro = ValidarMotivo(ref motivo, "da devolução");
            if (erro != null) return (false, erro, 0);
            if (entrada.Itens.Any(i => i.QuantidadeDevolver < 0))
                return (false, "A quantidade a devolver não pode ser negativa.", 0);
            if (!entrada.Itens.Any(i => i.QuantidadeDevolver > 0))
                return (false, "Informe a quantidade a devolver de pelo menos um item.", 0);

            using var conn = _factory.CreateConnection();
            if (conn.State != ConnectionState.Open) conn.Open();
            using var tx = conn.BeginTransaction();

            var vendaId = entrada.VendaId;
            var statusNfe = await _vendaRepo.TravarEObterStatusNfeAsync(vendaId, tx);
            var venda = await _vendaRepo.ObterPorIdAsync(vendaId);
            if (venda == null) return (false, "Venda não encontrada.", 0);
            if (venda.StatusVenda != "FINALIZADA") return (false, "Apenas vendas finalizadas podem ter devolução.", 0);
            if (statusNfe != "EMITIDA" || !venda.NfeId.HasValue)
                return (false, "A venda não possui Nota Fiscal emitida.", 0);
            if (!venda.ClienteId.HasValue) return (false, "A venda não possui cliente vinculado.", 0);

            var nfeVenda = await _repo.ObterCabecalhoAsync(venda.NfeId.Value, tx);
            if (nfeVenda == null || nfeVenda.StatusNfe != "EMITIDA")
                return (false, "A Nota Fiscal da venda não está emitida.", 0);

            var dto = MontarDevolucao(venda, nfeVenda,
                await _repo.ObterItensVendaParaNfeAsync(vendaId, tx),
                await _repo.ObterQuantidadesDevolvidasAsync(vendaId, tx),
                await _repo.ObterValorDevolvidoAsync(vendaId, tx));

            var solicitadas = entrada.Itens.GroupBy(i => i.VendaItemId).ToDictionary(g => g.Key, g => g.Sum(i => i.QuantidadeDevolver));
            if (solicitadas.Keys.Any(k => dto.Itens.All(i => i.VendaItemId != k)))
                return (false, "Item informado não pertence à venda.", 0);
            foreach (var item in dto.Itens)
            {
                item.QuantidadeDevolver = solicitadas.GetValueOrDefault(item.VendaItemId);
                if (item.QuantidadeDevolver > item.Saldo)
                    return (false, $"{item.NomeProduto} {item.Cor}/{item.Tamanho}: quantidade a devolver ({item.QuantidadeDevolver}) " +
                                   $"maior que o saldo ({item.Saldo}).", 0);
            }
            if (!dto.Itens.Any(i => i.QuantidadeDevolver > 0))
                return (false, "Informe a quantidade a devolver de pelo menos um item.", 0);

            var valores = NfeHelper.ValoresDevolucao(dto);
            var itensNfe = new List<NfeProdutoDto>();
            for (var n = 0; n < dto.Itens.Count; n++)
            {
                var item = dto.Itens[n];
                if (item.QuantidadeDevolver <= 0) continue;
                var bruto = ValorHelper.Moeda(item.QuantidadeDevolver * item.ValorUnitarioDevolucao);
                itensNfe.Add(new NfeProdutoDto
                {
                    ProdutoVariacaoId = item.ProdutoVariacaoId,
                    VendaItemId = item.VendaItemId,
                    DescricaoItem = Truncar($"{item.NomeProduto} - {item.Cor}/{item.Tamanho}", 100),
                    UnidadeMedidaId = item.UnidadeMedidaId,
                    Quantidade = item.QuantidadeDevolver,
                    ValorUnitario = item.ValorUnitarioDevolucao,
                    ValorDesconto = bruto - valores[n],
                    ValorTotal = valores[n]
                });
            }
            var valorDevolucao = itensNfe.Sum(i => i.ValorTotal);

            var numero = await _repo.ProximoNumeroAsync(nfeVenda.EmitenteId, nfeVenda.Serie, tx);
            var clienteId = nfeVenda.ClienteId ?? venda.ClienteId.Value;
            var fiscais = await _repo.ObterDadosFiscaisAsync(nfeVenda.EmitenteId, clienteId, tx);
            var emissao = DateTime.Now;

            var nfeId = await _repo.InserirAsync(new NfeDto
            {
                ChaveAcesso = ChaveNfeHelper.Gerar(fiscais.UfEmitente, emissao, fiscais.CnpjEmitente, nfeVenda.Serie, numero),
                Numero = numero,
                Serie = nfeVenda.Serie,
                DataEmissao = emissao,
                EmitenteId = nfeVenda.EmitenteId,
                ClienteId = clienteId,
                TipoOperacao = "ENTRADA",
                Finalidade = "DEVOLUCAO",
                NfeReferenciadaId = nfeVenda.Id,
                Cfop = NfeHelper.CfopDevolucaoVenda(fiscais.UfEmitente, fiscais.UfCliente, fiscais.EstrangeiroCliente),
                NaturezaOperacao = NfeHelper.NaturezaDevolucaoVenda,
                StatusNfe = "EMITIDA",
                InformacoesComplementares = Truncar($"DEVOLUÇÃO REFERENTE À NF Nº {nfeVenda.Numero:D6} SÉRIE {nfeVenda.Serie}. MOTIVO: {motivo}", 500),
                ValorProdutos = itensNfe.Sum(i => i.ValorTotal + i.ValorDesconto),
                ValorDesconto = itensNfe.Sum(i => i.ValorDesconto),
                ValorTotal = valorDevolucao
            }, itensNfe, tx);

            var referencia = $"DEVOLUÇÃO VENDA #{vendaId} – NF Nº {numero:D6}";
            var observacao = Truncar($"{referencia}: {motivo}", 200);
            var movId = await _movRepo.InserirAsync("ENTRADA", observacao, null, tx, vendaId);
            foreach (var item in dto.Itens.Where(i => i.QuantidadeDevolver > 0))
            {
                await _movRepo.GarantirRegistroEstoqueAsync(item.ProdutoVariacaoId, tx);
                await _movRepo.AtualizarEstoqueAsync(item.ProdutoVariacaoId, item.QuantidadeDevolver, tx);
                await _movRepo.InserirItemAsync(movId, item.ProdutoVariacaoId, item.QuantidadeDevolver, item.ValorUnitarioDevolucao, tx);
            }

            var restante = valorDevolucao;
            decimal abatido = 0;
            foreach (var conta in await _contaReceberRepo.ObterAbertasDaVendaParaAbaterAsync(vendaId, tx))
            {
                if (restante <= 0) break;
                var abate = Math.Min(restante, conta.ValorSaldo);
                var novoSaldo = conta.ValorSaldo - abate;
                var status = novoSaldo > 0 ? "ABERTA" : conta.ValorRecebido > 0 ? "RECEBIDA" : "CANCELADA";
                await _contaReceberRepo.AbaterAsync(conta.Id, conta.ValorOriginal - abate, novoSaldo, status, tx);
                restante -= abate;
                abatido += abate;
            }
            if (restante > 0)
                await _contaPagarRepo.InserirEstornoVendaAsync(clienteId, vendaId, $"ESTORNO {referencia}",
                    DateTime.Today, restante, tx);

            tx.Commit();

            var mensagem = $"Devolução registrada: NF de devolução nº {numero:D6} de R$ {valorDevolucao:N2}.";
            if (abatido > 0) mensagem += $" R$ {abatido:N2} abatidos das parcelas em aberto.";
            if (restante > 0) mensagem += $" Estorno de R$ {restante:N2} gerado em Contas a Pagar.";
            return (true, mensagem, nfeId);
        }
        catch (Exception ex) { return (false, ErroBancoHelper.Mensagem(ex, "registrar a devolução"), 0); }
    }

    private static DevolucaoVendaDto MontarDevolucao(Venda venda, NfeDto nfeVenda, List<VendaItemParaNfeDto> itens,
        Dictionary<int, int> devolvidas, decimal valorDevolvido)
    {
        var partes = NfeHelper.RatearTotalVenda(venda.ValorTotal, itens);
        return new DevolucaoVendaDto
        {
            VendaId = venda.Id,
            NfeId = nfeVenda.Id,
            NumeroNfe = nfeVenda.Numero,
            SerieNfe = nfeVenda.Serie,
            NomeCliente = venda.NomeCliente,
            ValorTotalVenda = venda.ValorTotal,
            ValorDevolvidoAnterior = valorDevolvido,
            Itens = itens.Select((i, n) => new DevolucaoItemDto
            {
                VendaItemId = i.VendaItemId,
                ProdutoVariacaoId = i.ProdutoVariacaoId,
                NomeProduto = i.NomeProduto,
                Cor = i.Cor,
                Tamanho = i.Tamanho,
                TamanhoOrdem = i.TamanhoOrdem,
                UnidadeMedidaId = i.UnidadeMedidaId,
                SiglaUnidade = i.SiglaUnidade,
                QuantidadeVendida = (int)i.Quantidade,
                QuantidadeDevolvida = devolvidas.GetValueOrDefault(i.VendaItemId),
                ValorUnitarioDevolucao = i.Quantidade > 0 ? ValorHelper.Moeda(partes[n] / i.Quantidade) : 0
            }).ToList()
        };
    }

    private static List<NfeProdutoDto> MontarItensSaida(List<VendaItemParaNfeDto> itensOrigem, decimal valorTotalFinal)
    {
        var partes = NfeHelper.RatearTotalVenda(valorTotalFinal, itensOrigem);
        return itensOrigem.Select((origem, n) => new NfeProdutoDto
        {
            ProdutoVariacaoId = origem.ProdutoVariacaoId,
            VendaItemId = origem.VendaItemId,
            DescricaoItem = Truncar($"{origem.NomeProduto} - {origem.Cor}/{origem.Tamanho}", 100),
            UnidadeMedidaId = origem.UnidadeMedidaId,
            Quantidade = origem.Quantidade,
            ValorUnitario = origem.ValorUnitario,
            ValorDesconto = ValorHelper.Moeda(origem.ValorUnitario * origem.Quantidade) - partes[n],
            ValorTotal = partes[n]
        }).ToList();
    }

    private static string Truncar(string s, int max) => s.Length <= max ? s : s[..max];
}

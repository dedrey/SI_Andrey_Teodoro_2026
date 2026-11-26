using System.Data;
using SI_Andrey_Teodoro_2026.DTOs;

namespace SI_Andrey_Teodoro_2026.Repositories.Interfaces;

public interface INfeRepository
{
    Task<PaginacaoDto<NfeListDto>> ObterTodosAsync(FiltroConsultaDto filtro);
    Task<NfeDto?> ObterPorIdAsync(int id);
    Task<IEnumerable<VendaParaNfeDto>> ObterVendasDisponiveisAsync();
    Task<PaginacaoDto<VendaParaNfeDto>> ObterVendasDisponiveisAsync(FiltroConsultaDto filtro);
    Task<List<VendaItemParaNfeDto>> ObterItensVendaParaNfeAsync(int vendaId, IDbTransaction? tx = null);
    Task<Dictionary<int, int>> ObterQuantidadesDevolvidasAsync(int vendaId, IDbTransaction? tx = null);
    Task<decimal> ObterValorDevolvidoAsync(int vendaId, IDbTransaction? tx = null);
    Task<NfeDto?> ObterCabecalhoAsync(int id, IDbTransaction? tx = null);
    Task<bool> ExisteNfeEmitidaDaVendaAsync(int vendaId, IDbTransaction tx);
    Task<bool> ExisteDevolucaoAsync(int nfeId, IDbTransaction tx);
    Task<DadosFiscaisNfeDto> ObterDadosFiscaisAsync(int emitenteId, int clienteId, IDbTransaction tx);
    Task<int> ProximoNumeroAsync(int emitenteId, short serie, IDbTransaction tx);
    Task<int> InserirAsync(NfeDto dto, List<NfeProdutoDto> itens, IDbTransaction tx);
    Task CancelarAsync(int id, string motivo, IDbTransaction tx);
}

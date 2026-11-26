using System.Data;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Models;
namespace SI_Andrey_Teodoro_2026.Repositories.Interfaces;

public interface IContaReceberRepository
{
    Task<PaginacaoDto<ContaReceberListDto>> ObterTodosAsync(FiltroConsultaDto filtro);
    Task<ContaReceber?> ObterPorIdAsync(int id);
    Task<List<ContaReceberBaixaDto>> ObterBaixasAsync(int contaReceberId);
    Task<int> InserirAsync(ContaReceberDto dto);
    Task AtualizarAsync(ContaReceberDto dto);
    Task AtualizarStatusAsync(int id, string status);

    Task<int> RegistrarBaixaAsync(int contaReceberId, DateTime dataRecebimento, decimal valorRecebido,
        string? comprovanteArquivo, string? observacao);
    Task AtualizarComprovanteBaixaAsync(int baixaId, string comprovanteArquivo);
    Task<List<ContaReceberResumoVendaDto>> ObterContasDaVendaAsync(int vendaId);
    Task<decimal> ObterTotalRecebidoDaVendaAsync(int vendaId);
    Task<List<ContaReceberRecebidoVendaDto>> ObterRecebidoPorContaDaVendaAsync(int vendaId, IDbTransaction tx);
    Task CancelarPorVendaAsync(int vendaId, IDbTransaction tx);
    Task<List<ContaReceberAbertaVendaDto>> ObterAbertasDaVendaParaAbaterAsync(int vendaId, IDbTransaction tx);
    Task AbaterAsync(int id, decimal valorOriginal, decimal valorSaldo, string status, IDbTransaction tx);
}
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Models;

namespace SI_Andrey_Teodoro_2026.Repositories.Interfaces;

public interface IProdutoRepository
{
    Task<PaginacaoDto<ProdutoListDto>> ObterTodosAsync(FiltroConsultaDto filtro);
    Task<IEnumerable<ProdutoListDto>> ObterTodosAtivosAsync();
    Task<Produto?> ObterPorIdAsync(int id);
    Task<List<ProdutoVariacaoDto>> ObterVariacoesPorProdutoAsync(int produtoId);
    Task<PaginacaoDto<ProdutoVariacaoListDto>> ObterVariacoesAsync(FiltroConsultaDto filtro);
    Task<List<int>> ObterVariacoesComMovimentoAsync(int produtoId);
    Task AlterarStatusAsync(int id, bool ativo);
    Task<bool> ExisteNomeAsync(string nome, int? idOriginalIgnorar = null);
    Task<int> SalvarComVariacoesAsync(ProdutoDto dto, List<ProdutoVariacaoDto> variacoes);
    Task<bool> ExisteVariacaoAsync(int produtoId, int corId, int tamanhoId, int? idIgnorar = null);

    Task<bool> ExisteCodigoBarrasAsync(string codigoBarras, int? idIgnorar = null);
    Task<bool> ExisteCodigoBarrasVariacaoAsync(string codigoBarras, int? variacaoIgnorar = null, int? produtoIgnorar = null);
    Task<ProdutoVariacaoListDto?> ObterVariacaoAtivaPorCodigoBarrasAsync(string codigoBarras);
    Task<ProdutoListDto?> ObterAtivoPorCodigoAsync(string codigo);
    Task<int> ObterProximoIdAsync();
    Task<bool> ExisteIdAsync(int id);
}
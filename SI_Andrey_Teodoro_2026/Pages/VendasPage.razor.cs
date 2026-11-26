using Microsoft.AspNetCore.Components;
using MudBlazor;
using SI_Andrey_Teodoro_2026.Components.Shared;
using SI_Andrey_Teodoro_2026.DTOs;
using SI_Andrey_Teodoro_2026.Modals;
using SI_Andrey_Teodoro_2026.Services.Interfaces;

namespace SI_Andrey_Teodoro_2026.Pages;

public partial class VendasPage : BasePage<VendaListDto, VendaDto>
{
    [Inject] private IVendaService VendaService { get; set; } = null!;
    [Inject] private INfeService NfeService { get; set; } = null!;

    protected override string NomeEntidade => "Venda";
    private bool _recarregarAposRender = false;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_recarregarAposRender)
        {
            _recarregarAposRender = false;
            _itensCache.Clear();
            _expandidos.Clear();
            await Pesquisar();
            StateHasChanged();
        }
    }

    private readonly HashSet<int> _expandidos = new();
    private readonly Dictionary<int, List<VendaItemListDto>?> _itensCache = new();

    protected override async Task OnInitializedAsync()
    {
        await CarregarDados();
    }

    protected override FiltroConsultaDto CriarFiltro() => new() { StatusFiltro = "todos" };

    protected override Task<PaginacaoDto<VendaListDto>> BuscarDados(FiltroConsultaDto filtro) => VendaService.ObterTodosAsync(filtro);

    private async Task AbrirModalCadastro()
    {
        var opts = new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Large, FullWidth = true };
        var dialog = await DialogService.ShowAsync<ModalCadastroVenda>("Nova Venda", opts);
        if ((await dialog.Result) is { Canceled: false }) { _itensCache.Clear(); _expandidos.Clear(); await CarregarDados(); }
    }

    private async Task AbrirCancelamento(int id)
    {
        var opts = new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Small, FullWidth = true };
        var param = new DialogParameters<ModalCancelamentoVenda> { { x => x.VendaId, id } };
        var dialog = await DialogService.ShowAsync<ModalCancelamentoVenda>("Cancelar Venda", param, opts);
        if ((await dialog.Result) is { Canceled: false })
        {
            _recarregarAposRender = true;
            StateHasChanged();
        }
    }

    private async Task AbrirCancelamentoFinalizada(int id)
    {
        var devolucao = await NfeService.ObterDevolucaoVendaAsync(id);
        if (devolucao == null)
        {
            await AbrirCancelamento(id);
            return;
        }
        if (!devolucao.Itens.Any(i => i.Saldo > 0))
        {
            Snackbar.Add("Todos os itens desta venda já foram devolvidos.", Severity.Info);
            await CarregarDados();
            return;
        }

        var confirmacao = new DialogParameters<ConfirmDialog>
        {
            { x => x.Titulo, "Venda com NF emitida" },
            { x => x.Mensagem, "Esta venda possui NF emitida. O cancelamento vai gerar uma NF de devolução. Deseja continuar?" },
            { x => x.TextoBotao, "Continuar" },
            { x => x.CorBotao, Color.Error },
            { x => x.TextoCancelar, "Voltar" }
        };
        var dialogConfirmacao = await DialogService.ShowAsync<ConfirmDialog>("Confirmar", confirmacao,
            new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Small });
        if ((await dialogConfirmacao.Result) is not { Canceled: false }) return;

        var opts = new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Large, FullWidth = true };
        var param = new DialogParameters<ModalDevolucaoVenda> { { x => x.Dto, devolucao } };
        var dialog = await DialogService.ShowAsync<ModalDevolucaoVenda>("Devolução da Venda", param, opts);
        if ((await dialog.Result) is { Canceled: false })
        {
            _recarregarAposRender = true;
            StateHasChanged();
        }
    }

    private async Task FinalizarVenda(int id)
    {
        var (sucesso, msg) = await VendaService.FinalizarAsync(id);
        Snackbar.Add(msg, sucesso ? Severity.Success : Severity.Error);
        if (sucesso) await CarregarDados();
    }

    private async Task AbrirEdicao(int id)
    {
        var dto = await VendaService.ObterPorIdAsync(id);
        if (dto == null) { Snackbar.Add("Venda não encontrada.", Severity.Warning); return; }
        var opts = new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Large, FullWidth = true };
        var param = new DialogParameters<ModalCadastroVenda> { { x => x.DtoEdicao, dto } };
        var dialog = await DialogService.ShowAsync<ModalCadastroVenda>("Alterar Venda", param, opts);
        if ((await dialog.Result) is { Canceled: false }) { _itensCache.Remove(id); await CarregarDados(); }
    }

    private async Task AbrirVisualizacao(int id)
    {
        var dto = await VendaService.ObterPorIdAsync(id);
        if (dto == null) { Snackbar.Add("Venda não encontrada.", Severity.Warning); return; }
        var opts = new DialogOptions { CloseOnEscapeKey = false, BackdropClick = false, MaxWidth = MaxWidth.Large, FullWidth = true };
        var param = new DialogParameters<ModalCadastroVenda> { { x => x.DtoEdicao, dto }, { x => x.SomenteLeitura, true } };
        await DialogService.ShowAsync<ModalCadastroVenda>("Visualizar Venda", param, opts);
    }

    private async Task ToggleItens(int vendaId)
    {
        if (_expandidos.Contains(vendaId)) { _expandidos.Remove(vendaId); return; }
        _expandidos.Add(vendaId);
        if (!_itensCache.ContainsKey(vendaId))
        {
            _itensCache[vendaId] = null; StateHasChanged();
            _itensCache[vendaId] = await VendaService.ObterItensAsync(vendaId);
            StateHasChanged();
        }
    }
}
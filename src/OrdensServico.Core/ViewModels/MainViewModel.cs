using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OrdensServico.Core.Models;
using OrdensServico.Core.Services;

namespace OrdensServico.Core.ViewModels;

/// <summary>Linha exibida na grade de ordens.</summary>
public record OrdemLinha(int Id, string Cliente, string Equipamento, StatusOrdem Status, string StatusDescricao,
    decimal Total, DateTime AbertaEm, DateTime? Previsao, bool Atrasada);

/// <summary>Opção do filtro de status (null = todos).</summary>
public record OpcaoStatus(StatusOrdem? Valor, string Descricao)
{
    public override string ToString() => Descricao;
}

/// <summary>ViewModel da tela principal: lista, filtros, cadastro e detalhes da ordem selecionada.</summary>
public partial class MainViewModel : ObservableObject
{
    private readonly Func<OrdemServicoService> _servico;
    private readonly Func<DateTime> _agora;

    public MainViewModel(Func<OrdemServicoService> servico, Func<DateTime>? relogio = null)
    {
        _servico = servico;
        _agora = relogio ?? (() => DateTime.Now);
        OpcoesStatus = new[] { new OpcaoStatus(null, "Todos") }
            .Concat(Enum.GetValues<StatusOrdem>().Select(s => new OpcaoStatus(s, FluxoStatus.Descricao(s))))
            .ToList();
        _filtroStatus = OpcoesStatus[0];
    }

    // ---------------- Lista e filtros ----------------

    public ObservableCollection<OrdemLinha> Ordens { get; } = new();
    public IReadOnlyList<OpcaoStatus> OpcoesStatus { get; }

    [ObservableProperty] private string _busca = string.Empty;
    [ObservableProperty] private OpcaoStatus _filtroStatus;
    [ObservableProperty] private bool _mostrarFinalizadas = true;
    [ObservableProperty] private ResumoPainel? _resumo;

    partial void OnBuscaChanged(string value) => _ = CarregarAsync();
    partial void OnFiltroStatusChanged(OpcaoStatus value) => _ = CarregarAsync();
    partial void OnMostrarFinalizadasChanged(bool value) => _ = CarregarAsync();

    // ---------------- Mensagens ----------------

    [ObservableProperty] private string? _mensagem;
    [ObservableProperty] private bool _mensagemDeErro;

    private void Informar(string texto, bool erro = false)
    {
        Mensagem = texto;
        MensagemDeErro = erro;
    }

    private async Task ExecutarAsync(Func<Task> acao, string? sucesso = null)
    {
        try
        {
            await acao();
            if (sucesso is not null) Informar(sucesso);
        }
        catch (RegraNegocioException ex)
        {
            Informar(ex.Message, erro: true);
        }
    }

    private int _versaoCarga;

    [RelayCommand]
    public async Task CarregarAsync()
    {
        // Filtros disparam recargas em sequência (ex.: digitação na busca).
        // Só a carga mais recente atualiza a lista, evitando resultados misturados.
        int versao = ++_versaoCarga;
        OrdemServicoService s = _servico();
        List<OrdemServico> lista = await s.ListarAsync(Busca, FiltroStatus?.Valor, MostrarFinalizadas);
        ResumoPainel resumo = await s.ResumoAsync();
        if (versao != _versaoCarga) return;
        DateTime agora = _agora();

        int? selecionadaId = Selecionada?.Id;
        Ordens.Clear();
        foreach (OrdemServico o in lista)
        {
            Ordens.Add(new OrdemLinha(o.Id, o.Cliente?.Nome ?? "", o.Equipamento, o.Status,
                FluxoStatus.Descricao(o.Status), o.Total, o.AbertaEm, o.Previsao, o.Atrasada(agora)));
        }
        Resumo = resumo;
        Selecionada = Ordens.FirstOrDefault(l => l.Id == selecionadaId);
    }

    // ---------------- Nova ordem ----------------

    [ObservableProperty] private string _novoCliente = string.Empty;
    [ObservableProperty] private string _novoTelefone = string.Empty;
    [ObservableProperty] private string _novoEquipamento = string.Empty;
    [ObservableProperty] private string _novoDefeito = string.Empty;
    [ObservableProperty] private DateTime? _novaPrevisao;

    [RelayCommand]
    private Task AbrirOrdemAsync() => ExecutarAsync(async () =>
    {
        OrdemServico o = await _servico().AbrirAsync(NovoCliente, NovoTelefone, NovoEquipamento, NovoDefeito, NovaPrevisao);
        NovoCliente = NovoTelefone = NovoEquipamento = NovoDefeito = string.Empty;
        NovaPrevisao = null;
        await CarregarAsync();
        Selecionada = Ordens.FirstOrDefault(l => l.Id == o.Id);
    }, "Ordem de serviço aberta.");

    // ---------------- Detalhes da ordem selecionada ----------------

    [ObservableProperty] private OrdemLinha? _selecionada;
    [ObservableProperty] private OrdemServico? _detalhe;
    [ObservableProperty] private string? _diagnostico;
    [ObservableProperty] private decimal _desconto;

    public ObservableCollection<ItemOrdem> Itens { get; } = new();
    public ObservableCollection<HistoricoStatus> Historico { get; } = new();
    public ObservableCollection<StatusOrdem> ProximosStatus { get; } = new();

    public bool PodeEditar => Detalhe is not null
        && !FluxoStatus.Finalizada(Detalhe.Status)
        && Detalhe.Status != StatusOrdem.Concluida;

    partial void OnSelecionadaChanged(OrdemLinha? value) => _ = CarregarDetalheAsync(value?.Id);

    private int _versaoDetalhe;

    private async Task CarregarDetalheAsync(int? id)
    {
        int versao = ++_versaoDetalhe;
        OrdemServico? detalhe = id.HasValue ? await _servico().ObterAsync(id.Value) : null;
        if (versao != _versaoDetalhe) return;
        Detalhe = detalhe;
        Itens.Clear();
        Historico.Clear();
        ProximosStatus.Clear();

        if (Detalhe is not null)
        {
            foreach (ItemOrdem i in Detalhe.Itens) Itens.Add(i);
            foreach (HistoricoStatus h in Detalhe.Historico.OrderByDescending(h => h.Data)) Historico.Add(h);
            foreach (StatusOrdem s in FluxoStatus.ProximosPermitidos(Detalhe.Status)) ProximosStatus.Add(s);
            Diagnostico = Detalhe.Diagnostico;
            Desconto = Detalhe.Desconto;
        }
        OnPropertyChanged(nameof(PodeEditar));
    }

    [RelayCommand]
    private Task MudarStatusAsync(StatusOrdem novo) => ExecutarAsync(async () =>
    {
        if (Detalhe is null) return;
        int id = Detalhe.Id;
        await _servico().MudarStatusAsync(id, novo);
        await CarregarAsync();
        await CarregarDetalheAsync(id);
    }, $"Status alterado para \"{FluxoStatus.Descricao(novo)}\".");

    [RelayCommand]
    private Task SalvarDiagnosticoAsync() => ExecutarAsync(async () =>
    {
        if (Detalhe is null) return;
        int id = Detalhe.Id;
        await _servico().AtualizarDiagnosticoAsync(id, Diagnostico, Desconto);
        await CarregarAsync();
        await CarregarDetalheAsync(id);
    }, "Diagnóstico salvo.");

    // ---------------- Itens ----------------

    public IReadOnlyList<TipoItem> TiposItem { get; } = Enum.GetValues<TipoItem>();

    [ObservableProperty] private TipoItem _novoItemTipo = TipoItem.Servico;
    [ObservableProperty] private string _novoItemDescricao = string.Empty;
    [ObservableProperty] private int _novoItemQuantidade = 1;
    [ObservableProperty] private decimal _novoItemValor;

    [RelayCommand]
    private Task AdicionarItemAsync() => ExecutarAsync(async () =>
    {
        if (Detalhe is null) return;
        int id = Detalhe.Id;
        await _servico().AdicionarItemAsync(id, NovoItemTipo, NovoItemDescricao, NovoItemQuantidade, NovoItemValor);
        NovoItemDescricao = string.Empty;
        NovoItemQuantidade = 1;
        NovoItemValor = 0;
        await CarregarAsync();
        await CarregarDetalheAsync(id);
    });

    [RelayCommand]
    private Task RemoverItemAsync(ItemOrdem? item) => ExecutarAsync(async () =>
    {
        if (Detalhe is null || item is null) return;
        int id = Detalhe.Id;
        await _servico().RemoverItemAsync(id, item.Id);
        await CarregarAsync();
        await CarregarDetalheAsync(id);
    });
}

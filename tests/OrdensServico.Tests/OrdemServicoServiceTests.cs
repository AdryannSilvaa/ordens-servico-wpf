using OrdensServico.Core.Models;
using OrdensServico.Core.Services;
using Xunit;

namespace OrdensServico.Tests;

public class OrdemServicoServiceTests : IDisposable
{
    private readonly BancoDeTeste _banco = new();
    private static readonly DateTime Hoje = new(2026, 12, 10, 9, 0, 0);

    private OrdemServicoService Servico() => new(_banco.Novo(), () => Hoje);

    private async Task<int> AbrirOrdem() =>
        (await Servico().AbrirAsync("Maria Souza", "(14) 99999-0000", "Notebook Dell", "Não liga", Hoje.AddDays(3))).Id;

    public void Dispose() => _banco.Dispose();

    [Fact]
    public async Task Abrir_ordem_cria_cliente_e_status_inicial()
    {
        int id = await AbrirOrdem();
        OrdemServico? o = await Servico().ObterAsync(id);

        Assert.NotNull(o);
        Assert.Equal(StatusOrdem.Aberta, o!.Status);
        Assert.Equal("Maria Souza", o.Cliente!.Nome);
    }

    [Fact]
    public async Task Reaproveita_cliente_com_mesmo_nome()
    {
        await AbrirOrdem();
        await Servico().AbrirAsync("maria souza", null, "Impressora", "Papel enroscando", null);

        using var db = _banco.Novo();
        Assert.Equal(1, db.Clientes.Count());
    }

    [Fact]
    public async Task Nao_permite_previsao_no_passado()
    {
        await Assert.ThrowsAsync<RegraNegocioException>(() =>
            Servico().AbrirAsync("João", null, "PC", "Lento", Hoje.AddDays(-1)));
    }

    [Fact]
    public async Task Fluxo_completo_ate_a_entrega()
    {
        int id = await AbrirOrdem();
        await Servico().MudarStatusAsync(id, StatusOrdem.EmAndamento);
        await Servico().AdicionarItemAsync(id, TipoItem.Servico, "Troca de tela", 1, 350m);
        await Servico().AdicionarItemAsync(id, TipoItem.Peca, "Tela 15,6\"", 1, 480m);
        await Servico().AtualizarDiagnosticoAsync(id, "Tela danificada", 30m);
        await Servico().MudarStatusAsync(id, StatusOrdem.Concluida);
        await Servico().MudarStatusAsync(id, StatusOrdem.Entregue);

        OrdemServico o = (await Servico().ObterAsync(id))!;
        Assert.Equal(StatusOrdem.Entregue, o.Status);
        Assert.Equal(830m, o.Subtotal);
        Assert.Equal(800m, o.Total);
        Assert.Equal(3, o.Historico.Count); // Aberta→Em andamento→Concluída→Entregue
        Assert.NotNull(o.EntregueEm);

        ResumoPainel resumo = await Servico().ResumoAsync();
        Assert.Equal(800m, resumo.FaturamentoMes);
    }

    [Fact]
    public async Task Nao_pula_etapas_do_fluxo()
    {
        int id = await AbrirOrdem();
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() => Servico().MudarStatusAsync(id, StatusOrdem.Entregue));
        Assert.Contains("Não é possível mudar", ex.Message);
    }

    [Fact]
    public async Task Nao_conclui_sem_itens_ou_sem_diagnostico()
    {
        int id = await AbrirOrdem();
        await Servico().MudarStatusAsync(id, StatusOrdem.EmAndamento);

        await Assert.ThrowsAsync<RegraNegocioException>(() => Servico().MudarStatusAsync(id, StatusOrdem.Concluida));

        await Servico().AdicionarItemAsync(id, TipoItem.Servico, "Limpeza", 1, 100m);
        var ex = await Assert.ThrowsAsync<RegraNegocioException>(() => Servico().MudarStatusAsync(id, StatusOrdem.Concluida));
        Assert.Contains("diagnóstico", ex.Message);
    }

    [Fact]
    public async Task Ordem_concluida_nao_pode_ser_editada()
    {
        int id = await AbrirOrdem();
        await Servico().MudarStatusAsync(id, StatusOrdem.EmAndamento);
        await Servico().AdicionarItemAsync(id, TipoItem.Servico, "Formatação", 1, 120m);
        await Servico().AtualizarDiagnosticoAsync(id, "Sistema corrompido", 0m);
        await Servico().MudarStatusAsync(id, StatusOrdem.Concluida);

        await Assert.ThrowsAsync<RegraNegocioException>(() =>
            Servico().AdicionarItemAsync(id, TipoItem.Peca, "SSD", 1, 200m));
    }

    [Fact]
    public async Task Desconto_maior_que_subtotal_e_rejeitado()
    {
        int id = await AbrirOrdem();
        await Servico().AdicionarItemAsync(id, TipoItem.Servico, "Diagnóstico", 1, 50m);

        await Assert.ThrowsAsync<RegraNegocioException>(() => Servico().AtualizarDiagnosticoAsync(id, null, 60m));
    }

    [Fact]
    public async Task Busca_por_numero_cliente_ou_equipamento()
    {
        int id = await AbrirOrdem();
        await Servico().AbrirAsync("Carlos", null, "Impressora HP", "Mancha", null);

        Assert.Single(await Servico().ListarAsync(busca: "dell"));
        Assert.Single(await Servico().ListarAsync(busca: "carlos"));
        Assert.Equal(id, (await Servico().ListarAsync(busca: id.ToString())).Single().Id);
    }

    [Fact]
    public void Ordem_com_previsao_vencida_esta_atrasada()
    {
        var o = new OrdemServico { Previsao = Hoje.AddDays(-2), Status = StatusOrdem.EmAndamento };
        Assert.True(o.Atrasada(Hoje));
        o.Status = StatusOrdem.Entregue;
        Assert.False(o.Atrasada(Hoje));
    }

    [Theory]
    [InlineData(StatusOrdem.Aberta, StatusOrdem.EmAndamento, true)]
    [InlineData(StatusOrdem.Aberta, StatusOrdem.Concluida, false)]
    [InlineData(StatusOrdem.AguardandoPeca, StatusOrdem.EmAndamento, true)]
    [InlineData(StatusOrdem.Concluida, StatusOrdem.EmAndamento, true)]
    [InlineData(StatusOrdem.Entregue, StatusOrdem.Cancelada, false)]
    public void Regras_de_transicao(StatusOrdem de, StatusOrdem para, bool permitido) =>
        Assert.Equal(permitido, FluxoStatus.PodeMudar(de, para));
}

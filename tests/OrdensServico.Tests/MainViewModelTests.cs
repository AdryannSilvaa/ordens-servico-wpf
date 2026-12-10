using OrdensServico.Core.Models;
using OrdensServico.Core.Services;
using OrdensServico.Core.ViewModels;
using Xunit;

namespace OrdensServico.Tests;

public class MainViewModelTests : IDisposable
{
    private readonly BancoDeTeste _banco = new();
    private static readonly DateTime Hoje = new(2026, 12, 10);

    private MainViewModel CriarVm() => new(() => new OrdemServicoService(_banco.Novo(), () => Hoje), () => Hoje);

    public void Dispose() => _banco.Dispose();

    [Fact]
    public async Task Abrir_ordem_pela_tela_adiciona_na_lista_e_limpa_o_formulario()
    {
        MainViewModel vm = CriarVm();
        vm.NovoCliente = "Ana";
        vm.NovoEquipamento = "Celular";
        vm.NovoDefeito = "Tela quebrada";

        await vm.AbrirOrdemCommand.ExecuteAsync(null);

        Assert.Single(vm.Ordens);
        Assert.Equal(string.Empty, vm.NovoCliente);
        Assert.False(vm.MensagemDeErro);
        Assert.Equal(1, vm.Resumo!.Abertas);
    }

    [Fact]
    public async Task Erro_de_regra_aparece_como_mensagem_e_nao_como_excecao()
    {
        MainViewModel vm = CriarVm();
        vm.NovoCliente = "Ana"; // falta equipamento e defeito

        await vm.AbrirOrdemCommand.ExecuteAsync(null);

        Assert.True(vm.MensagemDeErro);
        Assert.Contains("equipamento", vm.Mensagem);
        Assert.Empty(vm.Ordens);
    }

    [Fact]
    public async Task Filtro_por_status_atualiza_a_lista()
    {
        var s = new OrdemServicoService(_banco.Novo(), () => Hoje);
        OrdemServico o1 = await s.AbrirAsync("Ana", null, "Celular", "Não carrega", null);
        await new OrdemServicoService(_banco.Novo(), () => Hoje).AbrirAsync("Bruno", null, "Tablet", "Sem som", null);
        await new OrdemServicoService(_banco.Novo(), () => Hoje).MudarStatusAsync(o1.Id, StatusOrdem.EmAndamento);

        MainViewModel vm = CriarVm();
        await vm.CarregarAsync();
        Assert.Equal(2, vm.Ordens.Count);

        vm.FiltroStatus = vm.OpcoesStatus.First(op => op.Valor == StatusOrdem.EmAndamento);
        await vm.CarregarAsync();

        Assert.Equal("Ana", Assert.Single(vm.Ordens).Cliente);
    }
}

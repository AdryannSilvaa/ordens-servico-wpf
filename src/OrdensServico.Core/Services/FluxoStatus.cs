using OrdensServico.Core.Models;

namespace OrdensServico.Core.Services;

/// <summary>Máquina de estados da ordem de serviço: define quais mudanças de status são permitidas.</summary>
public static class FluxoStatus
{
    private static readonly Dictionary<StatusOrdem, StatusOrdem[]> Transicoes = new()
    {
        [StatusOrdem.Aberta] = new[] { StatusOrdem.EmAndamento, StatusOrdem.Cancelada },
        [StatusOrdem.EmAndamento] = new[] { StatusOrdem.AguardandoPeca, StatusOrdem.Concluida, StatusOrdem.Cancelada },
        [StatusOrdem.AguardandoPeca] = new[] { StatusOrdem.EmAndamento, StatusOrdem.Cancelada },
        [StatusOrdem.Concluida] = new[] { StatusOrdem.Entregue, StatusOrdem.EmAndamento },
        [StatusOrdem.Entregue] = Array.Empty<StatusOrdem>(),
        [StatusOrdem.Cancelada] = Array.Empty<StatusOrdem>(),
    };

    public static IReadOnlyList<StatusOrdem> ProximosPermitidos(StatusOrdem atual) => Transicoes[atual];

    public static bool PodeMudar(StatusOrdem de, StatusOrdem para) => Transicoes[de].Contains(para);

    public static bool Finalizada(StatusOrdem s) => s is StatusOrdem.Entregue or StatusOrdem.Cancelada;

    public static string Descricao(StatusOrdem s) => s switch
    {
        StatusOrdem.Aberta => "Aberta",
        StatusOrdem.EmAndamento => "Em andamento",
        StatusOrdem.AguardandoPeca => "Aguardando peça",
        StatusOrdem.Concluida => "Concluída",
        StatusOrdem.Entregue => "Entregue",
        StatusOrdem.Cancelada => "Cancelada",
        _ => s.ToString(),
    };
}

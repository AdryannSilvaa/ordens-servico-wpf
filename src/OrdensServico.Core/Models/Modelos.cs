namespace OrdensServico.Core.Models;

public enum StatusOrdem
{
    Aberta,
    EmAndamento,
    AguardandoPeca,
    Concluida,
    Entregue,
    Cancelada,
}

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public string? Email { get; set; }
    public List<OrdemServico> Ordens { get; set; } = new();
}

public class OrdemServico
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    /// <summary>Equipamento recebido (ex.: "Notebook Dell Inspiron 15").</summary>
    public string Equipamento { get; set; } = string.Empty;
    public string DefeitoRelatado { get; set; } = string.Empty;
    public string? Diagnostico { get; set; }

    public StatusOrdem Status { get; set; } = StatusOrdem.Aberta;
    public DateTime AbertaEm { get; set; } = DateTime.Now;
    public DateTime? ConcluidaEm { get; set; }
    public DateTime? EntregueEm { get; set; }
    public DateTime? Previsao { get; set; }

    public decimal Desconto { get; set; }
    public List<ItemOrdem> Itens { get; set; } = new();
    public List<HistoricoStatus> Historico { get; set; } = new();

    public decimal Subtotal => Itens.Sum(i => i.Total);
    public decimal Total => Math.Max(0, Subtotal - Desconto);

    public bool Atrasada(DateTime agora) =>
        Previsao.HasValue
        && Previsao.Value.Date < agora.Date
        && Status is not (StatusOrdem.Concluida or StatusOrdem.Entregue or StatusOrdem.Cancelada);
}

public enum TipoItem
{
    Servico,
    Peca,
}

public class ItemOrdem
{
    public int Id { get; set; }
    public int OrdemServicoId { get; set; }
    public TipoItem Tipo { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public int Quantidade { get; set; } = 1;
    public decimal ValorUnitario { get; set; }
    public decimal Total => Quantidade * ValorUnitario;
}

public class HistoricoStatus
{
    public int Id { get; set; }
    public int OrdemServicoId { get; set; }
    public StatusOrdem De { get; set; }
    public StatusOrdem Para { get; set; }
    public DateTime Data { get; set; } = DateTime.Now;
    public string? Observacao { get; set; }
}

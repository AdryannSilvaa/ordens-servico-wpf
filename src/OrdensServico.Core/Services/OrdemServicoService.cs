using Microsoft.EntityFrameworkCore;
using OrdensServico.Core.Data;
using OrdensServico.Core.Models;

namespace OrdensServico.Core.Services;

/// <summary>Erro de regra de negócio, exibido ao usuário como mensagem amigável.</summary>
public class RegraNegocioException : Exception
{
    public RegraNegocioException(string mensagem) : base(mensagem) { }
}

public record ResumoPainel(int Abertas, int EmAndamento, int AguardandoPeca, int Concluidas, int Atrasadas, decimal FaturamentoMes);

public class OrdemServicoService
{
    private readonly AppDbContext _db;
    private readonly Func<DateTime> _agora;

    public OrdemServicoService(AppDbContext db, Func<DateTime>? relogio = null)
    {
        _db = db;
        _agora = relogio ?? (() => DateTime.Now);
    }

    // ---------------- Clientes ----------------

    public async Task<Cliente> ObterOuCriarClienteAsync(string nome, string? telefone, string? email)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Informe o nome do cliente.");
        nome = nome.Trim();

        Cliente? existente = await _db.Clientes.FirstOrDefaultAsync(c => c.Nome.ToLower() == nome.ToLower());
        if (existente is not null)
        {
            if (!string.IsNullOrWhiteSpace(telefone)) existente.Telefone = telefone.Trim();
            if (!string.IsNullOrWhiteSpace(email)) existente.Email = email.Trim();
            return existente;
        }

        var cliente = new Cliente { Nome = nome, Telefone = telefone?.Trim(), Email = email?.Trim() };
        _db.Clientes.Add(cliente);
        await _db.SaveChangesAsync();
        return cliente;
    }

    // ---------------- Ordens ----------------

    public async Task<OrdemServico> AbrirAsync(string cliente, string? telefone, string equipamento, string defeito, DateTime? previsao)
    {
        if (string.IsNullOrWhiteSpace(equipamento)) throw new RegraNegocioException("Informe o equipamento.");
        if (string.IsNullOrWhiteSpace(defeito)) throw new RegraNegocioException("Descreva o defeito relatado.");
        if (previsao.HasValue && previsao.Value.Date < _agora().Date)
            throw new RegraNegocioException("A previsão de entrega não pode ser no passado.");

        Cliente c = await ObterOuCriarClienteAsync(cliente, telefone, null);
        var ordem = new OrdemServico
        {
            ClienteId = c.Id,
            Cliente = c,
            Equipamento = equipamento.Trim(),
            DefeitoRelatado = defeito.Trim(),
            Previsao = previsao,
            AbertaEm = _agora(),
        };
        _db.Ordens.Add(ordem);
        await _db.SaveChangesAsync();
        return ordem;
    }

    public Task<OrdemServico?> ObterAsync(int id) =>
        _db.Ordens
            .Include(o => o.Cliente)
            .Include(o => o.Itens)
            .Include(o => o.Historico)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<List<OrdemServico>> ListarAsync(string? busca = null, StatusOrdem? status = null, bool incluirFinalizadas = true)
    {
        IQueryable<OrdemServico> q = _db.Ordens.Include(o => o.Cliente).Include(o => o.Itens);

        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        if (!incluirFinalizadas) q = q.Where(o => o.Status != StatusOrdem.Entregue && o.Status != StatusOrdem.Cancelada);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            string termo = busca.Trim().ToLower();
            bool ehNumero = int.TryParse(termo, out int numero);
            q = q.Where(o =>
                (ehNumero && o.Id == numero) ||
                o.Equipamento.ToLower().Contains(termo) ||
                o.Cliente!.Nome.ToLower().Contains(termo));
        }

        return await q.OrderByDescending(o => o.AbertaEm).ToListAsync();
    }

    public async Task AtualizarDiagnosticoAsync(int ordemId, string? diagnostico, decimal desconto)
    {
        OrdemServico o = await ObterEditavelAsync(ordemId);
        if (desconto < 0) throw new RegraNegocioException("O desconto não pode ser negativo.");
        if (desconto > o.Subtotal) throw new RegraNegocioException("O desconto não pode ser maior que o subtotal.");
        o.Diagnostico = diagnostico?.Trim();
        o.Desconto = desconto;
        await _db.SaveChangesAsync();
    }

    public async Task<ItemOrdem> AdicionarItemAsync(int ordemId, TipoItem tipo, string descricao, int quantidade, decimal valorUnitario)
    {
        OrdemServico o = await ObterEditavelAsync(ordemId);
        if (string.IsNullOrWhiteSpace(descricao)) throw new RegraNegocioException("Informe a descrição do item.");
        if (quantidade <= 0) throw new RegraNegocioException("A quantidade deve ser maior que zero.");
        if (valorUnitario < 0) throw new RegraNegocioException("O valor não pode ser negativo.");

        var item = new ItemOrdem { Tipo = tipo, Descricao = descricao.Trim(), Quantidade = quantidade, ValorUnitario = valorUnitario };
        o.Itens.Add(item);
        await _db.SaveChangesAsync();
        return item;
    }

    public async Task RemoverItemAsync(int ordemId, int itemId)
    {
        OrdemServico o = await ObterEditavelAsync(ordemId);
        ItemOrdem? item = o.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new RegraNegocioException("Item não encontrado.");
        o.Itens.Remove(item);
        if (o.Desconto > o.Subtotal) o.Desconto = o.Subtotal;
        await _db.SaveChangesAsync();
    }

    public async Task MudarStatusAsync(int ordemId, StatusOrdem novo, string? observacao = null)
    {
        OrdemServico o = await ObterAsync(ordemId) ?? throw new RegraNegocioException("Ordem de serviço não encontrada.");

        if (!FluxoStatus.PodeMudar(o.Status, novo))
            throw new RegraNegocioException(
                $"Não é possível mudar de \"{FluxoStatus.Descricao(o.Status)}\" para \"{FluxoStatus.Descricao(novo)}\".");

        if (novo == StatusOrdem.Concluida && o.Itens.Count == 0)
            throw new RegraNegocioException("Adicione ao menos um serviço ou peça antes de concluir a ordem.");

        if (novo == StatusOrdem.Concluida && string.IsNullOrWhiteSpace(o.Diagnostico))
            throw new RegraNegocioException("Registre o diagnóstico antes de concluir a ordem.");

        o.Historico.Add(new HistoricoStatus { De = o.Status, Para = novo, Data = _agora(), Observacao = observacao });
        o.Status = novo;

        if (novo == StatusOrdem.Concluida) o.ConcluidaEm = _agora();
        if (novo == StatusOrdem.EmAndamento) o.ConcluidaEm = null; // reabertura após conclusão
        if (novo == StatusOrdem.Entregue) o.EntregueEm = _agora();

        await _db.SaveChangesAsync();
    }

    public async Task<ResumoPainel> ResumoAsync()
    {
        DateTime agora = _agora();
        List<OrdemServico> todas = await _db.Ordens.Include(o => o.Itens).ToListAsync();
        var inicioMes = new DateTime(agora.Year, agora.Month, 1);

        return new ResumoPainel(
            Abertas: todas.Count(o => o.Status == StatusOrdem.Aberta),
            EmAndamento: todas.Count(o => o.Status == StatusOrdem.EmAndamento),
            AguardandoPeca: todas.Count(o => o.Status == StatusOrdem.AguardandoPeca),
            Concluidas: todas.Count(o => o.Status == StatusOrdem.Concluida),
            Atrasadas: todas.Count(o => o.Atrasada(agora)),
            FaturamentoMes: todas.Where(o => o.Status == StatusOrdem.Entregue && o.EntregueEm >= inicioMes).Sum(o => o.Total));
    }

    private async Task<OrdemServico> ObterEditavelAsync(int ordemId)
    {
        OrdemServico o = await ObterAsync(ordemId) ?? throw new RegraNegocioException("Ordem de serviço não encontrada.");
        if (FluxoStatus.Finalizada(o.Status) || o.Status == StatusOrdem.Concluida)
            throw new RegraNegocioException("Esta ordem não pode mais ser alterada. Reabra-a para editar.");
        return o;
    }
}

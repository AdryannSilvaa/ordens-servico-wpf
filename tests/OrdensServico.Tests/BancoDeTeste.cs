using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OrdensServico.Core.Data;

namespace OrdensServico.Tests;

/// <summary>Banco SQLite em memória compartilhado durante um teste (a conexão precisa ficar aberta).</summary>
public sealed class BancoDeTeste : IDisposable
{
    private readonly SqliteConnection _conexao;
    private readonly DbContextOptions<AppDbContext> _opcoes;

    public BancoDeTeste()
    {
        _conexao = new SqliteConnection("Data Source=:memory:");
        _conexao.Open();
        _opcoes = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexao).Options;
        using var db = Novo();
        db.Database.EnsureCreated();
    }

    public AppDbContext Novo() => new(_opcoes);

    public void Dispose() => _conexao.Dispose();
}

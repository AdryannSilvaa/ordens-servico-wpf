using Microsoft.EntityFrameworkCore;
using OrdensServico.Core.Models;

namespace OrdensServico.Core.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<OrdemServico> Ordens => Set<OrdemServico>();
    public DbSet<ItemOrdem> Itens => Set<ItemOrdem>();
    public DbSet<HistoricoStatus> Historico => Set<HistoricoStatus>();

    /// <summary>Opções para um banco SQLite em arquivo local.</summary>
    public static DbContextOptions<AppDbContext> OpcoesSqlite(string caminhoArquivo) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={caminhoArquivo}")
            .Options;

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Cliente>(e =>
        {
            e.Property(c => c.Nome).HasMaxLength(120).IsRequired();
            e.Property(c => c.Telefone).HasMaxLength(20);
            e.Property(c => c.Email).HasMaxLength(120);
        });

        b.Entity<OrdemServico>(e =>
        {
            e.Property(o => o.Equipamento).HasMaxLength(150).IsRequired();
            e.Property(o => o.DefeitoRelatado).HasMaxLength(1000).IsRequired();
            e.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            // SQLite não tem tipo decimal nativo: armazenamos como double.
            e.Property(o => o.Desconto).HasConversion<double>();
            e.Ignore(o => o.Subtotal);
            e.Ignore(o => o.Total);
            e.HasOne(o => o.Cliente).WithMany(c => c.Ordens).HasForeignKey(o => o.ClienteId);
            e.HasMany(o => o.Itens).WithOne().HasForeignKey(i => i.OrdemServicoId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(o => o.Historico).WithOne().HasForeignKey(h => h.OrdemServicoId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(o => o.Status);
        });

        b.Entity<ItemOrdem>(e =>
        {
            e.Property(i => i.Descricao).HasMaxLength(200).IsRequired();
            e.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(10);
            e.Property(i => i.ValorUnitario).HasConversion<double>();
            e.Ignore(i => i.Total);
        });

        b.Entity<HistoricoStatus>(e =>
        {
            e.Property(h => h.De).HasConversion<string>().HasMaxLength(20);
            e.Property(h => h.Para).HasConversion<string>().HasMaxLength(20);
        });
    }
}

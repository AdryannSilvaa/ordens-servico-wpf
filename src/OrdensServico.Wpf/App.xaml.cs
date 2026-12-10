using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using OrdensServico.Core.Data;
using OrdensServico.Core.Services;
using OrdensServico.Core.ViewModels;

namespace OrdensServico.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Faz os bindings usarem a cultura do Windows (pt-BR: vírgula decimal, datas dd/MM/aaaa).
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        string pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OrdensServico");
        Directory.CreateDirectory(pasta);
        var opcoes = AppDbContext.OpcoesSqlite(Path.Combine(pasta, "ordens.db"));

        using (var db = new AppDbContext(opcoes))
            db.Database.EnsureCreated();

        // Um DbContext novo por operação: evita dados desatualizados no cache do EF.
        var vm = new MainViewModel(() => new OrdemServicoService(new AppDbContext(opcoes)));

        var janela = new MainWindow { DataContext = vm };
        janela.Show();
        _ = vm.CarregarAsync();
    }
}

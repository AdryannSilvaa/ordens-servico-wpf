using System.Windows;

namespace OrdensServico.Wpf;

/// <summary>
/// Code-behind vazio de propósito: toda a lógica da tela fica no MainViewModel (padrão MVVM),
/// o que permite testá-la sem abrir janelas.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }
}

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using OrdensServico.Core.Models;
using OrdensServico.Core.Services;

namespace OrdensServico.Wpf;

public class StatusParaTextoConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is StatusOrdem s ? FluxoStatus.Descricao(s) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class StatusParaCorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string cor = value switch
        {
            StatusOrdem.Aberta => "#5E6C84",
            StatusOrdem.EmAndamento => "#1E66F5",
            StatusOrdem.AguardandoPeca => "#DF8E1D",
            StatusOrdem.Concluida => "#179299",
            StatusOrdem.Entregue => "#40A02B",
            StatusOrdem.Cancelada => "#D20F39",
            _ => "#5E6C84",
        };
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(cor));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public class NuloParaVisivelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

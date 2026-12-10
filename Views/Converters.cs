using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace EntradaBuscaLegal.Views;

/// <summary>Converte "verdadeiro" em Visible. Passe ConverterParameter="Inverter" para o contrário.
/// Aceita bool, string (não vazia), número (&gt; 0), coleção (com itens) ou objeto (não nulo).</summary>
public sealed class VisibilidadeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var verdadeiro = value switch
        {
            null => false,
            bool b => b,
            string s => !string.IsNullOrWhiteSpace(s),
            int i => i > 0,
            ICollection c => c.Count > 0,
            _ => true,
        };
        if (parameter is "Inverter") verdadeiro = !verdadeiro;
        return verdadeiro ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class MaiusculasConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value?.ToString() ?? "").ToUpper(new CultureInfo("pt-BR"));

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class InverterBool : IValueConverter
{
    public static readonly InverterBool Instancia = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

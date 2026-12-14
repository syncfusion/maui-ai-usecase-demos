using System.Globalization;

namespace AIDispatchLoadPlanner.Converters;

/// <summary>True when the bound text is not empty. Used to show inline validation messages.</summary>
public sealed class StringNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string s && s.Length > 0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

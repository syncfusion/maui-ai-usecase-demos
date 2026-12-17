using System.Globalization;

namespace AIMapVisualization.Converters;

/// <summary>Turns a hex color string such as "#16A34A" into a <see cref="Color"/>, or a <see cref="SolidColorBrush"/> when a Brush is expected.</summary>
public sealed class HexColorConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		if (value is not string hex || !Color.TryParse(hex, out Color? color))
		{
			return null;
		}

		return typeof(Brush).IsAssignableFrom(targetType) ? new SolidColorBrush(color) : color;
	}

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}

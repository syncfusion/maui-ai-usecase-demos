using System.Globalization;
using GeoServiceAvailability.Models;
using GeoServiceAvailability.Services;

namespace GeoServiceAvailability.Converters;

/// <summary>Maps an <see cref="AvailabilityLevel"/> to a palette color. ConverterParameter: "Badge" (badge background) or "BadgeText"; default is the shape fill.</summary>
public sealed class AvailabilityColorConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		AvailabilityLevel level = value is AvailabilityLevel l ? l : AvailabilityLevel.None;
		return (parameter as string) switch
		{
			"Badge" => AvailabilityPalette.GetBadgeBackground(level),
			"BadgeText" => AvailabilityPalette.GetBadgeText(level),
			_ => AvailabilityPalette.GetFill(level)
		};
	}

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}

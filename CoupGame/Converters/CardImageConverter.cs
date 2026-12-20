using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace CoupGame.Converters
{
    public class CardImageConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string? card = value as string;

            if (string.IsNullOrWhiteSpace(card))
            {
                return null;
            }

            return ImageSource.FromFile(CardCatalog.ImageFile(card));
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}

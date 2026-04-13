using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Nastiks.Helpers
{
    public sealed class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var inverted = !(value is bool booleanValue && booleanValue);

            if (targetType == typeof(Visibility))
            {
                return inverted ? Visibility.Visible : Visibility.Collapsed;
            }

            return inverted;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                return visibility != Visibility.Visible;
            }

            if (value is bool booleanValue)
            {
                return !booleanValue;
            }

            return DependencyProperty.UnsetValue;
        }
    }
}

using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Nastiks.Helpers
{
    public sealed class StatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = (value ?? string.Empty).ToString();
            switch (status)
            {
                case Catalogs.RequestStatusCompleted:
                    return Brushes.DarkGreen;
                case Catalogs.RequestStatusRejected:
                    return Brushes.DarkRed;
                case Catalogs.RequestStatusAccepted:
                case Catalogs.RequestStatusInProgress:
                case Catalogs.RequestStatusWaiting:
                    return Brushes.DarkGoldenrod;
                default:
                    return Brushes.DimGray;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}

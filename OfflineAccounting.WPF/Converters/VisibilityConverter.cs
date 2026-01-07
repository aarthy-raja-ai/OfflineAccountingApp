using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace OfflineAccounting.WPF.Converters
{
    public class VisibilityConverter : IValueConverter
    {
        public bool IsInverse { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return IsInverse ? Visibility.Visible : Visibility.Collapsed;

            bool boolValue = false;
            if (value is bool b)
            {
                boolValue = b;
            }
            else if (value is int i)
            {
                boolValue = i > 0;
            }
            else if (value is decimal d)
            {
                boolValue = d > 0;
            }
            else if (value is string s)
            {
                boolValue = !string.IsNullOrEmpty(s);
            }

            bool inverse = IsInverse || (parameter != null && parameter.ToString() == "Inverse");

            if (inverse)
                boolValue = !boolValue;

            return boolValue ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

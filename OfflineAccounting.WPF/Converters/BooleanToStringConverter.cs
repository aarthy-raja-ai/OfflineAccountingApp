using System;
using System.Globalization;
using System.Windows.Data;

namespace OfflineAccounting.WPF.Converters
{
    public class BooleanToStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isEditing && isEditing)
            {
                return "Edit Details";
            }
            return "Add New";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

using System;
using System.Globalization;
using System.Windows.Data;

namespace NightfarerTool.Converters
{
    public class BoolToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var isOn = value is true;
            var options = (parameter as string)?.Split('|');
            if (options is not { Length: 2 }) return value?.ToString();
            return isOn ? options[1] : options[0];
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
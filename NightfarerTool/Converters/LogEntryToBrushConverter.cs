// 

using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using NightfarerTool.Models;

namespace NightfarerTool.Converters;

public class LogEntryToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is EventLogEntry entry)
        {
            return entry.Value ? (Brush)new BrushConverter().ConvertFrom("#3DBE5A") : (Brush)new BrushConverter().ConvertFrom("#E8453C"); 
        }
        
        return Brushes.Black;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
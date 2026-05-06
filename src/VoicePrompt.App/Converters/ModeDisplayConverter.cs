using System.Globalization;
using System.Windows.Data;
using VoicePrompt.Core.Models;

namespace VoicePrompt.App.Converters;

public class ModeDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RewriteMode mode)
            return mode.GetDisplayName();
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

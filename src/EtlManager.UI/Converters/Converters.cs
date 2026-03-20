using EtlManager.Core.Enums;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace EtlManager.UI.Converters;

/// <summary>
/// Central collection of WPF value converters for the ETL Manager UI.
/// </summary>

[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => v is Visibility.Visible;
}

[ValueConversion(typeof(bool), typeof(Visibility))]
public class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => v is Visibility.Collapsed;
}

[ValueConversion(typeof(object), typeof(Visibility))]
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var inverse = p?.ToString() == "Inverse";
        var isNull = value is null;
        return (isNull ^ inverse) ? Visibility.Collapsed : Visibility.Visible;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => Binding.DoNothing;
}

[ValueConversion(typeof(string), typeof(bool))]
public class StringToBoolConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => !string.IsNullOrWhiteSpace(value?.ToString());
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => Binding.DoNothing;
}

[ValueConversion(typeof(string), typeof(Visibility))]
public class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => string.IsNullOrWhiteSpace(value?.ToString()) ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => Binding.DoNothing;
}

[ValueConversion(typeof(int), typeof(Visibility))]
public class IntToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        if (p != null && int.TryParse(p.ToString(), out var target))
            return value is int i && i == target ? Visibility.Visible : Visibility.Collapsed;
        return value is int count && count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(int), typeof(int))]
public class AddOneConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is int i ? i + 1 : 1;
    public object ConvertBack(object v, Type t, object p, CultureInfo c)
        => value is int i ? i - 1 : 0;
}

[ValueConversion(typeof(ExecutionStatus), typeof(string))]
public class ExecutionStatusToIconConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        ExecutionStatus.Completed => "CheckCircle",
        ExecutionStatus.Failed => "AlertCircle",
        ExecutionStatus.Running => "PlayCircle",
        ExecutionStatus.Cancelled => "Cancel",
        _ => "CircleOutline"
    };
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(ExecutionStatus), typeof(Brush))]
public class ExecutionStatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        ExecutionStatus.Completed => new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50)),
        ExecutionStatus.Failed => new SolidColorBrush(Color.FromRgb(0xF4, 0x43, 0x36)),
        ExecutionStatus.Running => new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3)),
        ExecutionStatus.Cancelled => new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)),
        _ => new SolidColorBrush(Colors.Gray)
    };
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(TimeSpan?), typeof(string))]
public class TimeSpanToStringConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        if (value is TimeSpan ts)
            return ts.TotalMinutes >= 1 ? $"{(int)ts.TotalMinutes}m {ts.Seconds}s" : $"{ts.Seconds}s";
        return "-";
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(object), typeof(string))]
public class NullToIconConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split('|') ?? new[] { "Check", "Close" };
        return value is null ? parts[1] : parts[0];
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(object), typeof(Brush))]
public class NullToColorConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split('|') ?? new[] { "#4CAF50", "#9E9E9E" };
        var hex = value is null ? parts[1] : parts[0];
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(int), typeof(Brush))]
public class IntToColorConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split('|') ?? new[] { "#4CAF50", "#9E9E9E" };
        var hex = value is int i && i > 0 ? parts[0] : parts[1];
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(bool), typeof(double))]
public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? 1.0 : 0.5;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(bool), typeof(FontWeight))]
public class BoolToFontWeightConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? FontWeights.SemiBold : FontWeights.Normal;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(string), typeof(string))]
public class NameToSlugConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value?.ToString()?.Replace(" ", "-").ToLower() ?? "project";
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(Enum), typeof(bool))]
public class EnumToBoolConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value?.ToString() == p?.ToString();
    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => value is true ? Enum.Parse(t, p?.ToString()!) : Binding.DoNothing;
}

[ValueConversion(typeof(Enum), typeof(Visibility))]
public class EnumToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value?.ToString() == p?.ToString() ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>Multi-converter: converts a bool and two icons into the result icon.</summary>
public class BoolToIconConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split('|') ?? new[] { "Check", "Close" };
        return value is true ? parts[0] : parts[1];
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

/// <summary>Converts a bool to a width value. ConverterParameter="200:48" → true=200, false=48.</summary>
public class BoolToWidthConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split(':') ?? new[] { "200", "56" };
        return value is true
            ? new GridLength(double.Parse(parts[0]))
            : new GridLength(double.Parse(parts[1]));
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

public class BoolToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        var parts = p?.ToString()?.Split('|') ?? new[] { "Primary", "Transparent" };
        // For simplicity just return the key string; styling handles the rest
        return value is true ? parts[0] : parts[1];
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

using Microsoft.Maui.Controls;
using System;
using System.Globalization;

namespace App.Converters
{
    /// <summary>
    /// Converte bool para bool invertido
    /// </summary>
    public class InvertedBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
                return !boolValue;
            return false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
                return !boolValue;
            return false;
        }
    }

    /// <summary>
    /// Converte string para bool (true se não vazia)
    /// </summary>
    public class StringToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var stringValue = value?.ToString() ?? "";
            var inverted = parameter?.ToString()?.Equals("Inverted", StringComparison.OrdinalIgnoreCase) == true;
            
            var result = !string.IsNullOrWhiteSpace(stringValue);
            return inverted ? !result : result;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converte int para bool (true se > 0)
    /// </summary>
    public class IntToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int intValue)
                return intValue > 0;
            return false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converte decimal para string formatada como moeda
    /// </summary>
    public class DecimalToCurrencyConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is decimal decimalValue)
                return $"R$ {decimalValue:F2}";
            return "R$ 0,00";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var stringValue = value?.ToString()?.Replace("R$", "").Replace(" ", "").Replace(",", ".");
            if (decimal.TryParse(stringValue, out var result))
                return result;
            return 0m;
        }
    }

    /// <summary>
    /// Converte DateTime para string formatada
    /// </summary>
    public class DateTimeToStringConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is DateTime dateTime)
            {
                var format = parameter?.ToString() ?? "dd/MM/yyyy HH:mm";
                return dateTime.ToString(format);
            }
            return "";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (DateTime.TryParse(value?.ToString(), out var result))
                return result;
            return DateTime.MinValue;
        }
    }

    /// <summary>
    /// Converte object para bool (true se não null)
    /// </summary>
    public class ObjectToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var inverted = parameter?.ToString()?.Equals("Inverted", StringComparison.OrdinalIgnoreCase) == true;
            var result = value != null;
            return inverted ? !result : result;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converte collection count para bool (true se > 0)
    /// </summary>
    public class CollectionToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is System.Collections.ICollection collection)
                return collection.Count > 0;
            return false;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

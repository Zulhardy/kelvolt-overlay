using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Wv2Overlay.Ui
{
    /// <summary>Multiplies the window's UI scale by the design-time size passed as ConverterParameter.</summary>
    public sealed class ScaleToDoubleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            (double)value * double.Parse((string)parameter, CultureInfo.InvariantCulture);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public sealed class ScaleToCornerRadiusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            new CornerRadius((double)value * double.Parse((string)parameter, CultureInfo.InvariantCulture));

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    public sealed class ScaleToThicknessConverter : IValueConverter
    {
        /// <summary>Parameter "h,v" gives horizontal and vertical design margins; "left,top,right,bottom" one for each side.</summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var parts = ((string)parameter).Split(',');
            double s = (double)value;
            double h = double.Parse(parts[0], CultureInfo.InvariantCulture) * s;
            double v = double.Parse(parts[1], CultureInfo.InvariantCulture) * s;
            if (parts.Length == 4) return new Thickness(h, v, double.Parse(parts[2], CultureInfo.InvariantCulture) * s, double.Parse(parts[3], CultureInfo.InvariantCulture) * s);
            return new Thickness(h, v, h, v);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}

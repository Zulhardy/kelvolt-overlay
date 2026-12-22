using System;
using System.Globalization;
using System.Windows.Data;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The text sizes every box shares, whatever its size or design, on a box <see cref="BoxHeight"/> units high. Text a box is too narrow for shrinks to fit.
    /// </summary>
    public static class BoxText
    {
        public const double BoxHeight = 104, Title = 17, Value = 26, Caption = 12;

        /// <summary>The widest a pin's title and current may be drawn, per unit of its width, so six pins in a row all get the same size with room at the sides.</summary>
        public const double PinTitlePerWidth = 0.29, PinValuePerWidth = 0.36;

        /// <summary>A text size for a box this big; <paramref name="perWidth"/> 0 means the width does not matter.</summary>
        public static double Fit(double size, double height, double width, double perWidth) =>
            Math.Max(1, Math.Min(size * height / BoxHeight, perWidth > 0 && width > 0 ? width * perWidth : double.PositiveInfinity));
    }

    /// <summary>Turns a box's actual height and width into one of the <see cref="BoxText"/> sizes.</summary>
    public sealed class BoxTextConverter : IMultiValueConverter
    {
        public double Size { get; set; }
        public double PerWidth { get; set; }

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
            BoxText.Fit(Size, values[0] is double h ? h : 0, values[1] is double w ? w : 0, PerWidth);

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}

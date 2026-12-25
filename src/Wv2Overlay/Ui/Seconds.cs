using System;
using System.Globalization;
using System.Windows.Data;

namespace Wv2Overlay.Ui
{
    /// <summary>A number of seconds in words, for the settings: "1 second", "0.5 seconds".</summary>
    public sealed class Seconds : IValueConverter
    {
        public static string Text(double seconds)
        {
            string number = seconds.ToString("0.#", CultureInfo.CurrentCulture);
            return number == "1" ? "1 second" : number + " seconds";
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is double seconds ? Text(seconds) : "";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}

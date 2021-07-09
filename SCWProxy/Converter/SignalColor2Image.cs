using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media;

namespace SCWProxy.Converter
{
    public class SignalColor2Image : IValueConverter
    {
        public SignalColor2Image()
        {
            GreenContent = "True";
            RedContent = "False";
            NullContent = "No Value";
        }

        public object GreenContent { get; set; }
        public object RedContent { get; set; }
        public object NullContent { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
                return NullContent;

            SignalColor color = (SignalColor)value;

            if (color == SignalColor.Signal_Green)
                return GreenContent;
            else 
                return RedContent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

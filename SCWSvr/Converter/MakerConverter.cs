using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace SCWSvr.Converter
{
    public class MakerConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string str = (string)value;
            switch(str)
            {
                case "001":
                    return "서경산업";
                case "002":
                    return "인콘";
                case "003":
                    return "트루엔";
                case "004":
                    return "한화테크윈";
                case "005":
                    return "쿠도";
                case "006":
                    return "포스테크";
                case "007":
                    return "라이브시큐";
                case "008":
                    return "동양200만";
                case "009":
                    return "동양400만";
                case "010":
                    return "패스넷";
                case "011":
                    return "뉴코리아";
                case "012":
                    return "본사업";
                case "013":
                    return "알리자";
                case "014":
                    return "컴파일테크놀러지";
                case "015":
                    return "아이브스";
                case "016":
                    return "삼성전자";
                case "017":
                    return "대한계전";
                case "018":
                    return "우담라이팅";
                case "019":
                    return "한국전기교통";
                default:
                    return "unknown";
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

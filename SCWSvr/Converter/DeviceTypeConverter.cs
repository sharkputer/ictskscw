using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace SCWSvr.Converter
{
    public class DeviceTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string str = (string)value;
            switch(str)
            {
                case "001":
                    return "회전카메라";
                case "002":
                    return "고정카메라";
                case "003":
                    return "IP비상벨";
                case "004":
                    return "아날로그비상벨";
                case "005":
                    return "장애관리제어기";
                case "006":
                    return "전광판";
                case "007":
                    return "보조카메라";
                case "008":
                    return "음성안내보조장치";
                case "009":
                    return "오디오아웃";
                case "010":
                    return "로고젝터";
                case "011":
                    return "바닥신호등";
                case "012":
                    return "활주로조명";
                case "013":
                    return "양방향보안등";
                case "014":
                    return "앰프";
                case "015":
                    return "폴대";
                case "016":
                    return "시트지";
                case "017":
                    return "집중조명";
                case "018":
                    return "도로표지명";
                case "019":
                    return "DFS카메라";
                case "020":
                    return "DFS전광판";
                case "021":
                    return "세로형전광판";
                case "022":
                    return "외부전광판";
                case "023":
                    return "횡단보도검지카메라";
                case "024":
                    return "횡단보도대기영역검지카메라";
                case "025":
                    return "무비라이트";
                case "026":
                    return "레이더";
                case "027":
                    return "신호제어기(TCP)";
                case "028":
                    return "신호연계모듈(B1)";
                case "029":
                    return "로라컨버터";
                case "030":
                    return "신호제어기(시리얼타입)";
                case "031":
                    return "신호연계모듈(서경산업)";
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

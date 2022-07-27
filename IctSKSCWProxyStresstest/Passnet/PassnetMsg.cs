using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IctSKSCWProxyStresstest.Passnet
{
    public static class PassnetMsg
    {
        readonly static string RedSignStr = "rd";
        readonly static string GreenSignStr = "gn";

        public static string RedSign(string ip)
        {
            return MakeSign(RedSignStr, ip);
        }

        public static string GreenSign(string ip)
        {
            return MakeSign(GreenSignStr, ip);
        }

        static string MakeSign(string Sign, string ip)
        {
            string msg = "";

            string[] ips = ip.Split('.');
            string ipzero = string.Format("{0:D3}.{1:D3}.{2:D3}.{3:D3}", ips[0], ips[1], ips[2], ips[3]);

            String strDate = DateTime.Now.ToString("ss");
            strDate += DateTime.Now.ToString("mm");
            strDate += DateTime.Now.ToString("HH");
            strDate += ((int)DateTime.Now.DayOfWeek).ToString("D2");
            strDate += DateTime.Now.ToString("dd");
            strDate += DateTime.Now.ToString("MM");
            strDate += DateTime.Now.ToString("yy");

            msg = $",ip,{ipzero},rpcs,cs,{Sign},ts,{strDate}00,";

            int checkSum = 0;
            foreach (char c in msg)
            {
                checkSum += Convert.ToInt32(c);
            }

            string strchecksum = string.Format("{0:X4}", checkSum);

            msg = $"start{msg}{strchecksum},end\r\n";

            return msg;
        }

    }
}

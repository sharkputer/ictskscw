using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IctSKSCWProxyStresstest.B1
{
    public static class B1Msg
    {
        public static byte[] RedSign()
        {
            return MakeSign(true, false, false, false);
        }

        public static byte[] GreenSign()
        {
            return MakeSign(false, false, false, true);
        }

        static byte[] MakeSign(bool red, bool yellow, bool leftturn, bool green)
        {
            byte[] buf = new byte[11];

            buf[0] = 0x54; // T
            buf[1] = 0x53; // S
            buf[2] = 0x30; // 0
            buf[3] = 0x31; // 1
            buf[4] = 0x3D; // =
            buf[5] = (byte)(red ? 0x31 : 0x30);
            buf[6] = (byte)(yellow ? 0x31 : 0x30);
            buf[7] = (byte)(leftturn ? 0x31 : 0x30);
            buf[8] = (byte)(green ? 0x31 : 0x30);
            buf[9] = 0x0D; // Carriage Return
            buf[10] = 0x0A; // Line Feed

            return buf;
        }
    }
}

using IctSkCommon.Utils;
using IctSkNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWProxy.Model
{
    public class AdtronicInfo
    {
        TCPConnector Client = null;
        private byte[] RecvBuf = new byte[65535];
        private int BufLastPoses = 0;

        public string IpAdress { get; set; }
        public int Port { get; set; }

        public AdtronicInfo(string ip, int port)
        {
            IpAdress = ip;
            Port = port;

            Client = new TCPConnector();
            Client.OnConnectedCallback += OnConnected;
            Client.OnDisconnectCallback += OnDisconnected;
            Client.OnSendCallback += OnSend;
            Client.OnRecvCallback += OnRecv;

            Connect();
        }

        public void Connect()
        {
            Client.Connect(IpAdress, Port);
        }

        public void Close()
        {
            Client.Close();
        }

        public void SendData(byte[] data)
        {
            if (!Client.IsConnected)
            {
                LogFile.WriteLog($"LED IP : {IpAdress}, Port : {Port} SendData Error : IsConnected : {Client.IsConnected}");
            }

            Client.Send(data, 0, data.Length);
        }

        private void OnRecv(byte[] buf, int offset, int length)
        {
            try
            {
                Buffer.BlockCopy(buf, 0, RecvBuf, BufLastPoses, buf.Length);
                BufLastPoses += buf.Length;

                byte[] checkdata = new byte[3];
                checkdata[0] = 0x02; // STX
                checkdata[1] = (8 >> 8); // (len >> 8);
                checkdata[2] = 8; // len

                int pos = BytePatternSearch(RecvBuf, checkdata);
                if ((pos != -1) &&
                    ((pos + 8) <= RecvBuf.Length))
                {
                    byte[] resDataset = new byte[8];
                    Buffer.BlockCopy(RecvBuf, pos, resDataset, 0, 8);

                    if ((resDataset[4] == (byte)'O') &&
                        (resDataset[5] == (byte)'K'))
                    {
                        LogFile.WriteLog($"LED TCP Client Receive Success");
                    }

                    // 데이터 지우기
                    byte[] tempdata = new byte[RecvBuf.Length];
                    Array.Clear(tempdata, 0, tempdata.Length);
                    Buffer.BlockCopy(RecvBuf, pos + 8, tempdata, 0, RecvBuf.Length - (pos + 8));

                    Array.Clear(RecvBuf, 0, RecvBuf.Length);
                    Buffer.BlockCopy(tempdata, 0, RecvBuf, 0, tempdata.Length);
                    BufLastPoses -= (pos + 8);
                }
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"LED IP : {IpAdress}, Port : {Port} Recv Error : (Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
            }

           
        }

        private void OnSend(bool IsSend)
        {
            LogFile.WriteLog($"LED IP : {IpAdress}, Port : {Port} IsSend : {IsSend}");
        }

        private void OnDisconnected(bool IsDisconnected)
        {
            LogFile.WriteLog($"LED IP : {IpAdress}, Port : {Port} IsDisconnected : {IsDisconnected}");
        }

        private void OnConnected(bool IsConnected)
        {
            LogFile.WriteLog($"LED IP : {IpAdress}, Port : {Port} IsConnected : {IsConnected}");
        }

        public static int BytePatternSearch(byte[] src, byte[] pattern)
        {
            int maxFirstCharSlot = src.Length - pattern.Length + 1;
            for (int i = 0; i < maxFirstCharSlot; i++)
            {
                if (src[i] != pattern[0]) // compare only first byte
                    continue;

                // found a match on first byte, now try to match rest of the pattern
                for (int j = pattern.Length - 1; j >= 1; j--)
                {
                    if (src[i + j] != pattern[j]) break;
                    if (j == 1) return i;
                }
            }
            return -1;
        }
    }
}

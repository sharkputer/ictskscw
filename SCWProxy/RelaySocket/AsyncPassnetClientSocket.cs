using IctSkCommon.Utils;
using log4net;
using Newtonsoft.Json.Linq;
using SCWProxy.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace SCWProxy.RelaySocket
{
    /// <summary>
    /// 클라이언트용 바이트 데이터 수신 딜리게이트
    /// </summary>
    /// <param name="sock"></param>
    /// <param name="data"></param>
    /// <param name="nLen"></param>
    public delegate void DelReceiveData(AsyncPassnetClientSocket sock, byte[] data, int nLen);

    /// <summary>
    /// 클라이언트용 연결종료 딜리게이트
    /// </summary>
    /// <param name="sock"></param>
    public delegate void DelDisconnect(AsyncPassnetClientSocket sock);


    public class AsyncPassnetClientSocket
    {
        private readonly ILog log = LogManager.GetLogger(typeof(AsyncPassnetClientSocket));

        #region [ Delegate ]
        public event DelReceiveData OnReceiveData = null;
        public event DelDisconnect OnDisconnect = null;

        #endregion

        #region [ Field ]
        private AsyncPassnetServerSocket serverSocket;
        private Socket clientSocket;

        public EndPoint endPoint { set; get; }

        public string IP { set; get; }
        public int Port { set; get; }

        private byte[] BufferData = new byte[512 * 1024];

        public String mRecvData { set; get; }
        /// <summary>
        /// 접속 여부
        /// </summary>
        public bool Connected
        {
            get {  return clientSocket.Connected; }
        }
        
        #endregion


        /// <summary>
        /// 서버 클래스와 연결된 클라이언트 정보 전달하여 인스턴스 생성
        /// </summary>
        /// <param name="server"></param>
        /// <param name="client"></param>
        public AsyncPassnetClientSocket(AsyncPassnetServerSocket server, Socket client)
        {
            mRecvData = "";

            this.serverSocket = server;
            this.clientSocket = client;
            endPoint = client.RemoteEndPoint;

            IPEndPoint ipEndPoint = client.RemoteEndPoint as IPEndPoint;
            IP = ipEndPoint.Address.ToString();
            Port = ipEndPoint.Port;

            clientSocket.NoDelay = true;

            this.OnReceiveData += AsyncRelayClientSocket_OnReceiveData;

            // 수신 대기
            clientSocket.BeginReceive(BufferData, 0, BufferData.Length, SocketFlags.None, new AsyncCallback(DataReceived), null);
        }

        //==============================================================================
        // [2020-11-23, By Pointor] - 실제 데이터 수신부
        //==============================================================================
        private void AsyncRelayClientSocket_OnReceiveData(AsyncPassnetClientSocket sock, byte[] data, int nLen)
        {
            if(mRecvData.Contains("end"))
            {
                LogFile.WriteLog($"[{IP}] => " + mRecvData);

                ProcData(mRecvData);

                mRecvData = "";
            }
        }

        private void ProcData(String strData)
        {
            strData = strData.Replace(" ", "");

            LogFile.WriteLog($"[{IP}] => " + strData);

            int start= strData.IndexOf("start", 0);
            int end = strData.IndexOf("end", 0);

            if (start < 0 || end < 0)
            {
                LogFile.WriteLog($"[{IP}] => 데이터가 올바르지 않아 명령이 무시됩니다.");
                return;
            }

            String orgData = strData.Substring(start, (end-start));

            String[] items = strData.Split(new Char[] { ',' });

            if(items[0] == "start")
            {
                String command = items[3];

                if(command == "rpcs")
                {
                    ProcChangeSignalAsync(items);
                    SendResponse("akcs");
                }
                else if (command == "rppn")
                {
                    ProcPeopleCount(items);
                    SendResponse("akpn");
                }
                else if(command == "rpuc")
                {
                    ProcUnauthorizedCrossing(items);
                    SendResponse("akuc");
                }
            }
        }

        private int SendData(String strData, int nLen)
        {
            Byte[] sendData = Encoding.Default.GetBytes(strData);

            try
            {
                return clientSocket.Send(sendData);
            }
            catch
            {
                Close();
                return -1;
            }
        }

        private void SendResponse(String strCommand)
        {
            string IP = IctSkCommon.Utils.IctSkUtils.GetMyIP();

            String[] ips = IP.Split(new Char[] { '.' });
            IP = String.Format("{0:###}.{1:###}.{2:###}.{3:###}", ips[0], ips[1], ips[2], ips[3]);

            String strDate = DateTime.Now.ToString("ss");
            strDate += DateTime.Now.ToString("mm");
            strDate += DateTime.Now.ToString("HH");
            strDate += ((int)DateTime.Now.DayOfWeek).ToString("D2");
            strDate += DateTime.Now.ToString("dd");
            strDate += DateTime.Now.ToString("MM");
            strDate += DateTime.Now.ToString("yy");

            String strTmpPakcet = $",akrd,ip,{IP},{strCommand},ts,{strDate}00,sr,00,";

            int checkSum = 0;
            foreach(char c in strTmpPakcet)
            {
                checkSum += Convert.ToInt32(c);
            }

            String strCheckSum = String.Format("{0:X4}", checkSum);

            String strPacket = "start" + strTmpPakcet + strCheckSum + ",end\r\n";
            int nSendLen = 0;
            nSendLen = this.SendData(strPacket, strPacket.Length);

            if (nSendLen > 0)
            {
                LogFile.WriteLog($"Response Success : {strPacket}, - {nSendLen}");
            }
            else
            {
                LogFile.WriteLog($"Response Failed : {strPacket}, - {nSendLen}");
            }
        }

        
        public async Task ProcChangeSignalAsync(String[] items)
        {
            String ip = items[2];
            String [] ips = ip.Split(new char[] { '.' });

            ip = String.Format("{0:D2}.{1:D2}.{2:D2}.{3:D2}",
                Convert.ToInt32(ips[0]),
                Convert.ToInt32(ips[1]),
                Convert.ToInt32(ips[2]),
                Convert.ToInt32(ips[3]));

            SignalColor color = SignalColor.Signal_Red;

            if (items[5] == "rd")
                color = SignalColor.Signal_Red;
            else if (items[5] == "gn")
                color = SignalColor.Signal_Green;
            else
            {
                LogFile.WriteLog($"[{ip}] 처리 하지 않는 신호 => {items[4]} ");
                return;
            }

            foreach (SiteInfo s in GlobalVariable.Instance.Sites)
            {
                // 사이트 찾기
                if (s.FindDevByIP(ip) != null)
                {
                    s.SignalChange(color);
                }
            }
        }


        public void ProcPeopleCount(String[] items)
        {
            // 아무일도 하지 않음
        }

        public void ProcUnauthorizedCrossing(String[] items)
        {
            String ip = items[2];
            String[] ips = ip.Split(new char[] { '.' });

            ip = String.Format("{0:D2}.{1:D2}.{2:D2}.{3:D2}",
                Convert.ToInt32(ips[0]),
                Convert.ToInt32(ips[1]),
                Convert.ToInt32(ips[2]),
                Convert.ToInt32(ips[3]));

            foreach (SiteInfo s in GlobalVariable.Instance.Sites)
            {
                // 사이트 찾기
                if (s.FindDevByIP(ip) != null)
                {
                    s.UnauthorizedCrossing(ip);
                }
            }
        }

        /// <summary>
        /// 데이터 수신
        /// </summary>
        /// <param name="arg"></param>
        protected void DataReceived(IAsyncResult arg)
        {
            //데이터 읽고 분석
            int CommandSize = 0;
            try
            {
                CommandSize = clientSocket.EndReceive(arg);
            }
            catch
            {
                LogFile.WriteLog($"[{IP}] clientSocket.EndReceive() exception!!");
                Close();
                return;
            }

            try
            {

                //클라이언트 접속 끊어지면 0이다.
                if (CommandSize == 0)
                {
                    Close();
                    return;
                }

                //수신 받은 데이터 
                string receiveData = Encoding.Default.GetString(BufferData, 0, CommandSize);
                mRecvData += receiveData;

                if (OnReceiveData != null)
                    OnReceiveData(this, BufferData, CommandSize);
                
                // 다시 수신 대기
                clientSocket.BeginReceive(BufferData, 0, BufferData.Length, SocketFlags.None, new AsyncCallback(DataReceived), null);
            }
            catch
            {
                LogFile.WriteLog($"[{IP}] - Recv Error");
                Close();
                return;
            }
        }

        /// <summary>
        /// 클라이언트 데이터 전송
        /// </summary>
        /// <param name="data"></param>
        public void Send(byte[] data)
        {
            if (data == null || data.Length == 0)
                return;
            try
            {
                clientSocket.Send(data);
            }
            catch
            {
                LogFile.WriteLog($"[{IP}] - SendError!!");
                Close();
                return;
            }
        }

        /// <summary>
        /// 종료, 서버측에서 Disconnect() 클라이언트에선 Close()
        /// RemoveClient 무한루프 문제 처리
        /// </summary>
        protected void Close()
        {
            LogFile.WriteLog($"[{IP}] - Close");
            serverSocket.RemoveClient(this);
        }

        /// <summary>
        /// 종료
        /// </summary>
        public void Disconnect()
        {
            LogFile.WriteLog($"[{IP}] - Disconnect");

            if (clientSocket == null) return;

            if (clientSocket != null && clientSocket.Connected)
                clientSocket.Close();

            clientSocket = null;

            if (OnDisconnect != null)
                OnDisconnect(this);

        }
    }
}

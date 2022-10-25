using IctSkCommon;
using IctSkCommon.Tcp;
using IctSKSCWProxyStresstest.B1;
using IctSKSCWProxyStresstest.Passnet;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IctSKSCWProxyStresstest.Model
{
    public class SiteInfo : Notifier
    {
        public String SiteID { set; get; }
        public String SiteName { set; get; }
        public int ServerId { set; get; }
        public String SiteDesc { set; get; }
        public String IconSource { set; get; }

        // Ext
        public String SigugunCode { set; get; }
        public String DongCode { set; get; }

        public String Title { set; get; }

        private SignalColor _SigColor;
        public SignalColor SigColor
        {
            set { _SigColor = value; OnPropertyChanged("SigColor"); }
            get { return _SigColor; }
        }

        private String _OperMsg;
        public String OperMsg
        {
            set { _OperMsg = value; OnPropertyChanged("OperMsg"); }
            get { return _OperMsg; }
        }

        public ObservableCollection<DeviceInfo> DeviceList { set; get; }

        ServerInfo _ProxySvr = null;
        ServerInfo ProxySvr
        {
            get
            {
                return _ProxySvr ?? (_ProxySvr = GlobalVariable.Instance.SCWProxySvr);
            }
        }

        public SiteInfo()
        {
            SiteID = "";
            SiteName = "";
            ServerId = 0;
            SiteDesc = "";

            Title = "";
            OperMsg = "준비중입니다.";

            //IconSource = "/SCWProxy;component/images/folder_32x32.png";
            SigColor = SignalColor.Signal_Unknown;

            DeviceList = new ObservableCollection<DeviceInfo>();
        }

        public DeviceInfo FindDevByIP(String ip)
        {
            if (DeviceList == null)
                return null;

            return DeviceList.FirstOrDefault(x => x.IP == ip);
        }



        public void StartTest()
        {
            bool loopend = false;

            foreach (DeviceInfo dev in DeviceList)
            {
                switch(dev.DevType)
                {
                    case "008":
                        {
                            RunPassnet(dev);
                            loopend = true;
                            break;
                        }
                    case "028":
                        {
                            RunB1(dev);
                            loopend = true;
                            break;
                        }
                }

                if (loopend)
                    break;
            }
        }

        public void SignalChange(SignalColor color, string msgtitle, int waitsec, int totalsec)
        {
            SigColor = color;
            OperMsg = $"{msgtitle} ( {waitsec} / {totalsec} )초 남음";
        }

        void SignalDelay(TimeSpan time, SignalColor color, string msgtitle)
        {
            DateTime EndTime = DateTime.Now.Add(time);
            while (DateTime.Compare(DateTime.Now, EndTime) <= 0)
            {
                TimeSpan remainingtime = time - (EndTime - DateTime.Now);
                SignalChange(color, msgtitle, (int)remainingtime.TotalSeconds, (int)time.TotalSeconds);

                Thread.Sleep(TimeSpan.FromMilliseconds(500));

            }

        }

        #region [ Common Passnet & B1 ]

        readonly int RedSignMinSec = 5;
        readonly int RedSignMaxSec = 70;

        readonly int GreenSignMinSec = 5;
        readonly int GreenSignMaxSec = 45;

        int RedSignRandSec
        {
            get
            {
                Random rand = new Random();
                return rand.Next(RedSignMinSec, RedSignMaxSec);
            }
        }

        int GreenSignRandSec
        {
            get
            {
                Random rand = new Random();
                return rand.Next(GreenSignMinSec, GreenSignMaxSec);
            }
        }

        #endregion

        #region [ Passnet ]

        DeviceInfo P_Dev = null;

        public void RunPassnet(DeviceInfo passnet)
        {
            P_Dev = passnet;
            StartPassnet();
        }

        DateTime TaskPassnetLastStart = DateTime.Now;

        public void StartPassnet()
        {
            Task t = Task.Run(() => DoPassnet());
        }

        public void StopPassnet()
        {
            TaskPassnetLastStart = DateTime.Now;
        }

        public void RestartPassnet()
        {
            StopPassnet();
            StartPassnet();
        }

        async void DoPassnet()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(1));

            while (DateTime.Compare(TaskPassnetLastStart, CurrentThreadStartTime) <= 0)
            {
                PassnetRedSign(RedSignRandSec);
                PassnetGreenSign(GreenSignRandSec);
            }
        }

        public  void PassnetRedSign(int waitsec)
        {

            PassnetSign(PassnetMsg.RedSign(P_Dev.IP), waitsec);

            SignalDelay(TimeSpan.FromSeconds(waitsec), SignalColor.Signal_Red, "(패스넷 신호)");
        }

        public  void PassnetGreenSign(int waitsec)
        {
            PassnetSign(PassnetMsg.GreenSign(P_Dev.IP), waitsec);

            SignalDelay(TimeSpan.FromSeconds(waitsec), SignalColor.Signal_Green, "(패스넷 신호)");
        }

        void PassnetSign(string msg, int waitsec)
        {
            Socket sock = null;
            try
            {
                sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                var ep = new IPEndPoint(IPAddress.Parse(ProxySvr.IP), ProxySvr.Port);
                sock.Connect(ep);

                byte[] recv = new byte[8192];

                byte[] buf = Encoding.Default.GetBytes(msg);
                sock.Send(buf);

                sock.Receive(recv);

                string recvstr = Encoding.Default.GetString(recv);

            }
            catch (Exception ex)
            {

            }
            finally
            {
                if (sock != null)
                {
                    sock.Close();
                    sock.Dispose();
                }
            }
        }

        

        #endregion

        #region [ B1 ]

        public class B1_Server : AsyncServerSocket
        {
            public void SendAllClient(byte[] data)
            {
                //foreach (var client in ClientList)
                //{
                //    client.Send(data);
                //}

                for (int i = 0; i < ClientList.Count; i++)
                {
                    ClientList[i].Send(data);
                }
            }

            public B1_Server(int port)
            {
                Port = port;
            }
        }

        B1_Server B1_Svr = null;

        public void RunB1(DeviceInfo b1)
        {
            B1_Svr = new B1_Server(b1.Port);
            StartB1();
        }

        DateTime TaskB1LastStart = DateTime.Now;

        public void StartB1()
        {
            B1_Svr.Start();
            Task t = Task.Run(() => DoB1());
        }

        public void StopB1()
        {
            B1_Svr.Stop();
            TaskB1LastStart = DateTime.Now;
        }

        public void RestartB1()
        {
            StopB1();
            StartB1();
        }
        
        async void DoB1()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(1));

            while (DateTime.Compare(TaskB1LastStart, CurrentThreadStartTime) <= 0)
            {
                PassnetRedSign(RedSignRandSec);
                PassnetGreenSign(GreenSignRandSec);
            }
        }

        public void B1RedSign(int waitsec)
        {
            B1Sign(B1Msg.RedSign(), waitsec);
            SignalDelay(TimeSpan.FromSeconds(waitsec), SignalColor.Signal_Red, "(B1Image 신호)");
        }

        public void B1GreenSign(int waitsec)
        {
            B1Sign(B1Msg.GreenSign(), waitsec);
            SignalDelay(TimeSpan.FromSeconds(waitsec), SignalColor.Signal_Green, "(B1Image 신호)");
        }

        async void B1Sign(byte[] msg, int waitsec)
        {
            try
            {
                B1_Svr.SendAllClient(msg);
            }
            catch (Exception ex)
            {

            }
            finally
            {
                
            }
        }

        #endregion
    }
}

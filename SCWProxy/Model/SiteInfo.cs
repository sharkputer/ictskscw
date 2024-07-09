using Newtonsoft.Json.Linq;
using System;
using System.Net;
using System.Net.WebSockets;

using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SCWProxy.RelaySocket;
using MySql.Data.MySqlClient;
using IctSkCommon;
using System.Windows.Threading;
using IctSkCommon.Utils;
using System.Runtime.InteropServices;
using IctSkCommon.LED;
using System.IO.Ports;
using System.Windows;
using IctSkCommon.Client;
using System.IO;
using WatsonTcp;
using IctSkNet;

namespace SCWProxy.Model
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

        private String _RemainingTime;
        public String RemainingTime
        {
            set { _RemainingTime = value; OnPropertyChanged("RemainingTime"); }
            get { return _RemainingTime; }
        }

        private String _IsFlash;
        public String IsFlash
        {
            set { _IsFlash = value; OnPropertyChanged("IsFlash"); }
            get { return _IsFlash; }
        }

        private String _IsExtend;
        public String IsExtend
        {
            set { _IsExtend = value; OnPropertyChanged("IsExtend"); }
            get { return _IsExtend; }
        }

        string _ExtendTime;
        public string ExtendTime
        {
            get { return _ExtendTime; }
            set { _ExtendTime = value; OnPropertyChanged("ExtendTime"); }
        }

        bool IsUseCudo { get; set; } = false;

        public ObservableCollection<DeviceInfo> DeviceList { set; get; }

        public ControlDevState CurrentControlDevState { get; set; } = null;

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
            IsUseCudo = GlobalVariable.Instance.IsUseCudo;
        }

        public DeviceInfo FindDevByIP(String ip)
        {
            if (DeviceList == null)
                return null;

            return DeviceList.FirstOrDefault(x => x.IP == ip);
        }

        public String MakeSignalData(SignalColor color)
        {
            JObject obj = new JObject();

            obj["user_id"] = GlobalVariable.Instance.UserID;
            obj["auth_token"] = GlobalVariable.Instance.AuthToken;

            obj["site_id"] = SiteID;
            obj["color"] = ((int)color).ToString();
            obj["time"] = DateTime.Now.ToString("yyyyMMddHHmmss");

            return obj.ToString(Newtonsoft.Json.Formatting.Indented);
        }

        public String MakeSignalData(SignalColor color, bool isflash, bool isextend, int remainingtime)
        {
            JObject obj = new JObject();

            obj["traffic_status"] = color == SignalColor.Signal_Green ? "0" : "1";
            obj["time_remain"] = remainingtime.ToString();
            obj["traffic_flash_status"] = isflash ? "1" : "0";
            obj["traffic_extend_status"] = isextend ? "1" : "0";

            return obj.ToString(Newtonsoft.Json.Formatting.Indented);
        }

        public async Task<String> SendJsonData(String uri, String jsonData)
        {
            String ret = "";

            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    client.TimeOut = 3000;

                    ret = await client.UploadStringTaskAsync(new Uri(uri), jsonData);
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[SendJsonData] uri={uri} => {ex.Message}");
                return "";
            }


            return ret;
        }

        public async Task<String> SendJsonLEDData(String uri, String jsonData)
        {
            String ret = "";

            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    client.TimeOut = 3000;

                    ret = await client.UploadStringTaskAsync(new Uri(uri), jsonData);
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[SendJsonData] uri={uri} => {ex.Message}");
                return "";
            }


            return ret;
        }

        public async Task GroundLightChange(JObject json)
        {

            try
            {
                string ground_device_ip = json["ground_ip"].ToString();
                string control_state = json["control_state"].ToString(); // 0 : 비정상, 1 : 정상
                string traffic_light = json["traffic_light"].ToString(); // 0 : 꺼짐, 1 : 빨간색, 2: 초록색, 3: 초록점등, 4 : 노란색
                string ground_light = json["ground_light"].ToString(); // 0 : 꺼짐, 1 : 빨간색, 2: 초록색, 3: 초록점등, 4 : 노란색

                int ground_light_idx = int.Parse(ground_light);

                switch (ground_light_idx)
                {
                    case 1:
                        {
                            SigColor = SignalColor.Signal_Red;
                            break;
                        }
                    case 2:
                        {
                            SigColor = SignalColor.Signal_Green;
                            break;
                        }
                }

                SignalChange(SigColor);
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"GroundLightChange() Error -> {ex.Message},\nStackTrace\n{ex.StackTrace}", "GroundLightChange");
            }

            
        }


        public async Task SignalChange(SignalColor color)
        {
            OperMsg = $"신호정보가 수신 되었습니다. {SigColor} => {color}, Time => {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}";
            LogFile.WriteLog(OperMsg);

            if (SigColor == color)
                return;

            

            SigColor = color;

            // 전광판에 데이터 전달
            SendAllLED(color);

            String strSendData = MakeSignalData(color);

            // SCWSrv에 데이터 전달
            SendSCWSrv(strSendData);

            if (IsUseCudo)
                // 쿠도 모듈에 데이터 전달
                SendCudoModule(strSendData);

            // DB 상태값 업데이트 
            DBDeviceUpdate(color);


        }

        public async Task SendAllLED(SignalColor color)
        {
            foreach (DeviceInfo d in DeviceList)
            {
                if (d.DevType == "006" || d.DevType == "020" || d.DevType == "021") // 스마트횡단보도용 전광판(006), DFS 전광판(020), 보행신호처리 세로전광판(021)
                {
                    String ledUrl = $"http://{d.IP}:{d.Port}";
                    JObject obj = new JObject();
                    obj["led_mode"] = ((int)color).ToString();

                    String strRet = await SendJsonData(ledUrl, obj.ToString(Newtonsoft.Json.Formatting.Indented));

                    if (strRet == "")
                        LogFile.WriteLog($"[{SiteName}]" + strRet + " " + ledUrl);
                }
            }
        }

        public async Task DBDeviceUpdate(SignalColor signal)
        {
            string Query = "";

            Query = string.Format("UPDATE tb_device_info SET mod_date_time='{0}', device_disp_status='{1}', device_con_status_cd='003' WHERE site_id = '{2}' AND device_type_cd = '008'"
                , DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), signal == SignalColor.Signal_Red ? "적색" : "녹색",
                SiteID);

            LogFile.WriteLog($"[{SiteName}] => 장비 정보 업데이트");

            GlobalVariable.Instance.ExecuteQuery(Query);
        }

        bool IsNeedSendLedExtend = true;
        bool IsNeedSendLedRemain = true;

        public async Task SignalChange(SignalColor color, bool isflash, bool isextend, int remainingtime, bool IsSendScw= true)
        {

            if (color == SignalColor.Signal_Red)
            {
                OperMsg = $"신호정보가 수신 되었습니다. {SigColor} => {color}";
                RemainingTime = "";
                IsFlash = "";
                IsExtend = "";
                ExtendTime = "";


                extend_selection = 0;
                extend_time = 0;

                if (SigColor != color)
                {
                    GetLEDList().ForEach((e) =>
                    {
                        Task.Run( async () => {
                            SendLED_EventOff(e.Item1, e.Item2, e.Item3);
                            //await Task.Delay(TimeSpan.FromMilliseconds(100));
                            //SendLED_Basicboard(e.Item1, e.Item2, e.Item3);
                        });
                    });
                }
            }
            else if (color == SignalColor.Signal_Green)
            {
                OperMsg = $"신호정보가 수신 되었습니다. {SigColor} => {color}";
                //RemainingTime = $"{remainingtime.ToString()}초";
                IsFlash = isflash ? "O" : "X";

                if (SigColor != color)
                {
                    LogFile.WriteLog($"전광판에 문구를 변경합니다.");

                    GetLEDList().ForEach((e) =>
                    {
                        Task.Run(async () => {
                            //SendLED_EventOff(e.Item1, e.Item2, e.Item3);
                            //await Task.Delay(TimeSpan.FromMilliseconds(100));
                            SendLED_CarStop(e.Item1, e.Item2, e.Item3);
                        });
                    });


                    // 연장시 LED로 전송하기 위한 플래그
                    IsNeedSendLedExtend = true;
                    IsNeedSendLedRemain = true;
                }



                //IsExtend = isextend ? "O" : "X";
                if (isextend)
                {
                    if(IsNeedSendLedExtend)
                    {

                        GetLEDList().ForEach((e) =>
                        {
                            Task.Run(async () => {
                                //SendLED_EventOff(e.Item1, e.Item2, e.Item3);
                                //await Task.Delay(TimeSpan.FromMilliseconds(100));
                                SendLED_Extend(e.Item1, e.Item2, e.Item3);
                            });
                        });

                        IsNeedSendLedExtend = false;
                    }

                    IsExtend = "O";
                    RemainingTime = "";
                    ExtendTime = $"{remainingtime.ToString()}초";
                }
                else
                {
                    if (IsNeedSendLedRemain &&
                        (remainingtime != 0) &&
                        (GlobalVariable.Instance.LEDRemainTime >= remainingtime))
                    {


                        GetLEDList().ForEach((e) =>
                        {
                            Task.Run(async () => {
                                //SendLED_EventOff(e.Item1, e.Item2, e.Item3);
                                //await Task.Delay(TimeSpan.FromMilliseconds(100));
                                SendLED_Remaining(e.Item1, e.Item2, e.Item3);
                            });
                        });

                        IsNeedSendLedRemain = false;
                    }

                    IsExtend = "X";
                    RemainingTime = $"{remainingtime.ToString()}초";
                    ExtendTime = "";
                }
            }

            if (SigColor != color && IsSendScw)
            {
                // SCWSrv에 데이터 전달
                String data = MakeSignalData(color);
                Task.Run(() => SendSCWSrv(data));
            }

            LogFile.WriteLog($"SiteID : {SiteID}, SigColor : {(color == SignalColor.Signal_Red ? "Red" : "Green")}, RemainingTime : {RemainingTime}, IsFlash : {IsFlash}, IsExtend : {IsExtend}", "Sock_OnReceive");

            SigColor = color;
            prvisflash = isflash;
            prvisextend = isextend;
            prvremainingtime = remainingtime;

            String strSendData = MakeSignalData(color, isflash, isextend, remainingtime);

            // 신호 연장 인식 서버에 데이터 전달
            Task.Run(() => SendExtendDetectServer(strSendData));
        }

        public async Task SendSCWSrv(string strSendData)
        {
            LogFile.WriteLog($"[{SiteID}] - 정지선 위반 단속서버로 신호정보를 전송합니다. {(SigColor == SignalColor.Signal_Red ? "[ Red ]" : "[ Green ]")}");

            ServerInfo ScwSvr = GlobalVariable.Instance.SCWServer;

            String url = $"http://{ScwSvr.IP}:{ScwSvr.Port}/signallight/setColor.req";
            String strScwSvrRet = await SendJsonData(url, strSendData);

            if (strScwSvrRet == "")
                LogFile.WriteLog($"[{SiteName}] => 단속서버 신호 전송 : {strScwSvrRet} {url}");
        }

        public async Task SendCudoModule(string strSendData)
        {
            ServerInfo CudoSvr = GlobalVariable.Instance.CudoIntellivixModule;
            string url1 = $"http://{CudoSvr.IP}:{CudoSvr.Port}/signallight/setColor.req";
            String strCudoRet = await SendJsonData(url1, strSendData);

            if (strCudoRet == "")
                LogFile.WriteLog($"[{SiteName}] => 유동인구 모듈 데이터 전송 : {strCudoRet} {url1}");
        }

        public async Task SendExtendDetectServer(string strSendData)
        {
            SendExtendDetectSvrTime = DateTime.Now;

            LogFile.WriteLog($"[{SiteID}] - 신호 연장 인식 서버로 신호정보를 전송합니다. {(SigColor == SignalColor.Signal_Red ? "[ Red ]" : "[ Green ]")}");

            ServerInfo ExtendDetectSvr = GlobalVariable.Instance.ExtendDetectServer;
            string url1 = $"http://{ExtendDetectSvr.IP}:{ExtendDetectSvr.Port}/";
            String strExtendDetectSvrRet = await SendJsonData(url1, strSendData);

            if (strExtendDetectSvrRet == "")
                LogFile.WriteLog($"[{SiteName}]" + strExtendDetectSvrRet + " " + url1);
        }

        public async Task<int> UnauthorizedCrossing(String strIP)
        {
            OperMsg = $"=> 안전영역감지 이벤트 발생!!";

            LogFile.WriteLog($"[{SiteName}] => 안전영역감지 이벤트 발생");
            int nRet = 0;

            DeviceInfo devInfo = FindDevByIP(strIP);
            String strDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            String strQuery = $"INSERT INTO tb_event_info(EVENT_GUBUN_CD, EVENT_GROUP_ID, EVENT_TYPE_ID, EVENT_NAME," +
                $" DEVICE_ID, SITE_ID, START_DATE_TIME, END_DATE_TIME, EVENT_STATUS_CD, FRAME_WIDTH, FRAME_HEIGHT," +
                $" OBJECT_BOX_X, OBJECT_BOX_Y, OBJECT_BOX_WIDTH, OBJECT_BOX_HEIGHT, AREA_ID," +
                $" ENF_STEP_CD, ENF_MODE_CD, CAR_NUM, SIGUGUN_CD, DONG_CD, COMPANY_CD, USER_ID) VALUES " +
                $"('002', {devInfo.EventGroupID}, '003', '안전영역감지 이벤트 패스넷({SiteName})'," +
                $" {devInfo.DBIdx}, '{SiteID}', '{strDateTime}', '{strDateTime}', '001', 0, 0," +
                $" 0, 0, 0, 0, 0," +
                $" '002', '001','', '{SigugunCode}', '{DongCode}', '{devInfo.Maker}', 'SYSTEM')";

            String strCon = GlobalVariable.Instance.DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        nRet = cmd.ExecuteNonQuery();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[{SiteName}] DB exception ==> {ex.Message}");
                return -1;
            }

            return nRet;
        }

        #region [ 신호제어기 / 신호연계 모듈 연결을 위한 부분 ]
        private AsyncClientSock SignalSocket = null;
        private DispatcherTimer SendTimer = new DispatcherTimer();
        private DeviceInfo CurSelDevice = null;
        bool prvisflash = false, prvisextend = false;
        int prvremainingtime = 0;

        DispatcherTimer RecvTimer = new DispatcherTimer();
        DateTime RecvTime = DateTime.Now;
        int RecvWaitTimeSec = 300;

        DispatcherTimer SendExtendDetectSvrTimer = new DispatcherTimer();
        DateTime SendExtendDetectSvrTime = DateTime.Now;
        int SendExtendDetectSvrTimeWaitSec = 50;

        DispatcherTimer SendSerialTimer = new DispatcherTimer();

        // '031'용 접속 유지용 타이머 
        DispatcherTimer KeepAliveTimer = new DispatcherTimer();
        bool IsSignalReversal = false;

        bool IsExtendDevice = false;

        //한 패킷에 전체 데이터를 보내지 않을 경우가 대다수이므로 전에 패킷을 저장 (hex 문자열 형태)
        // EX) 0A7E
        byte[] RecvPrvData = null;
        int nPrvDataLen = 0;

        // Tmp IP 
        string DevLightProxyIP = "";

        public void ConnectDev()
        {
            foreach(DeviceInfo dev in DeviceList)
            {
                // 신호제어기/신호연계모듈은 별도로 접속한다.
                // 027 - 신호제어기(소켓방식)
                // 028 - B1이미지 
                // 031 - 서경산업
                if (dev.DevType == "027" || dev.DevType == "028" || dev.DevType == "031" || dev.DevType == "032")
                {
                    DisconnectDev();

                    DevLightProxyIP = dev.IP;

                    SignalSocket = new AsyncClientSock(dev.IP, Convert.ToInt32(dev.Port));
                    SignalSocket.OnDisconnect += Sock_OnDisconnect;
                    SignalSocket.OnConnect += Sock_OnConnect;
                    SignalSocket.OnReceive += Sock_OnReceive;
                    SignalSocket.OnSend += Sock_OnSend;

                    SignalSocket.Connect(true);

                    RecvTime = DateTime.Now;

                    RecvTimer.Interval = TimeSpan.FromSeconds(1);
                    RecvTimer.Tick += RecvTimer_Tick;
                    RecvTimer.Start();

                    if (dev.DevType == "027" /*|| CurSelDevice.DevType == "028"*/)
                    {
                        IsExtendDevice = true;
                        SendExtendDetectSvrTimer.Interval = TimeSpan.FromSeconds(1);
                        SendExtendDetectSvrTimer.Tick += SendExtendDetectSvrTimer_Tick;
                        SendExtendDetectSvrTimer.Start();
                    }
                    else if(dev.DevType == "031")
                    {
                        KeepAliveTimer.Interval = TimeSpan.FromSeconds(1);
                        KeepAliveTimer.Tick += KeepAliveTimer_Tick;
                        KeepAliveTimer.Start();
                    }
                    else if (dev.DevType == "032")
                    {
                        IsSignalReversal = true;
                        KeepAliveTimer.Interval = TimeSpan.FromSeconds(1);
                        KeepAliveTimer.Tick += KeepAliveTimer_Tick;
                        KeepAliveTimer.Start();
                    }

                    CurSelDevice = dev;
                    break;
                }
                else if (dev.DevType == "030")
                {
                    IsExtendDevice = true;
                    InitSerialPort();
                    OpenSerialPort();
                }
            }
        }


        // CheckSum
        private static byte CalculateXorChecksum(params byte[] bytes)
        {
            byte checksum = bytes[0];

            for (int i = 1; i < bytes.Length; i++)
                checksum ^= bytes[i];

            return checksum;
        }

        private void KeepAliveTimer_Tick(object sender, EventArgs e)
        {
            SendKeepAliveData();
        }

        private void SendKeepAliveData()
        { 
            if(SignalSocket != null &&
                SignalSocket.Connected)
            {
                byte[] statusRequest = new byte[] { 0xA0, 0x01, 0x01, CalculateXorChecksum(0xA0, 0x01, 0x01), 0xAF };

                SignalSocket.SendData(statusRequest, statusRequest.Length);
            }
        }

        #region [ 시리얼 통신 형 신호 연계 & 연장 장비 ]

        SerialPort DevSerial = new SerialPort();


        private void InitSerialPort()
        {
            DevSerial.PortName = Setting.INI.GetValue("Serial", "Port");
            DevSerial.BaudRate = int.Parse(Setting.INI.GetValue("Serial", "Baudrate"));
            DevSerial.DataBits = int.Parse(Setting.INI.GetValue("Serial", "Data_Bits"));
            DevSerial.StopBits = StopBits.One;
            DevSerial.Parity = Parity.None;
        }

        private void OpenSerialPort()
        {
            try
            {
                DevSerial.DataReceived += DevSerial_DataReceived;

                DevSerial.Open();

                //ProcDevSerial_DataSend();
                SendSerialTimer.Interval = TimeSpan.FromMilliseconds(GlobalVariable.Instance.SendSerialIntervalMs);
                SendSerialTimer.Tick += SendSerialTimer_Tick;
                SendSerialTimer.Start();
            }
            catch(Exception ex)
            {
                {
                    string header = "확인";
                    string content = $"해당 시리얼 포트에 접속을 실패하였습니다.\n포트 변경 후 다시 실행하여 주시기 바랍니다.";
                    string okbuttoncontent = "닫기";

                    IctSkCommon.Dialog.RadSimpleDialog.Alert(header, content, okbuttoncontent, Application.Current.Resources["RadWindowStyleKR"] as Style);
                }

                LogFile.WriteLog($"해당 시리얼 포트에 접속을 실패하였습니다.\n(Msg)\n{ex.Message}");
                Environment.Exit(0);
            }


        }

        private void SendSerialTimer_Tick(object sender, EventArgs e)
        {
            ProcDevSerial_DataSend();
        }

        private void DevSerial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                byte[] receiveData = new byte[256];
                int nLen = DevSerial.Read(receiveData, 0, receiveData.Length);

                if (nLen < 1)
                    return;

                RecvTime = DateTime.Now;

                byte[] RecvData;
                if (RecvPrvData != null)
                {
                    RecvData = new byte[nPrvDataLen + nLen];
                    System.Diagnostics.Debug.WriteLine("nPrvDataLen = " + nPrvDataLen);
                    Buffer.BlockCopy(RecvPrvData, 0, RecvData, 0, nPrvDataLen);
                    Buffer.BlockCopy(receiveData, 0, RecvData, nPrvDataLen, nLen);
                }
                else
                {
                    RecvData = new byte[nLen];
                    Buffer.BlockCopy(receiveData, 0, RecvData, 0, nLen);
                }

                string hexstr = BitConverter.ToString(RecvData).Replace("-", " ");
                System.Diagnostics.Debug.WriteLine("Recv Data =>" + hexstr);


                int pos = 0;


                // 한국 전기 교통 신호제어기 처리
                if (IsExtendDevice)
                {
                    pos = BytePatternSearch(RecvData, new byte[2] { 0x7E, 0x7E }); // 0x7E -> 0x7E

                    //if (pos != -1 && (pos + 10) <= RecvData.Length)
                    if ((pos != -1) && ((pos + 10) <= RecvData.Length))
                        {
                        byte[] RealData = new byte[11];
                        //byte[] RealData = new byte[10];
                        Buffer.BlockCopy(RecvData, pos, RealData, 0, 11);
                        //Buffer.BlockCopy(RecvData, pos, RealData, 0, 10);

                        SignalColor color = SignalColor.Signal_Unknown;

                        // receive data가 비정상적일 경우, 예외처리
                        if (RealData[4] == 0x12)
                        {
                            LogFile.WriteLog($"########################## 정상 데이터 ########################");

                            if (RealData[5] == 0x10)
                                color = SignalColor.Signal_Red;
                            else if (RealData[5] == 0x20)
                                color = SignalColor.Signal_Green;

                            bool isflash = RealData[7] == 0x10 ? true : false;
                            bool isextend = RealData[8] == 0x10 ? true : false;
                            int remainingtime = RealData[6];

                            if (color != SignalColor.Signal_Unknown &&
                                (color != SigColor ||
                                isflash != prvisflash ||
                                isextend != prvisextend ||
                                remainingtime != prvremainingtime))
                            {
                                SignalChange(color, isflash, isextend, remainingtime);
                            }

                            if (GlobalVariable.Instance.Logging_IsShowSerialRecv)
                            {
                                string str = "";
                                for (int i = 0; i < RealData.Length; i++)
                                {
                                    str += string.Format("{0:x2} ", RealData[i]);
                                }
                                Console.WriteLine($"Recv : {str}");
                            }

                            RecvPrvData = null;
                            return;
                        }
                    }
                    else 
                    {
                        if(RecvPrvData == null)
                        {
                            RecvPrvData = new byte[1024];
                            nPrvDataLen = 0;
                        }

                        Buffer.BlockCopy(RecvData,0, RecvPrvData, nPrvDataLen, RecvData.Length);
                        nPrvDataLen += RecvData.Length;
                    }

                }
            }
            catch(Exception ex)
            {
                string msg = $"DevSerial_DataReceived Error\n(Msg)\n{ex.Message}";
                if (GlobalVariable.Instance.Logging_IsShowSerialRecv)
                    Console.WriteLine(msg);
                msg += $"\n(StackTrace)\n{ex.StackTrace}";
                LogFile.WriteLog(msg);
            }
            
        }

        private void ProcDevSerial_DataSend()
        {
           if (DevSerial.IsOpen)
           {
                try
                {
                    byte[] Send_Data = new byte[11];

                    Send_Data[0] = 0x7E;
                    Send_Data[1] = 0x7E;
                    Send_Data[2] = 8;
                    Send_Data[3] = 0x01;
                    Send_Data[4] = 0x11;

                    if (GlobalVariable.Instance.ManualSend_IsActivate)
                    {

                        Send_Data[5] = (byte)(GlobalVariable.Instance.ManualSend_ExtendTime == 0 ? 0x00 : 0x10);
                    }
                    else
                    {
                        if (!GlobalVariable.Instance.IsExtendManualModeActivate)
                        {
                            LogFile.WriteLog($"신호연장 - {extend_selection}"); // 신호연장 확인
                            if (extend_selection == 0)
                            {
                                Send_Data[5] = 0x00;
                            }
                            else if (extend_selection == 1)
                            {
                                Send_Data[5] = 0x10;
                            }
                        }
                        else
                        {
                            extend_selection = GlobalVariable.Instance.IsExtendManual ? 0 : 1;
                            extend_time = extend_selection == 1 ? 3 : 0;

                            LogFile.WriteLog($"신호연장 - {extend_selection}"); // 신호연장 확인
                            if (extend_selection == 0)
                            {
                                Send_Data[5] = 0x00;
                            }
                            else if (extend_selection == 1)
                            {
                                Send_Data[5] = 0x10;
                            }
                        }


                    }


                    Send_Data[6] = GlobalVariable.Instance.ManualSend_IsActivate ? (byte)GlobalVariable.Instance.ManualSend_ExtendTime : (byte)extend_time;

                    Send_Data[7] = 0x11;
                    Send_Data[8] = 0x00; //에러코드

                    byte LRC = 0x00;

                    for (int i = 2; i < 9; i++)
                    {
                        LRC ^= Send_Data[i];
                    }


                    Send_Data[9] = LRC;

                    Send_Data[10] = 0x7F;

                    DevSerial.Write(Send_Data, 0, Send_Data.Length);

                    if (GlobalVariable.Instance.Logging_IsShowSerialSend)
                    {
                        string str = "";
                        for (int i = 0; i < Send_Data.Length; i++)
                        {
                            str += string.Format("{0:x2} ", Send_Data[i]);
                        }

                        Console.WriteLine($"Send : {str}");
                    }
                }
                catch(Exception ex)
                {
                    string msg = $"ProcDevSerial_DataSend Error\n(Msg)\n{ex.Message}";
                    if (GlobalVariable.Instance.Logging_IsShowSerialSend)
                        Console.WriteLine(msg);
                    msg += $"\n(StackTrace)\n{ex.StackTrace}";
                    LogFile.WriteLog(msg);
                }
            }
        }

        #endregion

        private void SendExtendDetectSvrTimer_Tick(object sender, EventArgs e)
        {
            SendExtendDetectSvrTimer.Stop();


            if (DateTime.Compare(DateTime.Now, SendExtendDetectSvrTime.AddSeconds(SendExtendDetectSvrTimeWaitSec)) > 0)
            {
                String strSendData = MakeSignalData(SigColor, prvisflash, prvisextend, prvremainingtime);

                // 신호 연장 인식 서버에 데이터 전달
                SendExtendDetectServer(strSendData);
            }



            SendExtendDetectSvrTimer.Start();
        }

        private void Sock_OnSend(AsyncClientSock sender, int bytesSent)
        {
            
        }

        private void Sock_OnReceive(AsyncClientSock sender, byte[] receiveData, int nLen)
        {
            try
            {
                RecvTime = DateTime.Now;

                byte[] RecvData;
                if (RecvPrvData != null)
                {
                    RecvData = new byte[RecvPrvData.Length + nLen];

                    Buffer.BlockCopy(RecvPrvData, 0, RecvData, 0, RecvPrvData.Length);
                    Buffer.BlockCopy(receiveData, 0, RecvData, RecvPrvData.Length, nLen);
                }
                else
                {
                    RecvData = new byte[nLen];
                    Buffer.BlockCopy(receiveData, 0, RecvData, 0, nLen);
                }

                string hexstr = BitConverter.ToString(RecvData).Replace("-", " ");
                System.Diagnostics.Debug.WriteLine("Recv Data =>" + hexstr + $" [{this.DevLightProxyIP}]");


                int pos = 0;

                // 비원 이미지 처리
                while (true)
                {
                    pos = BytePatternSearch(RecvData, new byte[5] { 0x54, 0x53, 0x30, 0x31, 0x3D }); // TS01=
                    if ((pos != -1) && ((pos + 11) <= RecvData.Length))
                    {
                        byte[] RealData = new byte[11];
                        Buffer.BlockCopy(RecvData, pos, RealData, 0, 11);

                        string hex = Encoding.Default.GetString(RealData);

                        string[] sp = hex.Split(new string[] { "=" }, StringSplitOptions.RemoveEmptyEntries);
                        if (sp.Length > 1)
                        {
                            string signal = sp[1];
                            if (signal[0] == '1')
                            {
                                // 적색
                                SignalChange(SignalColor.Signal_Red);

                                // 사이트명이 같은 곳의 신호 또한 변경
                                foreach (SiteInfo site in GlobalVariable.Instance.Sites)
                                {
                                    if (SiteName == site.SiteName)
                                    {
                                        site.SignalChange(SignalColor.Signal_Red);
                                    }
                                }
                            }
                            else if (signal[3] == '1')
                            {
                                // 녹색
                                SignalChange(SignalColor.Signal_Green);

                                // 사이트명이 같은 곳의 신호 또한 변경
                                foreach (SiteInfo site in GlobalVariable.Instance.Sites)
                                {
                                    if (SiteName == site.SiteName)
                                    {
                                        site.SignalChange(SignalColor.Signal_Green);
                                    }
                                }
                            }
                        }

                        //RecvPrvData = null;
                        //return;
                        byte[] TempArray = new byte[RecvData.Length - (pos + 11)];
                        Buffer.BlockCopy(RecvData, pos + 11, TempArray, 0, TempArray.Length);

                        RecvData = new byte[TempArray.Length];
                        Buffer.BlockCopy(TempArray, 0, RecvData, 0, RecvData.Length);


                    }
                    else
                    {
                        RecvPrvData = new byte[RecvData.Length];
                        Buffer.BlockCopy(RecvData, 0, RecvPrvData, 0, RecvData.Length);
                        break;                     
                    }
                }

                // 서경 신규 신호 연계장치 처리 
                pos = BytePatternSearch(RecvData, new byte[3] { 0xA0, 0x0B, 0x01}); // 0xA0 0x0B 0x01
                if (pos != -1)
                {
                    if ((pos + 15) <= RecvData.Length)
                    {
                        byte[] RealData = new byte[15];
                        Buffer.BlockCopy(RecvData, pos, RealData, 0, 15);

                        Byte signalStatus = RealData[3];

                        System.Diagnostics.Debug.WriteLine($"Signal Byte => {signalStatus}");

                        bool CT1Signal = (signalStatus & 0x01) == 1;
                        bool CT2Signal = ((signalStatus >> 1) & 0x01) == 1;
                        bool CT3Signal = ((signalStatus >> 2) & 0x01) == 1;
                        bool CT4Signal = ((signalStatus >> 3) & 0x01) == 1;

                        if (CT1Signal)
                        {
                            // 녹색
                            if (!IsSignalReversal)
                                SignalChange(SignalColor.Signal_Green);
                            else
                                SignalChange(SignalColor.Signal_Red);
                        }
                        else
                        {
                            // 적색
                            if (!IsSignalReversal)
                                SignalChange(SignalColor.Signal_Red);
                            else
                                SignalChange(SignalColor.Signal_Green);
                        }

                        RecvPrvData = null;
                        return;
                    }
                }


                // 한국 전기 교통 신호제어기 처리
                if (IsExtendDevice)
                {
                    pos = BytePatternSearch(RecvData, new byte[2] { 0x7E, 0x7E }); // 0x7E -> 0x7E
                    if (pos != -1)
                    {
                        if ((pos + 11) <= RecvData.Length)
                        {
                            byte[] RealData = new byte[11];
                            Buffer.BlockCopy(RecvData, pos, RealData, 0, 11);

                            SignalColor color = RealData[5] == 0x10 ? SignalColor.Signal_Red : SignalColor.Signal_Green;
                            bool isflash = RealData[7] == 0x10 ? true : false;
                            bool isextend = RealData[8] == 0x10 ? true : false;
                            int remainingtime = RealData[6];

                            if (color != SigColor ||
                                isflash != prvisflash ||
                                isextend != prvisextend ||
                                remainingtime != prvremainingtime)
                            {
                                SignalChange(color, isflash, isextend, remainingtime);
                            }

                            RecvPrvData = null;
                            return;
                        }
                    }
                }

                
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"Sock_OnReceive Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                return;
            }
            
        }

        private void Sock_OnConnect(AsyncClientSock sender, bool connected)
        {
            //GlobalVariable.Instance.AppendString($"[{IP}:{Port}]의 접속에 {(connected ? "성공" : "실패")} 했습니다.");

            OperMsg = ($"[{CurSelDevice.IP}:{CurSelDevice.Port}]의 접속에 {(connected ? "성공" : "실패")} 했습니다.");
            LogFile.WriteLog($"[{CurSelDevice.IP}:{CurSelDevice.Port}]의 접속에 {(connected ? "성공" : "실패")} 했습니다.");


            if (connected && (CurSelDevice.DevType == "027" /*|| CurSelDevice.DevType == "028"*/))
            {
                // 신호제어기 일때만 전송 타이머를 시작한다.
                SendTimer.Interval = TimeSpan.FromMilliseconds(100);
                SendTimer.Tick += SendTimer_Tick;
                SendTimer.Start();
            }
            else if (connected && (CurSelDevice.DevType == "031" || CurSelDevice.DevType == "032"/*|| CurSelDevice.DevType == "028"*/))
            {
                SendKeepAliveData();
            }

        }

        private void RecvTimer_Tick(object sender, EventArgs e)
        {
            RecvTimer.Stop();


            if (DateTime.Compare(DateTime.Now, RecvTime.AddSeconds(RecvWaitTimeSec)) > 0)
            {
                ReconnectDev();
            }

            RecvTimer.Start();
        }

        private void SendTimer_Tick(object sender, EventArgs e)
        {
            SendTimer.Stop();

            //if (!(extend_selection == 0 ||
            //    extend_time == 0))
            //{
                SendData(extend_selection, extend_time);

            //}

            SendTimer.Start();
        }

        public int extend_selection = 0;
        public int extend_time = 0;

        void SendData(int ex_sel, int ex_time)
        {
            if (SignalSocket.Connected)
            {
                byte[] Send_Data = new byte[11];

                Send_Data[0] = 0x7E;
                Send_Data[1] = 0x7E;
                Send_Data[2] = 8;
                Send_Data[3] = 0x01;
                Send_Data[4] = 0x11;

                extend_selection = ex_sel;
                if (extend_selection == 0)
                {
                    Send_Data[5] = 0x00;
                }
                else if (extend_selection == 1)
                {
                    Send_Data[5] = 0x10;
                }

                extend_time = ex_time;
                Send_Data[6] = (byte)extend_time;

                Send_Data[7] = 0x11;
                Send_Data[8] = 0x00; //에러코드

                byte LRC = 0x00;

                for (int i = 2; i < 9; i++)
                {
                    LRC ^= Send_Data[i];
                }


                Send_Data[9] = LRC;

                Send_Data[10] = 0x7F;

                string str = "";
                for (int i = 0; i < Send_Data.Length; i++)
                {
                    str += string.Format("{0:x2} ", Send_Data[i]);
                }

                //LogWrite("시리얼 Send : " + str);
                SignalSocket.SendData(Send_Data, Send_Data.Length);
            }
            else
            {
                //GlobalVariable.Instance.AppendString("소켓 연결이 올바르지 않습니다.");
                LogFile.WriteLog($"[{ CurSelDevice.IP}:{ CurSelDevice.Port}] 소켓 연결이 올바르지 않습니다.");

                System.Diagnostics.Debug.WriteLine("소켓 연결이 올바르지 않습니다.");
            }
        }

        private void Sock_OnDisconnect(AsyncClientSock sender)
        {
            OperMsg = ($"[{SiteName}]의 접속이 종료 되었습니다.");        
            LogFile.WriteLog($"[{ CurSelDevice.IP}:{ CurSelDevice.Port}]의 접속이 종료 되었습니다.");

        }

        public void DisconnectDev()
        {
            KeepAliveTimer.Stop();
            SendTimer.Stop();
            RecvTimer.Stop();
            SendExtendDetectSvrTimer.Stop();

            try
            {
                if (SignalSocket != null && SignalSocket.Connected)
                {
                    SignalSocket.OnDisconnect -= Sock_OnDisconnect;
                    SignalSocket.OnConnect -= Sock_OnConnect;
                    SignalSocket.OnReceive -= Sock_OnReceive;
                    SignalSocket.OnSend -= Sock_OnSend;

                    SignalSocket.Close();
                }
            }
            catch { return; }
            
        }

        void ReconnectDev()
        {
            try
            {
                LogFile.WriteLog($"[{ CurSelDevice.IP}:{ CurSelDevice.Port}] 의 신호를 재연결 시도 합니다.");
                DisconnectDev();
                ConnectDev();
            }
            catch { return; }
            
        }

        #endregion

        #region [ Byte Array to Hex String ]

        //private static readonly uint[] _lookup32Unsafe = CreateLookup32Unsafe();
        //private unsafe static readonly uint* _lookup32UnsafeP = (uint*)GCHandle.Alloc(_lookup32Unsafe, GCHandleType.Pinned).AddrOfPinnedObject();

        //private static uint[] CreateLookup32Unsafe()
        //{
        //    var result = new uint[256];
        //    for (int i = 0; i < 256; i++)
        //    {
        //        string s = i.ToString("X2");
        //        if (BitConverter.IsLittleEndian)
        //            result[i] = ((uint)s[0]) + ((uint)s[1] << 16);
        //        else
        //            result[i] = ((uint)s[1]) + ((uint)s[0] << 16);
        //    }
        //    return result;
        //}

        //public unsafe static string ByteArrayToHexViaLookup32Unsafe(byte[] bytes)
        //{
        //    var lookupP = _lookup32UnsafeP;
        //    var result = new char[bytes.Length * 2];
        //    fixed (byte* bytesP = bytes)
        //    fixed (char* resultP = result)
        //    {
        //        uint* resultP2 = (uint*)resultP;
        //        for (int i = 0; i < bytes.Length; i++)
        //        {
        //            resultP2[i] = lookupP[bytesP[i]];
        //        }
        //    }
        //    return new string(result);
        //}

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

        #endregion

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(SiteName)] = SiteName.ToString();
            json[nameof(ServerId)] = ServerId.ToString();
            json[nameof(SiteDesc)] = SiteDesc.ToString();
            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(SigugunCode)] = SigugunCode.ToString();
            json[nameof(DongCode)] = DongCode.ToString();
            json[nameof(Title)] = Title.ToString();

            JArray Dinfos = new JArray();
            foreach (DeviceInfo dinfo in DeviceList)
            {
                Dinfos.Add(dinfo.Serialize());
            }

            json[nameof(DeviceList)] = Dinfos;

            return json;
        }

        public void Deserialize(JObject json)
        {
            SiteName = json[nameof(SiteName)].ToString();
            ServerId = json[nameof(ServerId)].ToString().ToInt();
            SiteDesc = json[nameof(SiteDesc)].ToString();
            SiteID = json[nameof(SiteID)].ToString();
            SigugunCode = json[nameof(SigugunCode)].ToString();
            DongCode = json[nameof(DongCode)].ToString();
            Title = json[nameof(Title)].ToString();

            JArray Dinfos = JArray.Parse(json[nameof(DeviceList)].ToString());
            foreach (JObject dinfo in Dinfos)
            {
                DeviceInfo device = new DeviceInfo();
                device.Deserialize(dinfo, this);
                DeviceList.Add(device);
            }

            ConnectDev();
        }

        #endregion

        #region [ 신호연장 시스템용 전광판 문구 전송 ]

        //private List<TCPConnector> _LEDClients = null;
        //public List<TCPConnector> LEDClients
        //{
        //    get
        //    {
        //        if (_LEDClients == null)
        //        {
        //            if (GlobalVariable.Instance.IsUseAdtronicLED || GlobalVariable.Instance.IsUsePCLED)
        //            {
        //                _LEDClients = new List<TCPConnector>();
        //                int cnt = int.Parse(Setting.INI.GetValue("LED", "Count"));

        //                for (int i = 1; i <= cnt; i++)
        //                {
        //                    string ip = Setting.INI.GetValue($"LED{i}", "IP");
        //                    int port = int.Parse(Setting.INI.GetValue($"LED{i}", "Port"));

        //                    //WatsonTcpClient client = new WatsonTcpClient(ip, port);

        //                    //client.Events.ServerConnected += Events_ServerConnected;
        //                    //client.Events.ServerDisconnected += Events_ServerDisconnected;
        //                    //client.Events.StreamReceived += Events_StreamReceived;
        //                    //client.Events.ExceptionEncountered += Events_ExceptionEncountered;

        //                    //_LEDClients.Add(client);
        //                    TCPConnector client = new TCPConnector();
        //                    client.OnConnectedCallback = OnConnected;
        //                    ClientRecvBufs.Add(new byte[1000]);
        //                    ClientRecvBufLastPoses.Add(0);
        //                }
        //            }
        //            else
        //            {
        //                _LEDClients = new List<WatsonTcpClient>();
        //            }
        //        }

        //        return _LEDClients;
        //    }
        //}

        //private List<byte[]> ClientRecvBufs = new List<byte[]>();
        //private List<int> ClientRecvBufLastPoses = new List<int>();



        //private void Events_ExceptionEncountered(object sender, ExceptionEventArgs e)
        //{
        //    LogFile.WriteLog($"LED TCP Client Exception Msg : {e.Exception.Message}");
        //}

        //private void Events_StreamReceived(object sender, StreamReceivedEventArgs e)
        //{
        //    try
        //    {
        //        WatsonTcpClient client = sender as WatsonTcpClient;
        //        int index = LEDClients.IndexOf(client);

        //        Buffer.BlockCopy(e.Data, 0, ClientRecvBufs[index], ClientRecvBufLastPoses[index], e.Data.Length);
        //        ClientRecvBufLastPoses[index] += e.Data.Length;

        //        // 애드트로닉 전광판 확인

        //        #region [ 애드트로닉 ]

        //        // 응답 패킷 확인
        //        byte[] checkdata = new byte[3];
        //        checkdata[0] = 0x02; // STX
        //        checkdata[1] = (8 >> 8); // (len >> 8);
        //        checkdata[2] = 8; // len

        //        int pos = BytePatternSearch(ClientRecvBufs[index], checkdata);
        //        if ((pos != -1) &&
        //            ((pos + 8) <= ClientRecvBufs[index].Length))
        //        {
        //            byte[] resDataset = new byte[8];
        //            Buffer.BlockCopy(ClientRecvBufs[index], pos, resDataset, 0, 8);

        //            if ((resDataset[4] == (byte)'O') &&
        //                (resDataset[5] == (byte)'K'))
        //            {
        //                LogFile.WriteLog($"LED TCP Client Receive Success");
        //            }

        //            // 데이터 지우기
        //            byte[] tempdata = new byte[1000];
        //            Array.Clear(tempdata, 0, tempdata.Length);
        //            Buffer.BlockCopy(ClientRecvBufs[index], pos + 8, tempdata, 0, 1000 - (pos + 8));

        //            Array.Clear(ClientRecvBufs[index], 0, ClientRecvBufs[index].Length);
        //            Buffer.BlockCopy(tempdata, 0, ClientRecvBufs[index], 0, tempdata.Length);
        //            ClientRecvBufLastPoses[index] -= (pos + 8);
        //        }

        //        #endregion
        //    }
        //    catch (Exception ex)
        //    {
        //        LogFile.WriteLog($"LED TCP Client Events_StreamReceived Error {ex.Message}");
        //    }

        //}

        //private void Events_ServerDisconnected(object sender, DisconnectionEventArgs e)
        //{
        //    LogFile.WriteLog($"LED TCP Client {e.Client.IpPort} Disconnected");
        //}

        //private void Events_ServerConnected(object sender, ConnectionEventArgs e)
        //{
        //    LogFile.WriteLog($"LED TCP Client {e.Client.IpPort} Connected");
        //}

        //private void SendLEDData(WatsonTcpClient client, byte[] data)
        //{
        //    try
        //    {
                
        //        LogFile.WriteLog($"LED TCP Debug 1 : {client.Connected}");
        //        if (!client.Connected)
        //        {
        //            LogFile.WriteLog($"LED TCP Debug 1.1 : {client.Connected}");
        //            client.Connect();
        //            LogFile.WriteLog($"LED TCP Debug 1.2 : {client.Connected}");
        //        }
        //        LogFile.WriteLog($"LED TCP Debug 2");
        //        Task.Run(() => { client.SendAsync(data); });
        //    }
        //    catch(Exception ex)
        //    {
        //        LogFile.WriteLog($"SendLEDData Error {ex.Message}\n{ex.StackTrace}");
        //    }

        //}

        //public List<Tuple<string, int>> GetLEDList()
        //{
        //    List<Tuple<string, int>> LEDList = new List<Tuple<string, int>>();

        //    if (GlobalVariable.Instance.IsUseAdtronicLED || GlobalVariable.Instance.IsUsePCLED)
        //    {
        //        int cnt = int.Parse(Setting.INI.GetValue("LED", "Count"));

        //        for (int i = 1; i <= cnt; i++)
        //        {
        //            string ip = Setting.INI.GetValue($"LED{i}", "IP");
        //            int port = int.Parse(Setting.INI.GetValue($"LED{i}", "Port"));

        //            LEDList.Add(new Tuple<string, int>(ip, port));
        //        }
        //    }

        //    return LEDList;
        //}

        List<Tuple<AdtronicInfo, string, int>> _LEDList = null;
        public List<Tuple<AdtronicInfo, string, int>> GetLEDList()
        {
            if (_LEDList == null)
            {
                _LEDList = new List<Tuple<AdtronicInfo, string, int>>();
                if (GlobalVariable.Instance.IsUseAdtronicLED || GlobalVariable.Instance.IsUsePCLED)
                {
                    int cnt = int.Parse(Setting.INI.GetValue("LED", "Count"));

                    for (int i = 1; i <= cnt; i++)
                    {
                        string ip = Setting.INI.GetValue($"LED{i}", "IP");
                        int port = int.Parse(Setting.INI.GetValue($"LED{i}", "Port"));
                        AdtronicInfo adinfo = new AdtronicInfo(ip, port);

                        _LEDList.Add(new Tuple<AdtronicInfo, string, int>(adinfo, ip, port));
                    }
                }
            }


            return _LEDList;
        }

        public void SendLED_Basicboard(AdtronicInfo client, string ip, int port)
        {
            bool IsSuccess = false;

            if (GlobalVariable.Instance.IsUseAdtronicLED)
            {
                string text = AppConfiguration.GetAppConfig("LED_Basicboard_Text");
                string fg = AppConfiguration.GetAppConfig("LED_Basicboard_Fg");
                int staytime = int.Parse(AppConfiguration.GetAppConfig("LED_Basicboard_Staytime"));
                int effectspeed = int.Parse(AppConfiguration.GetAppConfig("LED_Basicboard_Effectspeed"));
                bool isblink = bool.Parse(AppConfiguration.GetAppConfig("LED_Basicboard_Isblink"));

                // 이후 ip, port와 함께 처리할 작업

                List<Adtronic.TextColor> textcolor = new List<Adtronic.TextColor>();
                List<Adtronic.BackgroundColor> bgcolor = new List<Adtronic.BackgroundColor>();
                List<Adtronic.FontFamily> fontfamily = new List<Adtronic.FontFamily>();
                List<bool> isblink_list = new List<bool>();

                foreach (char t in fg)
                {
                    textcolor.Add(Adtronic.String2TextColor(t.ToString()));
                    bgcolor.Add(Adtronic.BackgroundColor.Black);
                    fontfamily.Add(Adtronic.FontFamily.GULIM);
                    isblink_list.Add(isblink);
                }

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendRoom(ip, port,
                //    Adtronic.Room.Room_1,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    (Adtronic.EffectSpeed)effectspeed,
                //    Adtronic.StayTime.Sec_3);

                byte[] result = Adtronic.SendRoomToBytes(ip, port,
                    Adtronic.Room.Room_1,
                    text,
                    textcolor,
                    bgcolor,
                    fontfamily,
                    isblink_list,
                    Adtronic.EffectOpen.MoveLeft,
                    Adtronic.EffectClose.MoveLeft,
                    (Adtronic.EffectSpeed)effectspeed,
                    Adtronic.StayTime.Sec_3);

                LogFile.WriteLog($"SendLED_Basicboard IP: {ip}, Port : {port}");
                client.SendData(result);
            }
            else if (GlobalVariable.Instance.IsUsePCLED)
            {
                string ledUrl = $"http://{ip}:{port}";
                JObject obj = new JObject();
                obj["led_mode"] = "0";

                IsSuccess = WebClientRequest.RequestPost(ledUrl, obj).IsSuccess;

                LogFile.WriteLog($"SendLED_Basicboard IP: {ip}, Port : {port}, Result : {IsSuccess}");
            }


            
        }

        public void SendLED_CarStop(AdtronicInfo client, string ip, int port)
        {
            bool IsSuccess = false;

            if (GlobalVariable.Instance.IsUseAdtronicLED)
            {
                bool isActivate = bool.Parse(AppConfiguration.GetAppConfig("LED_CarStop_IsActivate"));
                string text = AppConfiguration.GetAppConfig("LED_CarStop_Text");
                string fg = AppConfiguration.GetAppConfig("LED_CarStop_Fg");
                int staytime = int.Parse(AppConfiguration.GetAppConfig("LED_CarStop_Staytime"));
                int effectspeed = int.Parse(AppConfiguration.GetAppConfig("LED_CarStop_Effectspeed"));
                bool isblink = bool.Parse(AppConfiguration.GetAppConfig("LED_CarStop_Isblink"));


                // 이후 ip, port와 함께 처리할 작업

                if (!isActivate)
                    return;

                List<Adtronic.TextColor> textcolor = new List<Adtronic.TextColor>();
                List<Adtronic.BackgroundColor> bgcolor = new List<Adtronic.BackgroundColor>();
                List<Adtronic.FontFamily> fontfamily = new List<Adtronic.FontFamily>();
                List<bool> isblink_list = new List<bool>();

                foreach (char t in fg)
                {
                    textcolor.Add(Adtronic.String2TextColor(t.ToString()));
                    bgcolor.Add(Adtronic.BackgroundColor.Black);
                    fontfamily.Add(Adtronic.FontFamily.GULIM);
                    isblink_list.Add(isblink);
                }

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendRoom(ip, port,
                //    Adtronic.Room.Room_1,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    (Adtronic.EffectSpeed)effectspeed,
                //    Adtronic.StayTime.Sec_3);

                //IsSuccess = result.IsSuccess;
                /*
                Adtronic.LEDTcpAdtronic result = Adtronic.SendEventOn(ip, port,
                    text,
                    textcolor,
                    bgcolor,
                    fontfamily,
                    isblink_list,
                    Adtronic.EffectOpen.MoveLeft,
                    Adtronic.EffectClose.MoveLeft,
                    (Adtronic.EffectSpeed)effectspeed,
                    Adtronic.StayTime.Sec_3);
                */

                //byte[] result = Adtronic.SendRoomToBytes(ip, port,
                //   Adtronic.Room.Room_1,
                //   text,
                //   textcolor,
                //   bgcolor,
                //   fontfamily,
                //   isblink_list,
                //   Adtronic.EffectOpen.MoveLeft,
                //   Adtronic.EffectClose.MoveLeft,
                //   (Adtronic.EffectSpeed)effectspeed,
                //   Adtronic.StayTime.Sec_3);

                byte[] result = Adtronic.SendEventOnToBytes(ip, port,
                   text,
                   textcolor,
                   bgcolor,
                   fontfamily,
                   isblink_list,
                   Adtronic.EffectOpen.MoveLeft,
                   Adtronic.EffectClose.MoveLeft,
                   (Adtronic.EffectSpeed)effectspeed,
                   Adtronic.StayTime.Sec_3);

                LogFile.WriteLog($"SendLED_CarStop IP: {ip}, Port : {port}");
                client.SendData(result);
            }
            else if (GlobalVariable.Instance.IsUsePCLED)
            {
                string ledUrl = $"http://{ip}:{port}";
                JObject obj = new JObject();
                obj["led_mode"] = "1";

                IsSuccess = WebClientRequest.RequestPost(ledUrl, obj).IsSuccess;
                LogFile.WriteLog($"SendLED_CarStop IP: {ip}, Port : {port}, Result : {IsSuccess}");
            }


            
        }

        public void SendLED_Remaining(AdtronicInfo client, string ip, int port)
        {
            bool IsSuccess = false;

            if (GlobalVariable.Instance.IsUseAdtronicLED)
            {
                bool isActivate = bool.Parse(AppConfiguration.GetAppConfig("LED_Remaining_IsActivate"));
                int remain_time = int.Parse(AppConfiguration.GetAppConfig("LED_Remaining_Remain_time"));
                string text = AppConfiguration.GetAppConfig("LED_Remaining_Text");
                string fg = AppConfiguration.GetAppConfig("LED_Remaining_Fg");
                int staytime = int.Parse(AppConfiguration.GetAppConfig("LED_Remaining_Staytime"));
                int effectspeed = int.Parse(AppConfiguration.GetAppConfig("LED_Remaining_Effectspeed"));
                bool isblink = bool.Parse(AppConfiguration.GetAppConfig("LED_Remaining_Isblink"));


                // 이후 ip, port와 함께 처리할 작업

                if (!isActivate)
                    return;

                List<Adtronic.TextColor> textcolor = new List<Adtronic.TextColor>();
                List<Adtronic.BackgroundColor> bgcolor = new List<Adtronic.BackgroundColor>();
                List<Adtronic.FontFamily> fontfamily = new List<Adtronic.FontFamily>();
                List<bool> isblink_list = new List<bool>();

                foreach (char t in fg)
                {
                    textcolor.Add(Adtronic.String2TextColor(t.ToString()));
                    bgcolor.Add(Adtronic.BackgroundColor.Black);
                    fontfamily.Add(Adtronic.FontFamily.GULIM);
                    isblink_list.Add(isblink);
                }

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendRoom(ip, port,
                //    Adtronic.Room.Room_1,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    (Adtronic.EffectSpeed)effectspeed,
                //    Adtronic.StayTime.Sec_3);

                //IsSuccess = result.IsSuccess;

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendEventOn(ip, port,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    Adtronic.EffectSpeed.Speed_3,
                //    Adtronic.StayTime.Sec_3);

                //byte[] result = Adtronic.SendRoomToBytes(ip, port,
                //   Adtronic.Room.Room_1,
                //   text,
                //   textcolor,
                //   bgcolor,
                //   fontfamily,
                //   isblink_list,
                //   Adtronic.EffectOpen.MoveLeft,
                //   Adtronic.EffectClose.MoveLeft,
                //   (Adtronic.EffectSpeed)effectspeed,
                //   Adtronic.StayTime.Sec_3);

                byte[] result = Adtronic.SendEventOnToBytes(ip, port,
                  text,
                  textcolor,
                  bgcolor,
                  fontfamily,
                  isblink_list,
                  Adtronic.EffectOpen.MoveLeft,
                  Adtronic.EffectClose.MoveLeft,
                  (Adtronic.EffectSpeed)effectspeed,
                  Adtronic.StayTime.Sec_3);

                LogFile.WriteLog($"SendLED_Remaining IP: {ip}, Port : {port}");
                client.SendData(result);
            }
            else if (GlobalVariable.Instance.IsUsePCLED)
            {
                string ledUrl = $"http://{ip}:{port}";
                JObject obj = new JObject();
                obj["event_code"] = "-1";
                obj["mode"] = "1";
                obj["useonce"] = "false";
                obj["useslide"] = "true";
                obj["slidespeed"] = "3";
                obj["waitsec"] = "3";
                obj["image"] = Convert.ToBase64String(File.ReadAllBytes(@"Images\Remaining.png"));

                IsSuccess = WebClientRequest.RequestPost(ledUrl, obj).IsSuccess;
                LogFile.WriteLog($"SendLED_Remaining IP: {ip}, Port : {port}, Result : {IsSuccess}");
            }


            
        }

        public void SendLED_Extend(AdtronicInfo client, string ip, int port)
        {
            bool IsSuccess = false;

            if (GlobalVariable.Instance.IsUseAdtronicLED)
            {
                bool isActivate = bool.Parse(AppConfiguration.GetAppConfig("LED_Extend_IsActivate"));
                string text = AppConfiguration.GetAppConfig("LED_Extend_Text");
                string fg = AppConfiguration.GetAppConfig("LED_Extend_Fg");
                int staytime = int.Parse(AppConfiguration.GetAppConfig("LED_Extend_Staytime"));
                int effectspeed = int.Parse(AppConfiguration.GetAppConfig("LED_Extend_Effectspeed"));
                bool isblink = bool.Parse(AppConfiguration.GetAppConfig("LED_Extend_Isblink"));

                // 이후 ip, port와 함께 처리할 작업

                if (!isActivate)
                    return;

                List<Adtronic.TextColor> textcolor = new List<Adtronic.TextColor>();
                List<Adtronic.BackgroundColor> bgcolor = new List<Adtronic.BackgroundColor>();
                List<Adtronic.FontFamily> fontfamily = new List<Adtronic.FontFamily>();
                List<bool> isblink_list = new List<bool>();

                foreach (char t in fg)
                {
                    textcolor.Add(Adtronic.String2TextColor(t.ToString()));
                    bgcolor.Add(Adtronic.BackgroundColor.Black);
                    fontfamily.Add(Adtronic.FontFamily.GULIM);
                    isblink_list.Add(isblink);
                }

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendRoom(ip, port,
                //    Adtronic.Room.Room_1,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    (Adtronic.EffectSpeed)effectspeed,
                //    Adtronic.StayTime.Sec_3);

                //IsSuccess = result.IsSuccess;

                //Adtronic.LEDTcpAdtronic result = Adtronic.SendEventOn(ip, port,
                //    text,
                //    textcolor,
                //    bgcolor,
                //    fontfamily,
                //    isblink_list,
                //    Adtronic.EffectOpen.MoveLeft,
                //    Adtronic.EffectClose.MoveLeft,
                //    Adtronic.EffectSpeed.Speed_3,
                //    Adtronic.StayTime.Sec_3);

                //byte[] result = Adtronic.SendRoomToBytes(ip, port,
                //   Adtronic.Room.Room_1,
                //   text,
                //   textcolor,
                //   bgcolor,
                //   fontfamily,
                //   isblink_list,
                //   Adtronic.EffectOpen.MoveLeft,
                //   Adtronic.EffectClose.MoveLeft,
                //   (Adtronic.EffectSpeed)effectspeed,
                //   Adtronic.StayTime.Sec_3);

                byte[] result = Adtronic.SendEventOnToBytes(ip, port,
                   text,
                   textcolor,
                   bgcolor,
                   fontfamily,
                   isblink_list,
                   Adtronic.EffectOpen.MoveLeft,
                   Adtronic.EffectClose.MoveLeft,
                   (Adtronic.EffectSpeed)effectspeed,
                   Adtronic.StayTime.Sec_3);

                LogFile.WriteLog($"SendLED_Extend IP: {ip}, Port : {port}");
                client.SendData(result);
            }
            else if (GlobalVariable.Instance.IsUsePCLED)
            {
                string ledUrl = $"http://{ip}:{port}";
                JObject obj = new JObject();
                obj["event_code"] = "-1";
                obj["mode"] = "1";
                obj["useonce"] = "false";
                obj["useslide"] = "true";
                obj["slidespeed"] = "3";
                obj["waitsec"] = "3";
                obj["image"] = Convert.ToBase64String(File.ReadAllBytes(@"Images\Extend.png"));

                IsSuccess = WebClientRequest.RequestPost(ledUrl, obj).IsSuccess;

                LogFile.WriteLog($"SendLED_Extend IP: {ip}, Port : {port}, Result : {IsSuccess}");
            }


           
        }

        public void SendLED_EventOff(AdtronicInfo client, string ip, int port)
        {
            bool IsSuccess = false;

            if (GlobalVariable.Instance.IsUseAdtronicLED)
            {
                //Adtronic.LEDTcpAdtronic result = Adtronic.SendEventOff(ip, port);
                //IsSuccess = result.IsSuccess;

                byte[] result = Adtronic.SendEventOffToBytes(ip, port);

                LogFile.WriteLog($"Send EventOff IP: {ip}, Port : {port}");
                client.SendData(result);
            }
            else if (GlobalVariable.Instance.IsUsePCLED)
            {
                string ledUrl = $"http://{ip}:{port}";
                JObject obj = new JObject();
                obj["event_code"] = "-1";
                obj["mode"] = "2";

                IsSuccess = WebClientRequest.RequestPost(ledUrl, obj).IsSuccess;

                LogFile.WriteLog($"SendLED_EventOff IP: {ip}, Port : {port}, Result : {IsSuccess}");
            }

        }

        #endregion
    }
}

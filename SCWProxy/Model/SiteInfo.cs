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
using static IctSkCommon.LED.Dabit;
using IctSkCommon.LED;
using System.Threading;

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
        private static bool ChangeSigColorToRed { set; get; }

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

                SignalColor NowSigColor = SignalColor.Signal_Unknown;

                switch (ground_light_idx)
                {
                    case 1:
                        {
                            NowSigColor = SignalColor.Signal_Red;
                            break;
                        }
                    case 2:
                        {
                            NowSigColor = SignalColor.Signal_Green;
                            break;
                        }
                    default:
                        {
                            return;
                        }
                }

                SignalChange(NowSigColor);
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

            DeviceInfo BackLEDInfo = DeviceList.FirstOrDefault(x => x.DevType == "032");

            if (SigColor == color)
                return;

            // 제천 후면 전광판에 우회전 문구 전송
            if (SigColor == SignalColor.Signal_Red && color == SignalColor.Signal_Green)
            {
                ChangeSigColorToRed = false;

                if (BackLEDInfo != null)
                {
                    Task.Run(() => SendBackLED(BackLEDInfo));
                }
            } else if (SigColor == SignalColor.Signal_Green && color == SignalColor.Signal_Red)
            {
                ChangeSigColorToRed = true;
            }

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

        private async Task SendBackLED(DeviceInfo BackLEDInfo)
        {
            try
            {
                DateTime dt = DateTime.Now;

                string Text1 = "우측 횡단보도";
                string Text2 = "보행자 통행중";

                List<PropertyColor> TextColor1 = new List<PropertyColor>();
                List<PropertyColor> TextColor2 = new List<PropertyColor>();
                List<PropertyColor> BackGroundColor1 = new List<PropertyColor>();
                List<PropertyColor> BackGroundColor2 = new List<PropertyColor>();

                for (int i = 0; i < Text1.Length; i++)
                {
                    if (i == 0 || i == 1)
                        TextColor1.Add(PropertyColor.Red);
                    else
                        TextColor1.Add(PropertyColor.White);

                    BackGroundColor1.Add(PropertyColor.Black);
                }

                for (int i = 0; i < Text2.Length; i++)
                {
                    if (i == 4 || i == 5 || i == 6)
                        TextColor2.Add(PropertyColor.Red);
                    else
                        TextColor2.Add(PropertyColor.White);

                    BackGroundColor2.Add(PropertyColor.Black);
                }

                int cnt = 0;

                // 전광판 문구 교차 표출 (주기 3초)
                while (!ChangeSigColorToRed)
                {
                    LEDTcpDabit result = null;
                    Thread.Sleep(1500);

                    cnt++;

                    if (cnt % 2 == 1)
                    {
                        result = Dabit.SendMessageJC(BackLEDInfo.IP, BackLEDInfo.Port, 0, Text1, TextColor1, BackGroundColor1, StayTime.Sec_3, Effect.Stop, EffectSpeed.Speed_5);
                    }
                    else if (cnt % 2 == 0)
                    {
                        result = Dabit.SendMessageJC(BackLEDInfo.IP, BackLEDInfo.Port, 0, Text2, TextColor2, BackGroundColor2, StayTime.Sec_3, Effect.Stop, EffectSpeed.Speed_5);
                    }

                    if (result.IsSuccess)
                    {
                        LogFile.WriteLog($"[{SiteID}] LED 전광판 실시간 전송 완료...{cnt}");
                    }
                    else
                    {
                        LogFile.WriteLog($"[{SiteID}] LED 전광판 실시간 전송 실패");
                        return;
                    }
                }

                // 신호등 변경시, 문구 표출 (주기 1초)
                if (cnt % 2 == 1)
                {
                    Dabit.SendMessageJC(BackLEDInfo.IP, BackLEDInfo.Port, 0, Text1, TextColor1, BackGroundColor1, StayTime.Sec_1, Effect.Stop, EffectSpeed.Speed_5);
                }
                else if (cnt % 2 == 0)
                {
                    Dabit.SendMessageJC(BackLEDInfo.IP, BackLEDInfo.Port, 0, Text2, TextColor2, BackGroundColor2, StayTime.Sec_1, Effect.Stop, EffectSpeed.Speed_5);
                }

                TimeSpan ts = DateTime.Now - dt;

                LogFile.WriteLog($"[{SiteID}] LED 전광판 실시간 전송 종료...{ts}ms");
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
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


        public async Task SignalChange(SignalColor color, bool isflash, bool isextend, int remainingtime)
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
            }
            else if (color == SignalColor.Signal_Green)
            {
                OperMsg = $"신호정보가 수신 되었습니다. {SigColor} => {color}";
                //RemainingTime = $"{remainingtime.ToString()}초";
                IsFlash = isflash ? "O" : "X";

                //IsExtend = isextend ? "O" : "X";
                if (isextend)
                {
                    IsExtend = "O";
                    RemainingTime = "";
                    ExtendTime = $"{remainingtime.ToString()}초";
                }
                else
                {
                    IsExtend = "X";
                    RemainingTime = $"{remainingtime.ToString()}초";
                    ExtendTime = "";
                }
            }

            if (SigColor != color)
            {
                // SCWSrv에 데이터 전달
                String data = MakeSignalData(color);
                SendSCWSrv(data);
            }

            LogFile.WriteLog($"SiteID : {SiteID}, SigColor : {(color == SignalColor.Signal_Red ? "Red" : "Green")}, RemainingTime : {RemainingTime}, IsFlash : {IsFlash}, IsExtend : {IsExtend}", "Sock_OnReceive");

            SigColor = color;
            prvisflash = isflash;
            prvisextend = isextend;
            prvremainingtime = remainingtime;

            String strSendData = MakeSignalData(color, isflash, isextend, remainingtime);

            // 신호 연장 인식 서버에 데이터 전달
            SendExtendDetectServer(strSendData);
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

        bool IsExtendDevice = false;

        //한 패킷에 전체 데이터를 보내지 않을 경우가 대다수이므로 전에 패킷을 저장 (hex 문자열 형태)
        // EX) 0A7E
        byte[] RecvPrvData = null;

        public void ConnectDev()
        {
            foreach(DeviceInfo dev in DeviceList)
            {
                // 신호제어기/신호연계모듈은 별도로 접속한다.
                if(dev.DevType == "027" || dev.DevType == "028")
                {
                    DisconnectDev();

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

                        

                    CurSelDevice = dev;
                    break;
                }
            }
        }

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
                System.Diagnostics.Debug.WriteLine("Recv Data =>" + hexstr);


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

                            // 비원 이미지 처리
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
    }
}

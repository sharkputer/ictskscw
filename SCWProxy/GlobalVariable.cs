using Gma.System.MouseKeyHook;
using IctSkCommon;
using IctSkCommon.Utils;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SCWProxy.Model;
using SCWProxy.RelaySocket;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SCWProxy
{
    public static class PathInfo
    {
        public static class DBBackup
        {
            #region [ Prop ]

            public static readonly string Folder = @"DBBackup";

            #endregion

            #region [ Func ]

            public static void ConfirmInit()
            {
                ServerInfo.ConfirmInit();
                SiteInfo.ConfirmInit();
            }

            #endregion

            #region [ Class ]

            public static class ServerInfo
            {
                #region [ Prop ]

                public static readonly string Folder = $@"{DBBackup.Folder}\ServerInfo";
                public static readonly string ServerInfoJson = $@"{Folder}\ServerInfo.json";

                #endregion

                #region [ Func ]

                public static void ConfirmInit()
                {
                    ConfirmAndCreateFolder(Folder);
                    ConfirmAndCreateWriteFile(ServerInfoJson, new JObject().ToString());
                }

                #endregion

            }

            public static class SiteInfo
            {
                #region [ Prop ]

                public static readonly string Folder = $@"{DBBackup.Folder}\SiteInfo";
                public static readonly string SiteInfoJson = $@"{Folder}\SiteInfo.json";

                #endregion

                #region [ Func ]

                public static void ConfirmInit()
                {
                    ConfirmAndCreateFolder(Folder);
                    ConfirmAndCreateWriteFile(SiteInfoJson, new JObject().ToString());
                }

                #endregion
            }

            #endregion
        }

        public static void ConfirmAndCreateFolder(string Path)
        {
            if (Directory.Exists(Path) == false)
                Directory.CreateDirectory(Path);
        }

        public static void ConfirmAndDeleteFolder(string Path)
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, true);
        }

        public static void ConfirmAndCreateWriteFile(string path, string write)
        {
            if (File.Exists(path) == false)
                File.WriteAllText(path, write);
        }

        public static void ConfirmAndDeleteFile(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    public enum SignalColor
    {
        Signal_Red = 0,
        Signal_Green = 1,
        Signal_Unknown = 2,
    };


    public class GlobalVariable
    {

        #region [ Singleton ]

        public static GlobalVariable Instance => Nested.Instance;

        private class Nested
        {
            static Nested()
            {

            }

            public static readonly GlobalVariable Instance = new GlobalVariable();
        }

        #endregion [ Singleton ]

        #region [ Field ]
        public DatabaseInfo DBInfo { set; get; }

        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return (this._Sites) ?? (this._Sites = new ObservableCollection<SiteInfo>()); }
        }

        public string WebSvrIP = "127.0.0.1";
        public int WebSvrPort = 9300;

        public String UserID { set; get; }
        public String AuthToken { set; get; }

        public ServerInfo CudoIntellivixModule { set; get; }
        public ServerInfo SCWServer { set; get; }
        public ServerInfo ThisServer { set; get; }
        public ServerInfo ExtendDetectServer { get; set; } = new ServerInfo();

        public bool IsUseExtend { get; set; } = false;
        public bool IsUseSerial { get; set; } = false;
        public int SendSerialIntervalMs { get; set; } = 100;
        public bool IsUseAdtronicLED { get; set; } = false;
        public bool IsUsePCLED { get; set; } = false;
        public int LEDRemainTime { get; set; } = -1;
        public bool Logging_IsShowSerialSend = true;
        public bool Logging_IsShowSerialRecv = true;
        public int ManualSend_ExtendTime = 0;
        public bool ManualSend_IsActivate = false;

        public bool IsUseCudo { get; set; } = false;

        private IKeyboardMouseEvents m_GlobalHook { get; set; } = null;
        public bool IsUseRemote { get; set; } = false;
        public bool IsExtendManualModeActivate { get; set; } = false;
        public bool IsExtendManual { get; set; } = false;
        public MainWindow MainWin { set; get; }

        #endregion

        private GlobalVariable()
        {
            //Init();
        }

        public void Init()
        {
            LoadSystemInfo();

            if(IsUseExtend)
            {
                LoadLocalData();
            }
            else
            {
                PathInfo.DBBackup.ConfirmInit();

                DBInfo = new DatabaseInfo();

                DBInfo.LoadDBInfo();

                LoadAuthInfo();

                LoadServerInfo();

                LoadSCWSiteInfo();

            }

        }

        private void LoadSystemInfo()
        {
            try
            {
                IsUseExtend = bool.Parse((AppConfiguration.GetAppConfig("IsUseExtend") == null ? "False" : AppConfiguration.GetAppConfig("IsUseExtend")));
                IsUseSerial = bool.Parse((AppConfiguration.GetAppConfig("IsUseSerial") == null ? "False" : AppConfiguration.GetAppConfig("IsUseSerial")));
                SendSerialIntervalMs = int.Parse((AppConfiguration.GetAppConfig("SendSerialIntervalMs") == null ? "100" : AppConfiguration.GetAppConfig("SendSerialIntervalMs")));
                IsUseAdtronicLED = bool.Parse((AppConfiguration.GetAppConfig("IsUseAdtronicLED") == null ? "False" : AppConfiguration.GetAppConfig("IsUseAdtronicLED")));
                IsUsePCLED = bool.Parse((AppConfiguration.GetAppConfig("IsUsePCLED") == null ? "False" : AppConfiguration.GetAppConfig("IsUsePCLED")));
            }
            catch { IsUseExtend = false; }
        }

        #region [ Load Local Data ]

        void LoadLocalData()
        {

            Setting.INI.Path = @"Setting\Setting.ini";

            WebSvrIP = Setting.INI.GetValue("WebSvr", "IP") != "" ? Setting.INI.GetValue("WebSvr", "IP") : "127.0.0.1";
            WebSvrPort = Setting.INI.GetValue("WebSvr", "Port") != "" ? int.Parse(Setting.INI.GetValue("WebSvr", "Port")) : 9300;

            string DetectSvrIP = Setting.INI.GetValue("DetectSvr", "IP") != "" ? Setting.INI.GetValue("DetectSvr", "IP") : "127.0.0.1";
            int DetectSvrPort = Setting.INI.GetValue("DetectSvr", "Port") != "" ? int.Parse(Setting.INI.GetValue("DetectSvr", "Port")) : 9874;
            
            string SigIP = Setting.INI.GetValue("Sig", "IP") != "" ? Setting.INI.GetValue("Sig", "IP") : "127.0.0.1";
            int SigPort = Setting.INI.GetValue("Sig", "Port") != "" ? int.Parse(Setting.INI.GetValue("Sig", "Port")) : 4470;
           
            string SCWIP = Setting.INI.GetValue("SCWSvr", "IP") != "" ? Setting.INI.GetValue("SCWSvr", "IP") : "127.0.0.1";
            int SCWPort = Setting.INI.GetValue("SCWSvr", "Port") != "" ? int.Parse(Setting.INI.GetValue("SCWSvr", "Port")) : 9081;

            LEDRemainTime = int.Parse((AppConfiguration.GetAppConfig("LED_Remaining_Remain_time") == null ? "-1" : AppConfiguration.GetAppConfig("LED_Remaining_Remain_time")));

            SCWServer = new ServerInfo();
            SCWServer.IP = SCWIP;
            SCWServer.Port = SCWPort;

            ResetLocalSite(SigIP, SigPort);

            #region [ Server ]

            ExtendDetectServer = new ServerInfo();
            ExtendDetectServer.IP = DetectSvrIP;
            ExtendDetectServer.Port = DetectSvrPort;

            #endregion


            IsUseRemote = bool.Parse((AppConfiguration.GetAppConfig("IsUseRemote") == null ? "False" : AppConfiguration.GetAppConfig("IsUseRemote")));
            if (IsUseRemote)
            {
                InitRemote();
            }
        }

        #region [ Remote ]

        public void InitRemote()
        {
            m_GlobalHook = Hook.GlobalEvents();

            m_GlobalHook.KeyPress += GlobalHookKeyPress;
            m_GlobalHook.KeyDown += M_GlobalHook_KeyDown;
        }

        private void M_GlobalHook_KeyDown(object sender, KeyEventArgs e)
        {
            //Console.WriteLine("KeyDown: \t{0}", e.KeyCode);

            if (e.KeyCode == Keys.Tab ||
                e.KeyCode == Keys.B)
            {
                IsExtendManualModeActivate = !IsExtendManualModeActivate;
                LogFile.WriteLog($"[수동연장모드] 현재 활성화 상태 : {IsExtendManualModeActivate}");
            }
            else if (e.KeyCode == Keys.Up ||
                e.KeyCode == Keys.PageUp)
            {
                if (IsExtendManualModeActivate)
                {
                    IsExtendManual = true;
                    LogFile.WriteLog($"[수동연장모드] 연장 상태 : {IsExtendManualModeActivate}");
                }
            }
            else if (e.KeyCode == Keys.Down ||
                e.KeyCode == Keys.Next)
            {
                if (IsExtendManualModeActivate)
                {
                    IsExtendManual = false;
                    LogFile.WriteLog($"[수동연장모드] 연장 상태 : {IsExtendManualModeActivate}");
                }
            }
        }

        public void DeinitRemote()
        {
            if (m_GlobalHook != null)
            {
                m_GlobalHook.KeyPress -= GlobalHookKeyPress;

                m_GlobalHook.Dispose();
            }
        }

        private void GlobalHookKeyPress(object sender, KeyPressEventArgs e)
        {
            Console.WriteLine("KeyPress: \t{0}", e.KeyChar);
        }

        #endregion [ Remote ]

        public void ResetLocalSite(string ip, int port)
        {
            if (Sites.Count > 0)
            {
                Sites[0].DisconnectDev();

            }
            Sites.Clear();

            SiteInfo site = new SiteInfo();
            string siteid = Setting.INI.GetValue("Site", "ID") != "" ? Setting.INI.GetValue("Site", "ID") : "S0001";
            site.SiteID = siteid;

            DeviceInfo dev = new DeviceInfo();
            dev.IP = ip;
            dev.Port = port;

            if (IsUseSerial)
                dev.DevType = "030";
            else
                dev.DevType = "027";

            //var t = site.GetLEDList();
            //site.GetLEDList().ForEach((e) => {
            //    site.SendLED_Basicboard(e.Item1, e.Item2, e.Item3);
            //    Task.Run(() => site.SendLED_Basicboard(e.Item1, e.Item2, e.Item3));
            //});
            site.DeviceList.Add(dev);
            site.ConnectDev();

            Sites.Add(site);

            site.GetLEDList().ForEach((e) => {
                Task.Run(async () => {
                    //site.SendLED_EventOff(e.Item1, e.Item2, e.Item3);
                    //await Task.Delay(TimeSpan.FromMilliseconds(10));
                    site.SendLED_Basicboard(e.Item1, e.Item2, e.Item3);
                });
            });
        }

        #endregion


        #region [ Load Data ]

        public void LoadAuthInfo()
        {
            UserID = (AppConfiguration.GetAppConfig("UserID") == null ? "SYSTEM" : AppConfiguration.GetAppConfig("UserID"));
            AuthToken = (AppConfiguration.GetAppConfig("AuthToken") == null ? "********" : AppConfiguration.GetAppConfig("AuthToken"));
        }

        public ServerInfo GetServerInfo(String id)
        {
            ServerInfo server = null;

            String strQuery = $"SELECT * FROM tb_server_info WHERE server_id='{id}' ";

            String strCon = GlobalVariable.Instance.DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            server = new ServerInfo();
                            server.Type = reader["server_type_cd"].ToString();
                            server.IP = reader["server_ip"].ToString();
                            server.Port = reader["server_port"].ToInt();
                            server.ConID = reader["server_con_id"].ToString();
                            server.ConPwd = reader["server_con_pwd"].ToString();
                            server.Name = reader["server_name"].ToString();
                            server.CompanyCD = reader["company_cd"].ToString();
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return null;
            }

            return server;
        }

        public void LoadServerInfo()
        {
            try { IsUseCudo = bool.Parse((AppConfiguration.GetAppConfig("IsUseCudo") == null ? "false" : AppConfiguration.GetAppConfig("IsUseCudo"))); }
            catch { IsUseCudo = false; }

            String cudoId = (AppConfiguration.GetAppConfig("Intellivix") == null ? "0" : AppConfiguration.GetAppConfig("Intellivix"));
            CudoIntellivixModule = GetServerInfo(cudoId);

            if(CudoIntellivixModule == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(CudoIntellivixModule)))
                {
                    LogFile.WriteLog("Load Save Data => CudoIntellivixModule");
                    CudoIntellivixModule = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(CudoIntellivixModule)].ToString());
                }
                else
                {
                    // Default Cudo Info
                    CudoIntellivixModule = new ServerInfo();
                    CudoIntellivixModule.IP = "127.0.0.1";
                    CudoIntellivixModule.Port = 9874;
                }
            }
            else
            {
                // 쿠도 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(CudoIntellivixModule)] = JObject.Parse(JsonConvert.SerializeObject(CudoIntellivixModule));
                File.WriteAllText(path, Sinfo.ToString());
            }

            String SCWSvrId = (AppConfiguration.GetAppConfig("SCWSvr") == null ? "0" : AppConfiguration.GetAppConfig("SCWSvr"));
            SCWServer = GetServerInfo(SCWSvrId);

            if (SCWServer == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(SCWServer)))
                {
                    LogFile.WriteLog("Load Save Data => SCWServer");
                    SCWServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(SCWServer)].ToString());
                }
                else
                {
                    // Default SCWServer Info
                    SCWServer = new ServerInfo();
                    SCWServer.IP = "127.0.0.1";
                    SCWServer.Port = 9874;
                }
            }
            else
            {
                // SCW 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(SCWServer)] = JObject.Parse(JsonConvert.SerializeObject(SCWServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            // 패스넷 서버
            String ThisSvrId = (AppConfiguration.GetAppConfig("ThisID") == null ? "0" : AppConfiguration.GetAppConfig("ThisID"));
            ThisServer = GetServerInfo(ThisSvrId);

            if (ThisServer == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(ThisServer)))
                {
                    LogFile.WriteLog("Load Save Data => ThisServer");
                    ThisServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(ThisServer)].ToString());
                }
                else
                {
                    ThisServer = new ServerInfo();
                    ThisServer.IP = "127.0.0.1";
                    ThisServer.Port = 9300;
                }
            }
            else
            {
                // ThisSvr 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(ThisServer)] = JObject.Parse(JsonConvert.SerializeObject(ThisServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            WebSvrPort = ThisServer.Port;
            

        }

        public void LoadSCWSiteInfo()
        {
            string ThisID = (AppConfiguration.GetAppConfig("ThisID") == null ? "0" : AppConfiguration.GetAppConfig("ThisID"));
            String strQuery = $"SELECT * FROM tb_site_info WHERE site_type_cd='01' AND server_id ='{ThisID}' ORDER BY site_id ";

            String strCon = GlobalVariable.Instance.DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        while (reader.Read())
                        {
                            SiteInfo site = new SiteInfo();
                            site.SiteName = reader["site_name"].ToString();
                            site.ServerId = reader["server_id"].ToString().ToInt();
                            site.SiteDesc = reader["site_desc"].ToString();
                            site.SiteID = reader["site_id"].ToString();

                            site.SigugunCode = reader["sigugun_cd"].ToString();
                            site.DongCode = reader["dong_cd"].ToString();

                            site.Title = "[" + site.SiteID + "] " + site.SiteName;

                            LoadSCWDeviceInfo(site);

                            site.ConnectDev();

                            Sites.Add(site);
                        }

                        reader.Close();

                        conn.Close();
                    }
                }

                // 사이트 데이터 백업
                SaveSiteData();
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                LogFile.WriteLog("Load Save Data => LoadSCWSiteInfo");

                string path = PathInfo.DBBackup.SiteInfo.SiteInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                Sites.Clear();

                if (Sinfo.ContainsKey(nameof(Sites)))
                {
                    JArray sinfos = JArray.Parse(Sinfo[nameof(Sites)].ToString());

                    foreach (JObject sinfo in sinfos)
                    {
                        SiteInfo site = new SiteInfo();
                        site.Deserialize(sinfo);

                        Sites.Add(site);
                    }
                }

                return;
            }
        }

        public void SaveSiteData()
        {
            // 사이트 데이터 백업
            string path = PathInfo.DBBackup.SiteInfo.SiteInfoJson;
            JObject Sinfo = JObject.Parse(File.ReadAllText(path));

            JArray sinfos = new JArray();
            foreach (SiteInfo sinfo in Sites)
            {
                sinfos.Add(sinfo.Serialize());
            }

            Sinfo[nameof(Sites)] = sinfos;

            File.WriteAllText(path, Sinfo.ToString());
        }

        // device type code
        // 008 : 음성안내보조장치
        // 027 : 신호제어기
        // 028 : 신호연계모듈
        public void LoadSCWDeviceInfo(SiteInfo site)
        {
            // 신호 연계장치만 Load
            String strQuery = $"SELECT * FROM tb_device_info WHERE site_id = '{site.SiteID}' ";// +
                //$"AND (device_type_cd='008' OR device_type_cd='027' OR device_type_cd='028')";

            String strCon = GlobalVariable.Instance.DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        while (reader.Read())
                        {
                            String strDevType = reader["device_type_cd"].ToString();

                            DeviceInfo dev = new DeviceInfo();

                            dev.DBIdx = reader["device_id"].ToString().ToInt();
                            dev.ServerID = reader["server_id"].ToString().ToInt();
                            dev.SiteID = site.SiteID;
                            dev.IP = reader["device_ip"].ToString();
                            dev.Port = reader["device_port"].ToString().ToInt();
                            dev.UserID = reader["device_con_id"].ToString();
                            dev.UserPwd = reader["device_con_pwd"].ToString();
                            dev.Maker = reader["company_cd"].ToString();
                            dev.Model = reader["model_name"].ToString();
                            dev.DevName = reader["device_name"].ToString();
                            dev.DevType = strDevType;
                            dev.Site = site;

                            // Event Group ID 
                            dev.LoadEventGroupID();

                            site.DeviceList.Add(dev);
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }

        public void InsertSiteInfo(SiteInfo s)
        {
            // DB에 사이트 정보 Insert 
            if (InsertSiteToDB(s))
            {
                // DB 장치 정보 Insert
                foreach (DeviceInfo dev in s.DeviceList)
                    InsertDevsToDB(dev);

                Sites.Add(s);

                SaveSiteData();
            }
        }

        public void DeleteSiteInfo(SiteInfo s)
        {
            if (DeleteSiteToDB(s))
            {
                Sites.Remove(s);

                SaveSiteData();
            }
        }

        public bool InsertSiteToDB(SiteInfo s)
        {
            string strQuery = $"INSERT INTO tb_site_info (site_id, site_name, reg_user_id, reg_date_time, site_type_cd) " +
                $"VALUES ('{s.SiteID}', '{s.SiteName}', 'SYSTEM', '{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', '01');";

            return (ExecuteQuery(strQuery) > 0);
        }

        public bool DeleteSiteToDB(SiteInfo s)
        {
            s.DisconnectDev();

            foreach(DeviceInfo dev in s.DeviceList)
            {
                DeleteDevToDB(dev);
            }

            string strQuery = $"DELETE FROM tb_site_info WHERE site_id='{s.SiteID}'";

            return (ExecuteQuery(strQuery) > 0);
        }

        public bool InsertDevsToDB(DeviceInfo dev)
        {
            string strQuery = $"INSERT INTO tb_device_info (site_id, device_type_cd, device_ip, device_port, company_cd, model_name, reg_user_id, reg_date_time) " +
                $"VALUES ('{dev.SiteID}', '{dev.DevType}', '{dev.IP}', {dev.Port}, '{dev.Maker}', '{dev.Model}', 'SYSTEM', '{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}');";

            strQuery += "SELECT max(device_id) FROM tb_device_info";
            bool bRet = false;

            try
            {
                string connStr = DBInfo.GetConnectString();

                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(@strQuery, conn);
                    int idx = (int)cmd.ExecuteScalar();
                    dev.DBIdx = idx;
                    bRet = true;
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"query ===> {strQuery} : {ex.Message}");
                return false;
            }


            return bRet;
        }

        public bool DeleteDevToDB(DeviceInfo dev)
        {
            string strQuery = $"DELETE FROM tb_device_info WHERE device_id={dev.DBIdx}";

            return (ExecuteQuery(strQuery) > 0);
        }
        #endregion

        #region [ Utils ]
        public int ExecuteQuery(String strQuery)
        {
            int ret = 0;
            try
            {
                string connStr = DBInfo.GetConnectString();

                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(@strQuery, conn);
                    ret = cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"query ===> {strQuery} : {ex.Message}");
                return 0;
            }

            return ret;
        }

        public bool TestWebClient(string url)
        {
            bool result = false;

            try
            {

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                //request.ContentType = "application/json";
                request.Timeout = 2000;
                request.ContentLength = 0;

                //// POST할 데이타를 Request Stream에 쓴다
                //byte[] bytes = Encoding.ASCII.GetBytes("{}");
                //request.ContentLength = bytes.Length; // 바이트수 지정

                //using (Stream reqStream = request.GetRequestStream())
                //{
                //    reqStream.Write(bytes, 0, bytes.Length);
                //}


                // Response 처리
                string responseText = string.Empty;
                using (WebResponse resp = request.GetResponse())
                {
                    Stream respStream = resp.GetResponseStream();
                    using (StreamReader sr = new StreamReader(respStream))
                    {
                        responseText = sr.ReadToEnd();
                        result = true;
                    }
                }

            }
            catch (Exception ex)
            {

            }

            return result;
        }

        public bool TestTcp(string ip, int port)
        {
            bool result = false;

            Socket socket = null;
            try
            {
                socket = new Socket(
                    AddressFamily.InterNetwork,
                    SocketType.Stream,
                    ProtocolType.Tcp
                );

                socket.SetSocketOption(
                    SocketOptionLevel.Socket,
                    SocketOptionName.DontLinger,
                    false
                );
                

                IAsyncResult ret = socket.BeginConnect(ip, port, null, null);

                result = ret.AsyncWaitHandle.WaitOne(500, true);
            }
            catch { }
            finally
            {
                if (socket != null)
                {
                    socket.Close();
                }
            }
            return result;
        }

        public bool IsTcpPortAvailable(int tcpPort)
        {
            var ipgp = IPGlobalProperties.GetIPGlobalProperties();

            // Check ActiveConnection ports
            TcpConnectionInformation[] conns = ipgp.GetActiveTcpConnections();
            foreach (var cn in conns)
            {
                if (cn.LocalEndPoint.Port == tcpPort)
                {
                    return false;
                }
            }

            // Check LISTENING ports
            IPEndPoint[] endpoints = ipgp.GetActiveTcpListeners();
            foreach (var ep in endpoints)
            {
                if (ep.Port == tcpPort)
                {
                    return false;
                }
            }

            return true;
        }

        public List<SiteInfo> GetSiteByDevIP(string ip)
        {
            List<SiteInfo> DevSite = new List<SiteInfo>();

            foreach (var site in Sites)
            {
                if (site.FindDevByIP(ip) != null)
                    DevSite.Add(site);
            }

            return DevSite;
        }

        #endregion

    }

    public static class ExtensionClass
    {
        /// <summary>
        /// double -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this object arg)
        {
            return arg == null ? 0 : Convert.ToInt32(arg);
        }

        /// <summary>
        /// double -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this double? arg)
        {
            return arg == null ? 0 : Convert.ToInt32(arg);
        }

        /// <summary>
        /// string -> int
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static int ToInt(this string arg)
        {
            return arg == null ? 0 : (arg == "" ? 0 : Convert.ToInt32(arg));
        }

        /// <summary>
        /// string -> double
        /// </summary>
        /// <param name="arg"></param>
        /// <returns></returns>
        public static double ToDouble(this string arg)
        {
            return Convert.ToDouble(arg);
        }

        public static void AddOnUI<T>(this ICollection<T> collection, T item)
        {
            Action<T> addMethod = collection.Add;
            App.Current.Dispatcher.BeginInvoke(addMethod, item);
        }

    }
}

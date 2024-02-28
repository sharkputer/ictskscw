using EmergencyBellLib;
using IctSkCommon;
using IctSkCommon.Utils;
using log4net;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SCWSvr.LPR;
using SCWSvr.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWSvr
{
    public static class PathInfo
    {
        public static class DBBackup
        {
            #region [ Prop ]

            public static readonly string Folder = $@"{AppDomain.CurrentDomain.BaseDirectory}\DBBackup";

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

        public static class Failover
        {
            #region [ Prop ]

            public static readonly string Folder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Failover";

            #endregion

            #region [ Class ]

            public static class BeforeUpload
            {
                public static readonly string Folder = $@"{Failover.Folder}\BeforeUpload";
                public static string GetSaveFolderPath() { return $@"{Folder}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }
            }

            public static class Log
            {
                public static readonly string Folder = $@"{Failover.Folder}\Log";
            }

            #endregion
        }

        public static class Temp
        {
            #region [ Prop ]

            public static readonly string MainFolder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Temp";

            #endregion

            #region [ Func ]

            public static string SiteFolder(SiteInfo site) { return $@"{MainFolder}\{site.SiteID}"; }
            public static string SiteDayFolder(SiteInfo site) { return $@"{SiteFolder(site)}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }

            #endregion
        }

        public static class Result
        {
            #region [ Prop ]

            public static readonly string MainFolder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Result";

            #endregion

            #region [ Func ]

            public static string SiteFolder(SiteInfo site) { return $@"{MainFolder}\{site.SiteID}"; }
            public static string SiteDayFolder(SiteInfo site) { return $@"{SiteFolder(site)}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }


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
    };

    public class GlobalVariable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(GlobalVariable));

        #region [ Singleton ]

        private static GlobalVariable _Instance;
        private static readonly object locker = new object();

        public static GlobalVariable Instance()
        {
            lock (locker)
            {
                if (_Instance == null)
                    _Instance = new GlobalVariable();

                return _Instance;
            }
        }
        #endregion

        #region [ Field ]
        private DatabaseInfo _DBInfo;
        public DatabaseInfo DBInfo
        {
            get { return (this._DBInfo) ?? (this._DBInfo = new DatabaseInfo()); }
        }

        private DatabaseInfo _PlatformDBInfo;
        public DatabaseInfo PlatformDBInfo
        {
            get { return (this._PlatformDBInfo) ?? (this._PlatformDBInfo = new DatabaseInfo()); }
        }


        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return (this._Sites) ?? (this._Sites = new ObservableCollection<SiteInfo>()); }
        }

        //private ObservableCollection<ClientInfo> _Clients;
        //public ObservableCollection<ClientInfo> Clients
        //{
        //    get { return (this._Clients) ?? (this._Clients = new ObservableCollection<ClientInfo>()); }
        //}

        public String UserID { set; get; }
        public String AuthToken { set; get; }
        public String ClientID { set; get; }

        public ServerInfo IctSkAIModule { set; get; }
        public ClientInfo ClientInfo { set; get; }

        public bool IsSendTP { get; set; }
        public ServerInfo TPServer { get; set; }
        public ServerInfo WebPlatformServer { get; set; }
        public ServerInfo ImageServer { get; set; }
        public int WebServerPort { set; get; }

        public int TempSaveDay { get; set; }
        public int ResultSaveDay { get; set; }

        public bool IsUseFailover { get; set; }
        public double FailoverSavePercent { get; set; }
        public bool IsConnectUpload { get; set; } = false;

        public bool IsSendInnodepServer { get; set; }
        public ServerInfo InnodepServer { get; set; }
        public bool IsSendAuroraServer { get; set; }
        public ServerInfo AuroraEmergencyServer { get; set; }
        public AuroraEmergencyBellLib AuroraEmergencyServerLib { get; set; }
        public string SoundNum_StopLineNotComply { get; set; }
        public string SoundNum_StopLineComply { get; set; }
        public string SoundNum_StopLineNoCar { get; set; } 
        public string SoundNum_DetectBicycle { get; set; }
        public string SoundNum_SigRed { get; set; }
        public string SoundNum_DetectJaywalk { get; set; }
        public TimeSpan AuroraEmergencyBell_StartTime { get; set; }
        public TimeSpan AuroraEmergencyBell_EndTime { get; set; }

        //==============================================================================
        // [2020-11-29, By Pointor] - LPR Manager
        //==============================================================================
        public LPRManager LPREngine { set; get; }

        #endregion

        public GlobalVariable()
        {

        }

        public void Init()
        {
            log.Info("Init!!");

            PathInfo.DBBackup.ConfirmInit();

            log.Info("DB Info Load");
            DBInfo.LoadDBInfo();
            PlatformDBInfo.LoadDBInfo();

            log.Info("Load Web Server"); 
            LoadInitWebServerInfo();

            log.Info("Load Web Server");
            LPREngine = new LPRManager();

            log.Info("Load Web Server");
            LoadSCWSiteInfo();

            log.Info("Load Web Server");
            LoadClientInfo();

            log.Info("Load Web Server");
            LoadAuthInfo();

            LoadServerInfo();

            LoadSystemInfo();

            if (IsSendAuroraServer)
                LoadAuroraSoundNum();


            StartCheckTempResultData();

            StartFailoverData();
        }

        public void DeInit()
        {
            if (LPREngine != null)
            {
                LPREngine.Dispose();
            }
        }

        #region [ Temp & Result ]

        DateTime ThreadCheckTempResultData = DateTime.Now;

        public void StartCheckTempResultData()
        {
            Task t = Task.Run(() => CheckTempResultData());
        }

        public void StopCheckTempResultData()
        {
            ThreadCheckTempResultData = DateTime.Now;
        }

        public void RestartCheckTempResultData()
        {
            StopCheckTempResultData();
            StartCheckTempResultData();
        }

        async Task CheckTempResultData()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(2));

            while (DateTime.Compare(ThreadCheckTempResultData, CurrentThreadStartTime) <= 0)
            {
                try
                {
                    DeleteTemp();

                    DeleteResult();
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"CheckTempResultData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                }
                finally
                {
                    await Task.Delay(TimeSpan.FromHours(1));
                }
            }

        }

        void DeleteTemp()
        {
            DirectoryInfo TempDir = new DirectoryInfo(PathInfo.Temp.MainFolder);
            DateTime RemoveStartDay = DateTime.Now.AddDays(TempSaveDay * -1);

            foreach (DirectoryInfo TempSiteDir in TempDir.GetDirectories())
            {
                foreach (DirectoryInfo TempSiteDayDir in TempSiteDir.GetDirectories())
                {
                    try
                    {
                        DateTime DirDate = DateTime.ParseExact(TempSiteDayDir.Name, "yyyy-MM-dd", null);

                        if (DateTime.Compare(RemoveStartDay, DirDate) >= 0)
                        {
                            TempSiteDayDir.Delete(true);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogFile.WriteLog($"DeleteTemp() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                    }
                }
            }
        }

        void DeleteResult()
        {
            DirectoryInfo ResultDir = new DirectoryInfo(PathInfo.Result.MainFolder);
            DateTime RemoveStartDay = DateTime.Now.AddDays(ResultSaveDay * -1);

            foreach (DirectoryInfo ResultSiteDir in ResultDir.GetDirectories())
            {
                foreach (DirectoryInfo ResultSiteDayDir in ResultSiteDir.GetDirectories())
                {
                    try
                    {
                        DateTime DirDate = DateTime.ParseExact(ResultSiteDayDir.Name, "yyyy-MM-dd", null);

                        if (DateTime.Compare(RemoveStartDay, DirDate) >= 0)
                        {
                            ResultSiteDayDir.Delete(true);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogFile.WriteLog($"DeleteResult() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                    }
                }
            }
        }

        #endregion

        #region [ Failover ]

        DateTime ThreadFailoverData = DateTime.Now;

        public void StartFailoverData()
        {
            Task t = Task.Run(() => FailoverData());
        }

        public void StopFailoverData()
        {
            ThreadFailoverData = DateTime.Now;
        }

        public void RestartFailoverData()
        {
            StopFailoverData();
            StartFailoverData();
        }

        async Task FailoverData()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(2));

            while (DateTime.Compare(ThreadFailoverData, CurrentThreadStartTime) <= 0)
            {
                try
                {
                    CheckFailoverData();
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"FailoverData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                }
                finally
                {
                    await Task.Delay(TimeSpan.FromMinutes(5));
                }

            }
        }

        void CheckFailoverData()
        {
            DeleteFailoverData();

            if (IsConnectUpload)
            {
                DirectoryInfo FailoverDir = new DirectoryInfo(PathInfo.Failover.BeforeUpload.Folder);

                // 파일 쉐어링 안전 때문에 이틀 전날까지만
                DateTime SendStartDay = DateTime.Now.AddDays(-2);

                foreach (DirectoryInfo FailoverDataDir in FailoverDir.GetDirectories())
                {
                    DateTime DirDate = DateTime.ParseExact(FailoverDataDir.Name, "yyyy-MM-dd", null);

                    if (DateTime.Compare(SendStartDay, DirDate) >= 0)
                    {
                        SendFailoverData(FailoverDataDir);

                        if (FailoverDataDir.GetDirectories().Length == 0)
                            FailoverDataDir.Delete(true);
                    }
                }
            }
        }

        /// <summary>
        /// 남은 용량 체크 후 날짜 순으로 정렬 및 오래된 데이터 부터 삭제 작업 시작
        /// </summary>
        void DeleteFailoverData()
        {
            if (!IsDeleteSize())
                return;

            var OrderDir = new DirectoryInfo(PathInfo.Failover.BeforeUpload.Folder).GetDirectories().OrderBy(di => di.Name);

            foreach (DirectoryInfo di in OrderDir)
            {
                di.Delete(true);

                if (!IsDeleteSize())
                    break;
            }
        }

        bool IsDeleteSize()
        {
            bool IsDelete = false;

            string root = Path.GetPathRoot(System.Reflection.Assembly.GetEntryAssembly().Location);
            DriveInfo drive = new DriveInfo(root);

            long TotalSize = drive.TotalSize;
            long AvailableSize = drive.AvailableFreeSpace;
            double UseRatio = (double)(TotalSize - AvailableSize) / (double)TotalSize;

            if (UseRatio >= FailoverSavePercent)
                IsDelete = true;
            else
                IsDelete = false;

            return IsDelete;
        }

        void SendFailoverData(DirectoryInfo di)
        {
            foreach (DirectoryInfo FailoverData in di.GetDirectories())
            {
                try
                {
                    JObject Failoverjson = JObject.Parse(File.ReadAllText($@"{FailoverData.FullName}\Failover.json"));

                    SiteInfo site = new SiteInfo();
                    site.DeserializeFailover(Failoverjson);

                    foreach (var dinfo in site.DetectDic)
                    {
                        dinfo.Value.LPRImageFilename = $@"{FailoverData.FullName}\{dinfo.Key}\LPRImageFilename.jpg";
                        dinfo.Value.BackImageFilename = $@"{FailoverData.FullName}\{dinfo.Key}\BackImageFilename.jpg";

                        site.SaveDetectInfo(dinfo.Value);
                        site.InsertTimeLog(dinfo.Value);
                    }

                    FailoverData.Delete(true);
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"SendFailoverData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");

                }

            }
        }

        #endregion

        #region [ Load Data ]


        public void LoadInitWebServerInfo()
        {
            WebServerPort = (AppConfiguration.GetAppConfig("WebPort") == null ? 8080 : AppConfiguration.GetAppConfig("WebPort").ToInt());
        }


        public void LoadAuthInfo()
        {
            UserID = (AppConfiguration.GetAppConfig("UserID") == null ? "SYSTEM" : AppConfiguration.GetAppConfig("UserID"));
            AuthToken = (AppConfiguration.GetAppConfig("AuthToken") == null ? "********" : AppConfiguration.GetAppConfig("AuthToken"));
        }

        public void LoadSystemInfo()
        {
            TempSaveDay = int.Parse((AppConfiguration.GetAppConfig("TempSaveDay") == null ? "7" : AppConfiguration.GetAppConfig("TempSaveDay")));
            ResultSaveDay = int.Parse((AppConfiguration.GetAppConfig("ResultSaveDay") == null ? "7" : AppConfiguration.GetAppConfig("ResultSaveDay")));

            IsUseFailover = bool.Parse((AppConfiguration.GetAppConfig("IsUseFailover") == null ? "false" : AppConfiguration.GetAppConfig("IsUseFailover")));
            FailoverSavePercent = double.Parse((AppConfiguration.GetAppConfig("FailoverSaveDataDrivePercent") == null ? "0.8" : AppConfiguration.GetAppConfig("FailoverSaveDataDrivePercent")));

            // 최대치 조정
            FailoverSavePercent = FailoverSavePercent >= 0.8 ? 0.8 : FailoverSavePercent;
        }


        public ServerInfo GetServerInfo(String id)
        {
            ServerInfo server = null;

            String strQuery = $"SELECT * FROM tb_server_info WHERE server_id='{id}' ";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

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

        public void LoadAuroraSoundNum()
        {
            SoundNum_StopLineNotComply = (AppConfiguration.GetAppConfig("SoundNum_StopLineNotComply") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_StopLineNotComply"));
            SoundNum_StopLineComply = (AppConfiguration.GetAppConfig("SoundNum_StopLineComply") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_StopLineComply"));
            SoundNum_StopLineNoCar = (AppConfiguration.GetAppConfig("SoundNum_StopLineNoCar") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_StopLineNoCar"));
            SoundNum_DetectBicycle = (AppConfiguration.GetAppConfig("SoundNum_DetectBicycle") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_DetectBicycle"));
            SoundNum_SigRed = (AppConfiguration.GetAppConfig("SoundNum_SigRed") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_SigRed"));
            SoundNum_DetectJaywalk = (AppConfiguration.GetAppConfig("SoundNum_DetectJaywalk") == null ? "0" : AppConfiguration.GetAppConfig("SoundNum_DetectJaywalk"));

            string StartTime = (AppConfiguration.GetAppConfig("AuroraEmergencyBell_StartTime") == null ? "0700" : AppConfiguration.GetAppConfig("AuroraEmergencyBell_StartTime"));
            string EndTime = (AppConfiguration.GetAppConfig("AuroraEmergencyBell_EndTime") == null ? "2000" : AppConfiguration.GetAppConfig("AuroraEmergencyBell_EndTime"));

            AuroraEmergencyBell_StartTime = new TimeSpan(int.Parse(StartTime.Substring(0, 2)), int.Parse(StartTime.Substring(2, 2)), 0);
            AuroraEmergencyBell_EndTime = new TimeSpan(int.Parse(EndTime.Substring(0, 2)), int.Parse(EndTime.Substring(2, 2)), 0);
        }

        public void LoadClientInfo()
        {
            ClientID = (AppConfiguration.GetAppConfig("Client") == null ? "0" : AppConfiguration.GetAppConfig("Client"));

            String strQuery = $"SELECT * FROM tb_server_info WHERE server_id={ClientID} ";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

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
                            ClientInfo client = new ClientInfo();
                            client.ID = reader["server_id"].ToInt();
                            client.IP = reader["server_ip"].ToString();
                            client.Port = reader["server_port"].ToInt();

                            ClientInfo = client;
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogWriter.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }

        public void LoadServerInfo()
        {
            String IctSkAIModuleId = (AppConfiguration.GetAppConfig("AIModule") == null ? "0" : AppConfiguration.GetAppConfig("AIModule"));
            IctSkAIModule = GetServerInfo(IctSkAIModuleId);

            if (IctSkAIModule == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(IctSkAIModule)))
                {
                    LogFile.WriteLog("Load Save Data => IctSkAIModule");
                    IctSkAIModule = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(IctSkAIModule)].ToString());
                }
                else
                {
                    // Default IctSkAIModule Info
                    IctSkAIModule = new ServerInfo();
                    IctSkAIModule.IP = "127.0.0.1";
                    IctSkAIModule.Port = 9874;
                }
            }
            else
            {
                // IctSkAIModule 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(IctSkAIModule)] = JObject.Parse(JsonConvert.SerializeObject(IctSkAIModule));
                File.WriteAllText(path, Sinfo.ToString());
            }

            if (ClientInfo == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(ClientInfo)))
                {
                    LogFile.WriteLog("Load Save Data => ClientInfo");
                    ClientInfo = JsonConvert.DeserializeObject<ClientInfo>(Sinfo[nameof(ClientInfo)].ToString());
                }
                else
                {
                    // Default ClientInfo Info
                    ClientInfo = new ClientInfo();
                    ClientInfo.IP = "127.0.0.1";
                    ClientInfo.Port = 8000;
                }
            }
            else
            {
                // ClientInfo 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(ClientInfo)] = JObject.Parse(JsonConvert.SerializeObject(ClientInfo));
                File.WriteAllText(path, Sinfo.ToString());
            }

            String ImageServerId = (AppConfiguration.GetAppConfig("ImageServer") == null ? "8" : AppConfiguration.GetAppConfig("ImageServer"));
            ImageServer = GetServerInfo(ImageServerId);

            if (ImageServer == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(ImageServer)))
                {
                    LogFile.WriteLog("Load Save Data => ImageServer");
                    ImageServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(ImageServer)].ToString());
                }
                else
                {
                    // Default ClientInfo Info
                    ImageServer = new ServerInfo();
                    ImageServer.IP = "127.0.0.1";
                    ImageServer.Port = 8000;
                }
            }
            else
            {
                // ClientInfo 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(ImageServer)] = JObject.Parse(JsonConvert.SerializeObject(ImageServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            IsSendInnodepServer = bool.Parse(AppConfiguration.GetAppConfig("IsSendInnodepServer") == null ? "false" : AppConfiguration.GetAppConfig("IsSendInnodepServer"));
            if (IsSendInnodepServer)
            {
                string InnodepServerId = (AppConfiguration.GetAppConfig("InnodepServer") == null ? "55" : AppConfiguration.GetAppConfig("InnodepServer"));
                InnodepServer = GetServerInfo(InnodepServerId);
            }

            IsSendAuroraServer = bool.Parse(AppConfiguration.GetAppConfig("IsSendAuroraServer") == null ? "false" : AppConfiguration.GetAppConfig("IsSendAuroraServer"));
            if (IsSendInnodepServer)
            {
                string AuroraServerId = (AppConfiguration.GetAppConfig("AuroraEmergencyServer") == null ? "40" : AppConfiguration.GetAppConfig("AuroraEmergencyServer"));
                AuroraEmergencyServer = GetServerInfo(AuroraServerId);
                AuroraEmergencyServerLib = new AuroraEmergencyBellLib();
                AuroraEmergencyServerLib.ServerIP = AuroraEmergencyServer.IP;
                AuroraEmergencyServerLib.ServerPort = AuroraEmergencyServer.Port;
            }

            IsSendTP = bool.Parse(AppConfiguration.GetAppConfig("IsSendTP") == null ? "false" : AppConfiguration.GetAppConfig("IsSendTP"));
            if (IsSendTP)
            {
                string TPServerId = (AppConfiguration.GetAppConfig("TPServer") == null ? "40" : AppConfiguration.GetAppConfig("TPServer"));
                TPServer = GetServerInfo(TPServerId);
            }
            
            string WebPlatformServerId = (AppConfiguration.GetAppConfig("WebPlatformServer") == null ? "9" : AppConfiguration.GetAppConfig("WebPlatformServer"));
            WebPlatformServer = GetServerInfo(WebPlatformServerId);

            if (WebPlatformServer != null)
            {
                _PlatformDBInfo.DBIP = WebPlatformServer.IP;
            }
            else
            {
                _PlatformDBInfo = null;
            }
        }

        public void LoadSCWSiteInfo()
        {
            string SiteServerID = (AppConfiguration.GetAppConfig("SiteServerID") == null ? "40" : AppConfiguration.GetAppConfig("SiteServerID"));

            String strQuery = $"SELECT * FROM tb_site_info WHERE site_type_cd='01' AND line_count IS NOT NULL ORDER BY site_id";
            Console.WriteLine(strQuery);

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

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
                            String siteID = reader["site_id"].ToString();

                            SiteInfo site = new SiteInfo(siteID);
                            site.SiteName = reader["site_name"].ToString();
                            site.ServerId = reader["server_id"].ToString().ToInt();
                            site.SiteDesc = reader["site_desc"] == null ? "" : reader["site_desc"].ToString();

                            site.Latitude = reader["LAT"] == null ? "" : reader["LAT"].ToString();
                            site.Longitude = reader["LON"] == null ? "" : reader["LON"].ToString();

                            site.SigugunCode = reader["sigugun_cd"].ToString();
                            site.DongCode = reader["dong_cd"] == null ? "" : reader["dong_cd"].ToString();

                            site.Title = "[" + site.SiteID + "] " + site.SiteName;
                            site.LaneCount = reader["line_count"] == null ? 0 : reader["line_count"].ToInt();

                            //if(site.SiteID == "S0001")
                            //{
                            //    site.SigColor = SignalColor.Signal_Green;
                            //    site.OperMsg = "1차선에서 12가1234차량이 검출 되었습니다.";
                            //}

                            LoadSCWDeviceInfo(site);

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

        public void LoadSCWDeviceInfo(SiteInfo site)
        {
            String strQuery = $"SELECT * FROM tb_device_info WHERE site_id = '{site.SiteID}'";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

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
                            dev.EnfTypeCD = reader["enf_type_cd"].ToString();

                            dev.DevType = strDevType;
                            dev.Site = site;

                            // 단속 카메라인 경우
                            if (dev.DevType == "002" && dev.EnfTypeCD == "003")
                            {
                                // Event Group ID 
                                dev.LoadEventGroupID();
                                // Area Info
                                dev.LoadAreaInfo();
                            }
                            // 오로라 비상벨
                            else if (dev.DevType == "040")
                            {
                                site.AuroraBellPhoneNum = (reader["audio_id"].ToString());
                            }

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


        public void AddSiteInfo(SiteInfo s)
        {
            // DB에 사이트 정보 Insert 
            if (InsertSiteToDB(s))
            {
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
            string strQuery = $"INSERT INTO tb_site_info (site_id, site_name, reg_user_id, reg_date_time, site_type_cd, line_count) " +
                $"VALUES ('{s.SiteID}', '{s.SiteName}', 'SYSTEM', '{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', '01', {s.LaneCount});";

            return (ExecuteQuery(strQuery) > 0);
        }

        public bool DeleteSiteToDB(SiteInfo s)
        {
            foreach (DeviceInfo dev in s.DeviceList)
            {
                DeleteDevToDB(dev);
            }

            string strQuery = $"DELETE FROM tb_site_info WHERE site_id='{s.SiteID}'";

            return (ExecuteQuery(strQuery) > 0);
        }

        public void AddDevInfo(SiteInfo s, DeviceInfo dev)
        {
            if (InsertDevsToDB(dev))
            {
                s.DeviceList.Add(dev);

                SaveSiteData();
            }
        }

        public void DelDevInfo(SiteInfo s, DeviceInfo dev)
        {
            if (DeleteDevToDB(dev))
            {
                s.DeviceList.Remove(dev);

                SaveSiteData();
            }
        }

        public bool InsertDevsToDB(DeviceInfo dev)
        {
            string strQuery = $"INSERT INTO tb_device_info (site_id, device_type_cd, device_ip, device_port, device_name, " +
                $"device_con_id, device_con_pwd, company_cd, model_name, reg_user_id, reg_date_time, enf_type_cd) " +
                $"VALUES ('{dev.SiteID}', '{dev.DevType}', '{dev.IP}', {dev.Port}, '{dev.DevName}'," +
                $"'{dev.UserID}','{dev.UserPwd}', '{dev.Maker}', '{dev.Model}', 'SYSTEM', '{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', '003');";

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

        public void InsertAreaInfoToDB(DeviceInfo camInfo)
        {
            foreach (AreaInfo area in camInfo.AreaList)
            {
                string strQuery = $"INSERT INTO tb_enf_area_info (device_id, area_x1, area_y1, " +
                    $"area_x2, area_y2, area_x3, area_y3, area_x4, area_y4, width, height, " +
                    $"zone_id, special_zone_id) " +
                $"VALUES ({camInfo.DBIdx}, {area.Pt1.X}, {area.Pt1.Y}, {area.Pt2.X}, {area.Pt2.Y}," +
                $"{area.Pt3.X}, {area.Pt3.Y}, {area.Pt4.X}, {area.Pt4.Y}, {area.Width}, {area.Height}," +
                $"{(int)area.ZoneID}, {area.LaneID});";

                strQuery += "SELECT max(area_id) FROM tb_enf_area_info";

                try
                {
                    string connStr = DBInfo.GetConnectString();

                    using (MySqlConnection conn = new MySqlConnection(connStr))
                    {
                        conn.Open();
                        MySqlCommand cmd = new MySqlCommand(@strQuery, conn);
                        int idx = (int)cmd.ExecuteScalar();
                        area.DBIdx = idx;
                    }
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"query ===> {strQuery} : {ex.Message}");
                    return;
                }
            }
        }

        public void DeleteAreaInfoToDB(DeviceInfo camInfo)
        {
            string strQuery = $"DELETE FROM tb_enf_area_info WHERE device_id={camInfo.DBIdx};";
            ExecuteQuery(strQuery);
        }

        public int GetMinAreaIdFromSameDeviceId(int areaId)
        {
            String strQuery = $"SELECT area_id FROM tb_enf_area_info WHERE area_id = (SELECT area_id FROM tb_enf_area_info WHERE device_id = (SELECT device_id FROM tb_enf_area_info WHERE area_id = '{areaId}') ORDER BY area_id ASC LIMIT 1)";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        // 결과 확인
                        if (reader != null)
                        {
                            return reader.ToInt();
                        }

                        reader.Close();

                        conn.Close();
                    }
                }

                return 0;
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return 0;
            }
        }
        #endregion

        #region [ Utils ]

        public static String GetINIFilename()
        {
            return AppDomain.CurrentDomain.BaseDirectory + @"IctSKSCWSvr.ini";
        }

        private int nEventID = 0;
        object lockObj = new object();
        public int GetEventID()
        {
            int nRet = 0;
            lock (lockObj)
            {
                nRet = nEventID++;
            }
            return nRet;
        }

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

        public static string GetRtspUrl(string ip, int port, string cd, bool IsMain)
        {
            string url = "";

            switch (cd)
            {
                // Truen
                case "001":
                case "003":
                    {
                        if (IsMain)
                        {
                            url = $"rtsp://{ip}:{port}/video1";
                        }
                        else
                        {
                            url = $"rtsp://{ip}:{port}/video1s";
                        }

                        break;
                    }
                case "004":
                    {
                        if (IsMain)
                        {
                            url = $"rtsp://{ip}:{port}/profile2/media.smp";
                        }
                        else
                        {
                            url = $"rtsp://{ip}:{port}/profile3/media.smp";
                        }

                        break;
                    }
                case "019":
                    {
                        if (IsMain)
                        {
                            url = $"rtsp://{ip}:{port}/main";
                        }
                        else
                        {
                            url = $"rtsp://{ip}:{port}/sub";
                        }
                        break;
                    }
            }

            return url;
        }

        public static string GetSnapshotUrl(string ip, int port, string cd, string id, string pwd)
        {
            string url = "";

            switch (cd)
            {
                // Truen
                case "001":
                case "003":
                    {
                        url = $"http://{ip}/capture/ch1.jpg";

                        break;
                    }
                case "004":
                    {
                        url = $"http://{ip}//stw-cgi/video.cgi?msubmenu=snapshot&action=view"; ;

                        break;
                    }
                case "019":
                    {
                        url = $"http://{ip}/snapshot.cgi?mainstream";
                        break;
                    }
            }

            return url;
        }

        public bool IsAuroraEmergencyBellRunTime()
        {
            bool ret = false;

            TimeSpan NowTime = DateTime.Now.TimeOfDay;

            if (TimeSpan.Compare(AuroraEmergencyBell_StartTime, AuroraEmergencyBell_EndTime) == 1) // 시작 시간이 종료 시간보다 나중일 경우
            {
                if ((TimeSpan.Compare(AuroraEmergencyBell_StartTime, NowTime) <= 0) ||
                    (TimeSpan.Compare(AuroraEmergencyBell_EndTime, NowTime) > 0)) // 시작 시간보다 길거나, 종료 시간보다 짧을 경우
                {
                    ret = true;
                }
                else
                {
                    ret = false;
                }
            }
            else // 종료 시간이 시작 시간보다 나중일 경우, 같을 경우
            {
                if ((TimeSpan.Compare(AuroraEmergencyBell_StartTime, NowTime) <= 0) &&
                    (TimeSpan.Compare(AuroraEmergencyBell_EndTime, NowTime) > 0)) // 시작 시간보다 길면서, 종료 시간보다 짧을 경우
                {
                    ret = true;
                }
                else
                {
                    ret = false;
                }
            }

            return ret;

        }
        #endregion
    }
}

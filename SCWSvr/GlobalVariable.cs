using IctSkCommon;
using log4net;
using MySql.Data.MySqlClient;
using SCWSvr.LPR;
using SCWSvr.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWSvr
{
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


        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return (this._Sites) ?? (this._Sites = new ObservableCollection<SiteInfo>()); }
        }

        private ObservableCollection<ClientInfo> _Clients;
        public ObservableCollection<ClientInfo> Clients
        {
            get { return (this._Clients) ?? (this._Clients = new ObservableCollection<ClientInfo>()); }
        }

        public String UserID { set; get; }
        public String AuthToken { set; get; }

        public ServerInfo IctSkAIModule { set; get; }

        public int WebServerPort { set; get; }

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

            DBInfo.LoadDBInfo();

            LoadInitWebServerInfo();

            LPREngine = new LPRManager();

            LoadSCWSiteInfo();

            LoadAuthInfo();

            LoadServerInfo();

        }

        public void DeInit()
        {
            if(LPREngine != null)
            {
                LPREngine.Dispose();
            }
        }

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
                log.Error($"DB exception ==> {ex.Message}");
                return null;
            }

            return server;
        }

        public void LoadServerInfo()
        {
            String IctSkAoModuleId = (AppConfiguration.GetAppConfig("AIModule") == null ? "0" : AppConfiguration.GetAppConfig("AIModule"));
            IctSkAIModule = GetServerInfo(IctSkAoModuleId);

            if (IctSkAIModule == null)
            {
                // Default Cudo Info
                IctSkAIModule = new ServerInfo();
                IctSkAIModule.IP = "127.0.0.1";
                IctSkAIModule.Port = 9874;
            }
        }

        public void LoadSCWSiteInfo()
        {
            String strQuery = $"SELECT * FROM tb_site_info WHERE site_type_cd='01' ORDER BY site_id ";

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
                            site.SiteDesc = reader["site_desc"].ToString();

                            site.SigugunCode = reader["sigugun_cd"].ToString();
                            site.DongCode = reader["dong_cd"].ToString();

                            site.Title = "[" + site.SiteID + "] " + site.SiteName;
                            site.LaneCount = reader["line_count"].ToInt();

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
            }
            catch (Exception ex)
            {
                log.Error($"DB exception ==> {ex.Message}");
                return;
            }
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
                            if(dev.DevType == "002" && dev.EnfTypeCD == "003")
                            {
                                // Event Group ID 
                                dev.LoadEventGroupID();
                                // Area Info
                                dev.LoadAreaInfo();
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
                log.Error($"DB exception ==> {ex.Message}");
                return;
            }
        }


        public static String GetINIFilename()
        {
            return AppDomain.CurrentDomain.BaseDirectory + @"Setting\itcskscwsvr.ini";
        }
        #endregion

    }
}

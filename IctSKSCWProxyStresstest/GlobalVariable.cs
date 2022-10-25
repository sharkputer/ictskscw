using IctSkCommon;
using IctSkCommon.Utils;
using IctSKSCWProxyStresstest.Model;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IctSKSCWProxyStresstest
{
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

        #region [ Prop ]

        public DatabaseInfo DBInfo { set; get; }

        public ServerInfo SCWProxySvr { set; get; }

        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return (this._Sites) ?? (this._Sites = new ObservableCollection<SiteInfo>()); }
        }


        #endregion

        #region [ Func ]

        public void Init()
        {
            DBInfo = new DatabaseInfo();

            DBInfo.LoadDBInfo();

            LoadServerInfo();

            LoadSCWSiteInfo();
        }

        public void Deinit()
        {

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
                            server.IDx = reader["server_id"].ToInt();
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
            String SCWProxySvrId = (AppConfiguration.GetAppConfig("SCWProxySvr") == null ? "0" : AppConfiguration.GetAppConfig("SCWProxySvr"));
            SCWProxySvr = GetServerInfo(SCWProxySvrId);

            if (SCWProxySvr == null)
            {
                SCWProxySvr = new ServerInfo();
                SCWProxySvr.IP = "127.0.0.1";
                SCWProxySvr.Port = 9874;
            }

        }

        public void LoadSCWSiteInfo()
        {
            String strQuery = $"SELECT * FROM tb_site_info WHERE site_type_cd='01' AND server_id ='{SCWProxySvr.IDx}' ORDER BY site_id ";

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

                            site.StartTest();

                            Sites.Add(site);
                        }

                        reader.Close();

                        conn.Close();
                    }
                }

            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                LogFile.WriteLog("Load Save Data => LoadSCWSiteInfo");

                
                return;
            }
        }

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

        #endregion

        public GlobalVariable()
        {

        }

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

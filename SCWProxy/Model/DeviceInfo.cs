using IctSkCommon.Utils;
using log4net;
using MySql.Data.MySqlClient;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWProxy.Model
{
    public class DeviceInfo
    {
        private readonly ILog log = LogManager.GetLogger(typeof(DeviceInfo));


        public int DBIdx { set; get; }
        public int ServerID { set; get; }
        public String SiteID { set; get; }
        public String IP { set; get; }
        public int Port { set; get; }
        public String DevName { set; get; }
        public String DevType { set; get; }
        public String UserID { set; get; }
        public String UserPwd { set; get; }
        public String Maker { set; get; }
        public String Model { set; get; }

        // Ext 
        public int EventGroupID { set; get; }

        public String IconSource { set; get; }

        public SiteInfo Site { set; get; }

        public String DevTitle
        {
            get { return DevName + $"({IP} - {DevType})"; }
        }


        public void LoadEventGroupID()
        {
            String strQuery = $"SELECT EVENT_GROUP_ID FROM tb_event_group_device WHERE device_id = {DBIdx} AND event_type_id='003'";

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
                            EventGroupID = reader["event_group_id"].ToInt();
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

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(DBIdx)] = DBIdx.ToString();
            json[nameof(ServerID)] = ServerID.ToString();
            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(IP)] = IP.ToString();
            json[nameof(Port)] = Port.ToString();
            json[nameof(UserID)] = UserID.ToString();
            json[nameof(UserPwd)] = UserPwd.ToString();
            json[nameof(Maker)] = Maker.ToString();
            json[nameof(Model)] = Model.ToString();
            json[nameof(DevName)] = DevName.ToString();
            json[nameof(DevType)] = DevType.ToString();
            json[nameof(EventGroupID)] = EventGroupID.ToString();

            return json;
        }

        public void Deserialize(JObject json, SiteInfo site)
        {
            DBIdx = json[nameof(DBIdx)].ToString().ToInt();
            ServerID = json[nameof(ServerID)].ToString().ToInt();
            SiteID = json[nameof(SiteID)].ToString();
            IP = json[nameof(IP)].ToString();
            Port = json[nameof(Port)].ToString().ToInt();
            UserID = json[nameof(UserID)].ToString();
            UserPwd = json[nameof(UserPwd)].ToString();
            Maker = json[nameof(Maker)].ToString();
            Model = json[nameof(Model)].ToString();
            DevName = json[nameof(DevName)].ToString();
            DevType = json[nameof(DevType)].ToString();
            EventGroupID = json[nameof(EventGroupID)].ToString().ToInt();
            Site = site;
        }

        #endregion
    }
}

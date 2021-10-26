using IctSkCommon.Utils;
using log4net;
using MySql.Data.MySqlClient;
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
    }
}

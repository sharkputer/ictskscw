using log4net;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWSvr.Model
{
    public class DeviceInfo
    {
        private readonly ILog log = LogManager.GetLogger(typeof(DeviceInfo));

        public List<AreaInfo> AreaList = new List<AreaInfo>();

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
        public String EnfTypeCD { set; get; }

        // Ext 
        public int EventGroupID { set; get; }

        public String IconSource { set; get; }

        public SiteInfo Site { set; get; }

        public String DevTitle
        {
            get { return DevName + $"({IP} - {DevType})"; }
        }

        public DeviceInfo()
        {
            DBIdx = -1;
            ServerID = -1;
            SiteID = "unknown";
            IP = "127.0.0.1";
            Port = 80;
            DevName = "unknown";
            DevType = "002";
            UserID = "";
            UserPwd = "";
            Maker = "001";
            Model = "Seokyung";
            EnfTypeCD = "003";

            // Ext 
            EventGroupID = 0;

            Site = null;
        }

        public void LoadEventGroupID()
        {
            String strQuery = $"SELECT EVENT_GROUP_ID FROM tb_event_group_device WHERE device_id = {DBIdx} AND event_type_id='003'";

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
                            EventGroupID = reader["event_group_id"].ToInt();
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

        public void LoadAreaInfo()
        {
            String strQuery = $"SELECT * FROM tb_enf_area_info WHERE device_id = {DBIdx}";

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
                            AreaInfo area = new AreaInfo();
                            area.DBIdx = reader["area_id"].ToInt();
                            int x = reader["area_x1"].ToInt();
                            int y = reader["area_y1"].ToInt();
                            area.Pt1 = new Point(x, y);

                            x = reader["area_x2"].ToInt();
                            y = reader["area_y2"].ToInt();
                            area.Pt2 = new Point(x, y);

                            x = reader["area_x3"].ToInt();
                            y = reader["area_y3"].ToInt();
                            area.Pt3 = new Point(x, y);

                            x = reader["area_x4"].ToInt();
                            y = reader["area_y4"].ToInt();
                            area.Pt4 = new Point(x, y);

                            area.Width = reader["width"].ToInt();
                            area.Height = reader["height"].ToInt();

                            area.ZoneID = (ZoneInfo)reader["zone_id"].ToInt();
                            area.LaneID = reader["special_zone_id"].ToInt();

                            AreaList.Add(area);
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

    }
}

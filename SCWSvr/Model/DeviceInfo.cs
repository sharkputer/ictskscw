using IctSkCommon.Utils;
using log4net;
using MySql.Data.MySqlClient;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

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
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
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
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }

        public void ContimeUpdate()
        {
            DispatcherTimer systemTimer = new DispatcherTimer();
            systemTimer.Interval = TimeSpan.FromMinutes(1);
            systemTimer.Tick += ContimeUpdateTimer_Tick;
            systemTimer.Start();
        }

        public void ContimeUpdateTimer_Tick(object sender, EventArgs e)
        {
            ContimeUpdateTimer();
        }

        public void ContimeUpdateTimer()
        {
            string siteId = SiteID;
            int deviceId = DBIdx;
            string curTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string base64Str = string.Empty;
            string textData = string.Empty;

            if (IctSkUtils.SendPing(IP) == true)
            {
                using (MySqlConnection connection = new MySqlConnection(GlobalVariable.Instance().DBInfo.GetConnectString()))
                {
                    try
                    {
                        connection.Open();
                        string query = $"INSERT INTO tb_device_status_cur (site_id, device_id, con_time, img_data, text_data, data_time) " +
                                        $"VALUES (@site_id, @device_id, @con_time, @img_data, @text_data, @data_time) " +
                                        $"ON DUPLICATE KEY UPDATE con_time = VALUES(con_time)";

                        // SQL 쿼리를 실행할 커맨드 생성
                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@site_id", siteId);
                            command.Parameters.AddWithValue("@device_id", deviceId);
                            command.Parameters.AddWithValue("@con_time", curTime);
                            command.Parameters.AddWithValue("@img_data", base64Str);
                            command.Parameters.AddWithValue("@text_data", textData);
                            command.Parameters.AddWithValue("@data_time", curTime);
                            command.ExecuteNonQuery();
                        }
                    }
                    catch (Exception ex)
                    {
                        LogFile.WriteLog(ex.Message);
                        return;
                    }
                }
            } else
            {
                // 데이터 저장 X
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
            json[nameof(EnfTypeCD)] = EnfTypeCD.ToString();
            json[nameof(DevType)] = DevType.ToString();
            json[nameof(EventGroupID)] = EventGroupID.ToString();

            JArray ainfos = new JArray();
            foreach (AreaInfo ainfo in AreaList)
            {
                ainfos.Add(ainfo.Serialize());
            }
            json[nameof(AreaList)] = ainfos;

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
            EventGroupID = json[nameof(EventGroupID)].ToString().ToInt();
            DevType = json[nameof(DevType)].ToString();
            EnfTypeCD = json[nameof(EnfTypeCD)].ToString();

            Site = site;

            JArray ainfos = JArray.Parse(json[nameof(AreaList)].ToString());
            foreach (JObject ainfo in ainfos)
            {
                AreaInfo areainfo = new AreaInfo();
                areainfo.Deserialize(ainfo);
                AreaList.Add(areainfo);
            }
        }

        #endregion

    }
}

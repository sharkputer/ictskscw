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
using log4net;
using MySql.Data.MySqlClient;
using IctSkCommon;

namespace SCWProxy.Model
{
    public class SiteInfo : Notifier
    {

        private static readonly ILog log = LogManager.GetLogger(typeof(SiteInfo));


        public String SiteID { set; get; }
        public String SiteName { set; get; }
        public int ServerId { set; get; }
        public String SiteDesc { set; get; }
        public String IconSource { set; get; }

        // Ext
        public String SigugunCode { set; get; }
        public String DongCode { set; get; }

        public String Title { set; get; }

        public SCWProxy.SignalColor SigColor { set; get; }

        private String _OperMsg;
        public String OperMsg
        {
            set { _OperMsg = value; OnPropertyChanged("OperMsg"); }
            get { return _OperMsg; }
        }

        public ObservableCollection<DeviceInfo> DeviceList { set; get; }

        public SiteInfo()
        {
            SiteID = "";
            SiteName = "";
            ServerId = 0;
            SiteDesc = "";

            Title = "";
            OperMsg = "준비중입니다.";

            //IconSource = "/SCWProxy;component/images/folder_32x32.png";

            DeviceList = new ObservableCollection<DeviceInfo>();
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
            catch(Exception ex)
            {
                log.Error($"[SendJsonData] uri={uri} => {ex.Message}");
                return "";
            }
            

            return ret;
        }


        public async void SignalChange(SignalColor color)
        {
            if (SigColor == color)
                return;

            OperMsg = $"신호변경 {SigColor} => {color}";

            SigColor = color;

            // 전광판에 데이터 전달
            foreach (DeviceInfo d in DeviceList)
            {
                if (d.DevType == "006" || d.DevType == "020" || d.DevType == "021" ) // 스마트횡단보도용 전광판(006), DFS 전광판(020), 보행신호처리 세로전광판(021)
                {
                    String ledUrl = $"http://{d.IP}:{d.Port}";
                    JObject obj = new JObject();
                    obj["led_mode"] = ((int)color).ToString();

                    String strRet = await SendJsonData(ledUrl, obj.ToString(Newtonsoft.Json.Formatting.Indented));

                    if(strRet == "")
                        log.Error($"[{SiteName}]" + strRet + " " + ledUrl);
                }
            }

            String strSendData = MakeSignalData(color);

            // SCWSrv에 데이터 전달
            ServerInfo ScwSvr = GlobalVariable.Instance.SCWServer;

            String url = $"http://{ScwSvr.IP}:{ScwSvr.Port}/signallight/setColor.req";
            String strScwSvrRet = await SendJsonData(url, strSendData);

            if (strScwSvrRet == "")
                log.Error($"[{SiteName}]" + strScwSvrRet + " " + url);

            // 쿠도 모듈에 데이터 전달
            ServerInfo CudoSvr = GlobalVariable.Instance.CudoIntellivixModule;
            url = $"http://{CudoSvr.IP}:{CudoSvr.Port}/signallight/setColor.req";
            String strCudoRet = await SendJsonData(url, strSendData);

            if(strCudoRet == "")
                log.Error($"[{SiteName}]" + strCudoRet + " " +  url);
        }

        public int UnauthorizedCrossing(String strIP)
        {
            OperMsg = $"=> 안전영역감지 이벤트 발생!!"; 

            log.Debug($"[{SiteName}] => 안전영역감지 이벤트 발생!!");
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
                log.Error($"[{SiteName}] DB exception ==> {ex.Message}");
                return -1;
            }

            return nRet;
        }
    }
}

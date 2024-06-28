using IctSkCommon;
using IctSkCommon.Utils;
using log4net;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SCWSvr.LPR;
using SCWSvr.Utils;
using SCWSvr.Web;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static IctSkCommon.Client.WebClientRequest;
using static IctSkCommon.DatabaseInfo;
using static SCWSvr.PathInfo.Failover;

namespace SCWSvr.Model
{
    public class SiteInfo : Notifier
    {
        public const int MAX_LPR_TIMEOUT = 9000;

        private static readonly ILog log = LogManager.GetLogger(typeof(SiteInfo));

        #region [ Field ]
        public String SiteID { set; get; }
        public String SiteName { set; get; }
        public int ServerId { set; get; }
        public String SiteDesc { set; get; }
        public String IconSource { set; get; }
        public bool intrude { set; get; } = false;
        
        public String Latitude { set; get; }
        public String Longitude { set; get; }

        // Ext
        public String SigugunCode { set; get; }
        public String DongCode { set; get; }
        public String Title { set; get; }

        // 비상벨
        public string AuroraBellPhoneNum { get; set; }

        public bool IsAfterChangeSig_StopLineNotComply { get; set; } = true;
        public bool IsAfterChangeSig_StopLineComply { get; set; } = true;
        public bool IsAfterChangeSig_StopLineNoCar { get; set; } = true;
        public bool IsAfterChangeSig_SigRed { get; set; } = true;
        public bool IsAfterChangeSig_DetectBicycle { get; set; } = true;
        public bool IsAfterSecFinishedFirstDetect { get; set; } = true;
        public bool IsAfterChangeSig_DetectJaywalk { get; set; } = true;

        // Current Signal
        private SignalColor _SigColor;
        public SignalColor SigColor
        {
            set { _SigColor = value; OnPropertyChanged("SigColor"); }
            get { return _SigColor; }
        }

        // Operating Msg
        private String _OperMsg;
        public String OperMsg
        {
            set { _OperMsg = value; OnPropertyChanged("OperMsg"); }
            get { return _OperMsg; }
        }

        // Device List
        public ObservableCollection<DeviceInfo> DeviceList { set; get; }

        // Recv Signal Time
        private DateTime _RecvSignalTime;
        private DateTime _RecvImageTime;
        private DateTime _RecvAITime;
        
        // Detect 
        public int DetectProcNum { set; get; }
        public int DetectProcInterval { set; get; }
        public int DetectInitSleep { set; get; }
        public int _LaneCount;
        public int LaneCount
        {
            set { _LaneCount = value; OnPropertyChanged("LaneCount"); OnLaneCount(value); }
            get { return _LaneCount; }
        }

        // FileName
        private String TempDir = "";
        private String ResultDir = "";
        private String CamOrgName = "";

        //private bool IsSaveTemp { get; set; }
        //private bool IsSaveResult { get; set; }

        // Detect Car info
        bool IsCurrentDetectUpload { get; set; } = false;
        public Dictionary<int, DetectInfo> DetectDic = new Dictionary<int, DetectInfo>();

        //LPR
        string LPRHeader { set; get; }
        int LPRLenghtFromEnd { set; get; }

        // DB
        bool IsUploadData { get; set; }

        #endregion

        #region [ Event Handler ]
        public void InitDetectInfo()
        {
            for (int i = 1; i <= LaneCount; i++)
            {
                DetectDic[i].Reset();
            }

            IsCurrentDetectUpload = false;

            TempDir = $@"{PathInfo.Temp.SiteDayFolder(this)}\";
            ResultDir = $@"{PathInfo.Result.SiteDayFolder(this)}\";

            Directory.CreateDirectory(TempDir);
            Directory.CreateDirectory(ResultDir);
        }

        public void OnLaneCount(int nCount)
        {
            // 차선별 검지 정보 초기화
            DetectDic.Clear();

            for(int i = 1; i <= nCount; i++)
            {
                DetectInfo dt = new DetectInfo();
                dt.LaneID = i;
                DetectDic.Add(i, dt);
            }
        }
        #endregion

        public SiteInfo()
        {
            SiteName = "";
            ServerId = 0;
            SiteDesc = "";

            Title = "";
            OperMsg = "준비중입니다.";

            // 장치 리스트
            DeviceList = new ObservableCollection<DeviceInfo>();

            _RecvSignalTime = DateTime.Now;
            SigColor = SignalColor.Signal_Red;

            //IsSaveTemp = (AppConfiguration.GetAppConfig("SaveTemp") == null ? false : bool.Parse(AppConfiguration.GetAppConfig("SaveTemp")));
            //IsSaveResult = (AppConfiguration.GetAppConfig("SaveResult") == null ? false : bool.Parse(AppConfiguration.GetAppConfig("SaveResult")));
            LPRHeader = (AppConfiguration.GetAppConfig("LPRHeader") == null ? "***" : AppConfiguration.GetAppConfig("LPRHeader"));
            LPRLenghtFromEnd = (AppConfiguration.GetAppConfig("LPRLenghtFromEnd") == null ? 5 : int.Parse(AppConfiguration.GetAppConfig("LPRLenghtFromEnd")));

            LoadSiteExtInfo();

            IsUploadData = bool.Parse((AppConfiguration.GetAppConfig("IsUploadData") == null ? "false" : AppConfiguration.GetAppConfig("IsUploadData")));
        }

        public SiteInfo(String siteID)
            : this()
        {
            SiteID = siteID;

            //TempDir = $@"{AppDomain.CurrentDomain.BaseDirectory}Temp\{SiteID}\";
            //ResultDir = $@"{AppDomain.CurrentDomain.BaseDirectory}Result\{SiteID}\";

            TempDir = $@"{PathInfo.Temp.SiteDayFolder(this)}\";
            ResultDir = $@"{PathInfo.Result.SiteDayFolder(this)}\";

            Directory.CreateDirectory(TempDir);
            Directory.CreateDirectory(ResultDir);

            //IsSaveTemp = (AppConfiguration.GetAppConfig("SaveTemp") == null ? false : bool.Parse(AppConfiguration.GetAppConfig("SaveTemp")));
            //IsSaveResult = (AppConfiguration.GetAppConfig("SaveResult") == null ? false : bool.Parse(AppConfiguration.GetAppConfig("SaveResult")));

            LPRHeader = (AppConfiguration.GetAppConfig("LPRHeader") == null ? "***" : AppConfiguration.GetAppConfig("LPRHeader"));
            LPRLenghtFromEnd = (AppConfiguration.GetAppConfig("LPRLenghtFromEnd") == null ? 5 : int.Parse(AppConfiguration.GetAppConfig("LPRLenghtFromEnd")));

            LoadSiteExtInfo();

            IsUploadData = bool.Parse((AppConfiguration.GetAppConfig("IsUploadData") == null ? "false" : AppConfiguration.GetAppConfig("IsUploadData")));

        }

        public void LoadSiteExtInfo()
        {

            // 단속 횟수
            DetectProcNum = INIFileManager.GetIniInt("DetectProcNum", SiteID, 5, GlobalVariable.GetINIFilename());
            LogFile.WriteLog($" [{SiteID}] DetectProcNum = {DetectProcNum}");

            // 단속 간격 (초 단위)
            DetectProcInterval = INIFileManager.GetIniInt("DetectProcInterval", SiteID, 5, GlobalVariable.GetINIFilename());
            LogFile.WriteLog($" [{SiteID}] DetectProcInterval = {DetectProcInterval}");

            // 단속 시작시 대기 시간 (ms 단위)
            DetectInitSleep = INIFileManager.GetIniInt("DetectInitSleep", SiteID, 3000, GlobalVariable.GetINIFilename());
            LogFile.WriteLog($" [{SiteID}] DetectInitSleep = {DetectInitSleep}");
        }

        public void SaveSiteExtinfo()
        {
            // 단속 횟수 저장
            INIFileManager.SetIniInt("DetectProcNum", SiteID, DetectProcNum, GlobalVariable.GetINIFilename());
            
            // 단속 간격 (초 단위)
            INIFileManager.SetIniInt("DetectProcInterval", SiteID, DetectProcInterval, GlobalVariable.GetINIFilename());
            LogFile.WriteLog($" [{SiteID}] DetectProcInterval = {DetectProcInterval}");

            // 단속 시작시 대기 시간 (ms 단위)
            INIFileManager.SetIniInt("DetectInitSleep", SiteID, DetectInitSleep, GlobalVariable.GetINIFilename());            
        }

        public DeviceInfo FindDevByIP(String ip)
        {
            if (DeviceList == null)
                return null;

            return DeviceList.FirstOrDefault(x => x.IP == ip);
        }


        //==============================================================================
        // [2020-11-29, By Pointor] - Json 데이터 전달 
        //==============================================================================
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


        //==============================================================================
        // [2020-11-29, By Pointor] - 신호 변경시 호출 함수
        //==============================================================================
        public async Task DoDetect(SignalColor color)
        {
            if (SigColor == color) // 같은 신호 무시
                return;

            OperMsg = $"=> 신호가 변경되었습니다. - {SigColor} => {color} !!";
            LogFile.WriteLog(OperMsg);

            SigColor = color;

            if (color == SignalColor.Signal_Green)
                _RecvSignalTime = DateTime.Now;

            // 기존 단속 자료 초기화
            InitDetectInfo();
            Init_SoundFlag();

            DateTime dt1 = DateTime.Now;

            if (SigColor == SignalColor.Signal_Red)
            {
                Task.Run(() => PlayAuroraSound_SigRed());
                return;
            }


            for (int DetectCount = 0; DetectCount <= DetectProcNum; DetectCount++)
            {
                // 중간 신호 확인
                if (SigColor == SignalColor.Signal_Red)
                {
                    DetectInfoReset();
                    return;
                }

                if (DetectCount == 0)
                {
                    LogFile.WriteLog($"초기 기다림 설정에 의해서 { DetectInitSleep / 1000}초 대기 합니다.");
                    InitDetectInfo();
                    Thread.Sleep(DetectInitSleep);
                }
                else if (DetectCount == 1)
                {
                    dt1 = DateTime.Now;
                    await DetectFunc(DetectCount);

                    SendLedIsIntrudeCar();
                    Init_IsAfterSecFinishedFirstDetect();
                }
                else
                {
                    int Interval = DetectProcInterval;

                    if (!this.intrude)
                    {
                        // 정지선을 위반한 차량이 없는 경우 2초 대기
                        Interval = 2;

                        // 초기화
                        this.intrude = false;
                    }

                    TimeSpan ts = DateTime.Now - dt1;
                    dt1 = DateTime.Now;

                    if (ts.Milliseconds < (Interval * 1000))
                    {
                        Thread.Sleep((Interval * 1000) - ts.Milliseconds);
                    }

                    await DetectFunc(DetectCount);
                }
            }

            // 데이터 업로드 확인 부분
            if (GlobalVariable.Instance().IsUseFailover && (!IsCurrentDetectUpload)) 
                MakeFailOverFile();

        }

        public void MakeFailOverFile()
        {
            bool isMake = false;
            foreach(var detection in DetectDic)
            {
                if (detection.Value.CarBoundary != null)
                {
                    isMake = true;
                    break;
                }
            }

            if (isMake)
            {
                string SaveFolderPath = $@"{PathInfo.Failover.BeforeUpload.GetSaveFolderPath()}\{DateTime.Now.ToString("HH-mm-ss-fff")}_{SiteID}";

                JObject FailoverData = SerializeFailover();

                PathInfo.ConfirmAndCreateFolder(SaveFolderPath);

                // Save Serialize
                string SerializePath = $@"{SaveFolderPath}\Failover.json";
                File.WriteAllText(SerializePath, FailoverData.ToString());

                // Save Image
                foreach (var detection in DetectDic)
                {
                    if (detection.Value.CarBoundary != null)
                    {
                        string imagefolderpath = $@"{SaveFolderPath}\{detection.Key}";

                        string LPRImageFilePath = $@"{imagefolderpath}\LPRImageFilename.jpg";
                        string BackImageFilenamePath = $@"{imagefolderpath}\BackImageFilename.jpg";

                        PathInfo.ConfirmAndCreateFolder(imagefolderpath);

                        File.Copy(detection.Value.LPRImageFilename, LPRImageFilePath, true);
                        File.Copy(detection.Value.BackImageFilename, BackImageFilenamePath, true);
                    }
                }
            }

            
        }

        public async Task UpdateSignalState(SignalColor color)
        {
            string query = "";
            query = string.Format("UPDATE tb_device_info SET mod_date_time='{0}', device_disp_status='{1}', device_con_status_cd='003' WHERE site_id = '{2}' AND device_type_cd = '008'",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                color == SignalColor.Signal_Red ? "적색" : "녹색",
                SiteID);

            GlobalVariable.Instance().ExecuteQuery(query);
        }

        public async Task InsertTimeLog(DetectInfo detectinfo)
        {
            if (detectinfo.EventID <= 1)
                return;

            string strSignalTime = detectinfo.SignalTime.ToString("yyyy-MM-dd HH:mm:ss");
            string strCaptureTime = detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss");
            string strAITime = detectinfo.RecvAITime.ToString("yyyy-MM-dd HH:mm:ss");
            string strLPRTime = detectinfo.LPRtime.ToString("yyyy-MM-dd HH:mm:ss");
            string strLEDTime = detectinfo.SendLEDTime.ToString("yyyy-MM-dd HH:mm:ss");

            string query = "";
            query = string.Format("INSERT INTO tb_event_log (EVENT_ID, SIGNAL_TIME, CAPTURE_TIME, SEARCH_TIME, LPR_TIME, LEDSEND_TIME) values " +
                "({0}, '{1}', '{2}', '{3}', '{4}', '{5}'); ",
                detectinfo.EventID,
                strSignalTime,
                strCaptureTime,
                strAITime,
                strLPRTime,
                strLEDTime);

            GlobalVariable.Instance().ExecuteQuery(query);
        }

        public DeviceInfo GetDetectCamInfo()
        {
            try
            {
                // 검지 카메라 찾기
                DeviceInfo camInfo = DeviceList.FirstOrDefault(x => x.DevType == "002" && x.EnfTypeCD == "003");

                return camInfo;
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"Find Detect Camera => {ex.Message}");
                return null;
            }
        }

        //==============================================================================
        // [2020-11-29, By Pointor] - 카메라에서 사진 이미지 얻기
        //==============================================================================
        #region [ Get Capture Image ]
        public async Task<bool> GetCaptureImage()
        {
            bool bRet = false;




            // 검지 카메라 찾기
            DeviceInfo camInfo = GetDetectCamInfo();

            if (camInfo == null)
                return false;



            // Default
            String strUri = GlobalVariable.GetSnapshotUrl(camInfo.IP, camInfo.Port, camInfo.Maker, camInfo.UserID, camInfo.UserPwd);



            _RecvImageTime = DateTime.Now;
            CamOrgName = TempDir + _RecvImageTime.ToString("yyyy_MM_dd_HH_mm_ss") + ".jpg";   
  
            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.Credentials = new NetworkCredential(camInfo.UserID, camInfo.UserPwd);
                    client.Headers[HttpRequestHeader.ContentType] = "image/jpeg";
                    client.TimeOut = 3000;



                    //Byte[] data = await client.DownloadDataTaskAsync(strUri);
                    //File.WriteAllBytes(CamOrgName, data);

                    //if (IsSaveTemp)
                    //{
                    //    await client.DownloadFileTaskAsync(strUri, CamOrgName);
                    //}

                    LogFile.WriteLog($"{SiteID} LOG URI {strUri}, NAME {CamOrgName}");


                    await client.DownloadFileTaskAsync(strUri, CamOrgName);

                    LogFile.WriteLog($"{SiteID} LOG CAP END");


                    bRet = true;
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($" Exception => uri={strUri} => {ex.Message}");
                return false;
            }


            return bRet;
        }
        #endregion



        //==============================================================================
        // [2020-11-29, By Pointor] - AI에 차량 검지 요청 후 정지차선 위반 차량 확인
        //==============================================================================
        int nImgWidth = 0;
        int nImgHeight = 0;

        #region [ Get DetectCar (AI) ]
        public async Task<int> GetCarInfoToAI(String strImage)
        {
            int nRet = 0;

            try
            {
                using (Image img = Image.FromFile(strImage))
                {
                    if (img == null || img.Width == 0 || img.Height == 0)
                        return -1;

                    nImgWidth = img.Width;
                    nImgHeight = img.Height;

                    DeviceInfo CamDev = GetDetectCamInfo();

                    if (CamDev == null)
                        return -1;

                    AreaInfo stopLine = CamDev.AreaList.FirstOrDefault(x => x.ZoneID == ZoneInfo.StopLine);

                    if (stopLine == null)
                        return -1;

                    Squad s = stopLine.ToSquad();

                    Pair<double, double> factor = new Pair<double, double>(
                        (double)img.Width / (double)stopLine.Width,
                        (double)img.Height / (double)stopLine.Height);

                    s = s * factor;

                    //==============================================================================
                    // 직선의 방정식 구하기
                    //==============================================================================
                    double A = Convert.ToDouble(s.LT.Y);
                    bool IsParallel = false;
                    double B = 0.0;

                    if (s.LT.Y != s.RT.Y)
                    {
                        A = Convert.ToDouble(s.LT.Y - s.RT.Y) / Convert.ToDouble(s.LT.X - s.RT.X);
                        B = s.LT.Y - (A * (double)s.LT.X);
                    }
                    else
                        IsParallel = true;


                    List<DetectInfo> AIDetectList = new List<DetectInfo>();

                    //==============================================================================
                    // Req AI 
                    //==============================================================================
                    JObject sendAI = new JObject();
                    JArray enfAreas = new JArray();

                    foreach (AreaInfo area in CamDev.AreaList)
                    {
                        if (area.ZoneID == ZoneInfo.StopLine)
                            continue;

                        JObject obj = new JObject();
                        obj["enf_area_id"] = area.LaneID.ToString();

                        //obj["xy1"] = "{" + area.Pt1.X + ", " + area.Pt1.Y + "}";
                        //obj["xy2"] = "{" + area.Pt2.X + ", " + area.Pt2.Y + "}";
                        //obj["xy3"] = "{" + area.Pt3.X + ", " + area.Pt3.Y + "}";
                        //obj["xy4"] = "{" + area.Pt4.X + ", " + area.Pt4.Y + "}";

                        Squad sxy = area.ToSquad();
                        sxy = sxy * factor;

                        obj["xy1"] = "{" + sxy.LT.X + ", " + sxy.LT.Y + "}";
                        obj["xy2"] = "{" + sxy.RT.X + ", " + sxy.RT.Y + "}";
                        obj["xy3"] = "{" + sxy.LB.X + ", " + sxy.LB.Y + "}";
                        obj["xy4"] = "{" + sxy.RB.X + ", " + sxy.RB.Y + "}";

                        enfAreas.Add(obj);
                    }

                    sendAI["enf_area"] = enfAreas;

                    // Image -> Base64 
                    Byte[] imgData = File.ReadAllBytes(strImage);
                    sendAI["enf_image"] = Convert.ToBase64String(imgData);

                    _RecvAITime = DateTime.Now;

                    // AI Server Info
                    ServerInfo aiServer = GlobalVariable.Instance().IctSkAIModule;
                    //String uri = $"http://{aiServer.IP}:{aiServer.Port}/seokyung/AI/reqCar.api";
                    String uri = $"http://{aiServer.IP}:{aiServer.Port}/car";
                    //String uri = $"http://127.0.0.1:{aiServer.Port}/car";

                    String strRet = await SendJsonData(uri, sendAI.ToString(Newtonsoft.Json.Formatting.Indented));

                    if (strRet == "")
                        return -1;

                    string orgFilePath = ResultDir + _RecvImageTime.ToString("yyyy-MM-dd_HH_mm_ss");

                    // AI Result - Json
                    string AIResultFile = orgFilePath + "_AI_Result.json";

                    //if (IsSaveResult)
                    //{
                    //    File.WriteAllText(AIResultFile, strRet);
                    //}

                    File.WriteAllText(AIResultFile, strRet);

                    JObject aiRet = JObject.Parse(strRet);
                    int CarCount = aiRet["car_count"].ToInt();
                    JArray CarAreas = (JArray)aiRet["car_area"];
                    nRet = CarCount;

                    foreach (JObject c in CarAreas)
                    {
                        int nLane = c["enf_area_id"].ToInt();
                        Point pt1 = GetXYValue(c["xy1"].ToString());
                        Point pt2 = GetXYValue(c["xy2"].ToString());
                        Point pt3 = GetXYValue(c["xy3"].ToString());
                        Point pt4 = GetXYValue(c["xy4"].ToString());

                        double minX = Math.Min(pt1.X, Math.Min(pt2.X, Math.Min(pt3.X, pt4.X)));
                        double minY = Math.Min(pt1.Y, Math.Min(pt2.Y, Math.Min(pt3.Y, pt4.Y)));
                        double maxX = Math.Max(pt1.X, Math.Max(pt2.X, Math.Max(pt3.X, pt4.X)));
                        double maxY = Math.Max(pt1.Y, Math.Max(pt2.Y, Math.Max(pt3.Y, pt4.Y)));

                        double midX = minX + ((maxX - minX) / 2.0);

                        bool intrude = false;

                        // 검출 차량 정지선 위반 확인
                        if (IsParallel)
                        {
                            if (maxY > A)
                                intrude = true;
                        }
                        else
                        {
                            double dV = A * midX + B;
                            if (maxY > dV)
                                intrude = true;
                        }

                        // 정지선 위반 여부 확인
                        this.intrude = this.intrude || intrude;

                        try
                        {
                            DetectInfo dt = DetectDic[nLane];
                            if (dt == null)
                            {
                                LogFile.WriteLog("차선 정보가 올바르지 않습니다. 설정을 확인해 주세요");
                                return -1;
                            }
                            else
                            {
                                dt.DetectTime = _RecvImageTime;
                                dt.RecvAITime = _RecvAITime;
                                dt.SignalTime = _RecvSignalTime;
                                dt.CarBoundary = new Rectangle(pt1.X, pt1.Y,
                                    (pt2.X - pt1.X), (pt4.Y - pt1.Y));

                                // 업데이트
                                if (intrude && dt.IsIntrudeCar == false)
                                {
                                    dt.IsIntrudeCar = true;
                                    dt.IsChange = true;

                                    string strCropFile = orgFilePath + $"_Lane{nLane}_LPR.jpg";

                                    //if (IsSaveResult)
                                    //{
                                    //    ImageUtils.ScaleUpCropImageFile(CamOrgName, strCropFile, dt.CarBoundary.Value);

                                    //}

                                    Utils.ImageUtils.ScaleUpCropImageFile(CamOrgName, strCropFile, dt.CarBoundary.Value);


                                    string strBackFile = orgFilePath + $"_Lane{nLane}_Back.jpg";

                                    //if (IsSaveResult)
                                    //{
                                    //    ImageUtils.DrawImage(CamOrgName, strBackFile, dt, s.LT, s.RT);

                                    //}

                                    Utils.ImageUtils.DrawImage(CamOrgName, strBackFile, dt, s.LT, s.RT);


                                    dt.LPRImageFilename = strCropFile;
                                    dt.BackImageFilename = strBackFile;                                    
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            LogFile.WriteLog(ex.Message);
                            return -1;
                        }

                    }

                    string strResultFile = orgFilePath + "_Result.jpg";
                    //if (IsSaveResult)
                    //{
                    //    ImageUtils.DrawAllRectImage(CamOrgName, strResultFile, DetectDic, s.LT, s.RT);

                    //}
                    Utils.ImageUtils.DrawAllRectImage(CamOrgName, strResultFile, DetectDic, s.LT, s.RT);

                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($" Exception => {ex.Message}");
                return -1;
            }

            return nRet;
        }

        private Point GetXYValue(String strXY)
        {
            try
            {
                strXY = strXY.Replace("{", "");
                strXY = strXY.Replace("}", "");
                String[] XY = strXY.Split(new char[] { ',' });

                return new Point(Convert.ToInt32(XY[0]),
                    Convert.ToInt32(XY[1]));
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[GetXYValue] - {strXY} => {ex.Message}");
                return new Point(0, 0);
            }
        }
        #endregion


        //==============================================================================
        // [2020-11-29, By Pointor] - 검지 초기화 
        //==============================================================================
        public void DetectInfoReset()
        {
            OperMsg = $"=> 신호가 변경되었습니다. - Signal_Green => Signal_Red !!";
            InitDetectInfo();
        }


        //==============================================================================
        // [2020-11-29, By Pointor] - 번호 인식
        //==============================================================================
        public bool GetLPRResult_Local()
        {
            foreach(KeyValuePair<int, DetectInfo> k in DetectDic)
            {
                DetectInfo detectInfo = k.Value;

                if(detectInfo.IsChange)
                {
                    LPRManager lprManager = GlobalVariable.Instance().LPREngine;
                    if (lprManager != null)
                    {
                        lprManager.AddLPRQueue(detectInfo);

                        if (detectInfo.LPRWaitEvent.WaitOne(MAX_LPR_TIMEOUT))
                        {
                            // 기타 처리
                            string resultFilename = ResultDir + _RecvImageTime.ToString("yyyy-MM-dd_HH_mm_ss");
                            resultFilename += $"_{detectInfo.LPRResult.CarNum}.json";

                            JObject obj = new JObject();
                            obj["x"] = detectInfo.LPRResult.LPRRect.X;
                            obj["y"] = detectInfo.LPRResult.LPRRect.Y;
                            obj["width"] = detectInfo.LPRResult.LPRRect.Width;
                            obj["height"] = detectInfo.LPRResult.LPRRect.Height;
                            obj["LPRResult"] = detectInfo.LPRResult.LPRResult;
                            obj["CarNum"] = detectInfo.LPRResult.CarNum;
                            obj["CarType"] = detectInfo.LPRResult.CarType;
                            obj["SpentTime"] = detectInfo.LPRResult.SpentTime;

                            File.WriteAllText(resultFilename, obj.ToString(Formatting.Indented));

                        }
                        else
                            continue;
                    }
                }
            }

            return true;
        }

        //==============================================================================
        // [2020-11-29, By Pointor] - 결과 저장 및 전송
        //==============================================================================
        #region [ Send Detect Result ]
        public async Task<bool> SendDetectResult()
        {
            foreach (KeyValuePair<int, DetectInfo> k in DetectDic)
            {
                DetectInfo detectInfo = k.Value;

                if (detectInfo.IsChange)
                {
                    // 번호판 보정
                    string lpr = detectInfo.LPRResult.CarNum;
                    string subLPR = lpr.Substring(lpr.Length - 4);

                    if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }
                    else if (subLPR == "****")
                    {
                        detectInfo.LPRResult.CarNum = "********";
                    }

                    if (detectInfo.IsIntrudeCar)
                    {                       
                        // Send Client 
                        Task t1 = Task.Run(() => SendDetectCarToClient(detectInfo));

                        // Send Led
                        Task t2 = Task.Run(() => SendLedData(detectInfo));

                        // Send INNODEP Server
                        if (GlobalVariable.Instance().IsSendInnodepServer)
                        {
                            Task t3 = Task.Run(() => SendInnodepServerData(detectInfo));
                        }

                        // Send DB (tb_device_status_cur)
                        Task t4 = Task.Run(() => SendPostUpdateMsgToDbWorker(detectInfo));

                        Task.Run(() => PlayAuroraSound_StopLineNotComply());
                    }

                    if (IsUploadData)
                    {
                        // Upload DB
                        Task t1 = Task.Run(() => SaveDetectInfo(detectInfo));

                        // Time Log
                        Task t2 = Task.Run(() => InsertTimeLog(detectInfo));
                    }
                    
                    detectInfo.IsChange = false;
                }
            }

            return true;
        }

        public async Task<int> SendDetectCarToClient(DetectInfo detectInfo)
        {
            if (GlobalVariable.Instance().ClientInfo == null)
                return -1;

            JObject SendMsg = new JObject();
            SendMsg["site_id"] = SiteID;
            SendMsg["event_id"] = GlobalVariable.Instance().GetEventID().ToString();

            // Image (Base64-Image)
            SendMsg["lpr_image"] = detectInfo.LPRImageFilename.Replace(ResultDir,
                $"http://{IctSkUtils.GetMyIP()}:{GlobalVariable.Instance().WebServerPort}/result/{SiteID}/");
            SendMsg["back_image"] = detectInfo.BackImageFilename.Replace(ResultDir,
                $"http://{IctSkUtils.GetMyIP()}:{GlobalVariable.Instance().WebServerPort}/result/{SiteID}/");

            // LPR Info
            SendMsg["car_num"] = Convert.ToBase64String(Encoding.Default.GetBytes(detectInfo.LPRResult.CarNum));

            // 차선
            SendMsg["lane"] = detectInfo.LaneID.ToString();

            // 검출 시간
            SendMsg["detect_time"] = detectInfo.DetectTime.ToString("yyyyMMddHHmmss");

            // 검출 영역
            JObject tmpData = new JObject();
            tmpData["id"] = "1";

            tmpData["width"] = nImgWidth.ToString();
            tmpData["height"] = nImgHeight.ToString();

            Rectangle rt = detectInfo.CarBoundary.Value;
            tmpData["left"] = rt.X;
            tmpData["top"] = rt.Y;
            tmpData["right"] = rt.X + rt.Width;
            tmpData["bottom"] = rt.Y + rt.Height;

            SendMsg["detect"] = tmpData;

            ClientInfo Client = GlobalVariable.Instance().ClientInfo;
            String uri = $"http://{Client.IP}:{Client.Port}/client/detect_car.evt";

            String strRet = await SendJsonData(uri, SendMsg.ToString(Newtonsoft.Json.Formatting.Indented));

            if (strRet == "")
                return -1;

            return 1;
        }

        public async Task<bool> SendLedSignalData(SignalColor color)
        {
            DeviceInfo ledInfo = DeviceList.FirstOrDefault(l => l.DevType == "006");

            if (ledInfo == null)
                return false;

            JObject SendMsg = new JObject();

            SendMsg["led_mode"] = ((int)color).ToString();

            String uri = $"http://{ledInfo.IP}:{ledInfo.Port}";

            String strRet = await SendJsonData(uri, SendMsg.ToString(Newtonsoft.Json.Formatting.Indented));

            if (strRet == "")
                return false;

            return true;
        }

        public async Task SendLedIsIntrudeCar()
        {
            DeviceInfo ledInfo = DeviceList.FirstOrDefault(l => l.DevType == "006");

            if (ledInfo == null)
                return;

            if (DetectDic.Any(item => item.Value.IsIntrudeCar == true))
                return;

            Task.Run(() => PlayAuroraSound_StopLineComply());

            JObject SendMsg = new JObject();

            SendMsg["led_mode"] = "-1";

            String uri = $"http://{ledInfo.IP}:{ledInfo.Port}";

            String strRet = await SendJsonData(uri, SendMsg.ToString(Newtonsoft.Json.Formatting.Indented));

            LogFile.WriteLog($"[{SiteID}] SendLedIsIntrudeCar Result : {strRet}");

            if (strRet == "")
                return;

            return;
        }

        public async Task SendLEDJayWalk()
        {
            DeviceInfo ledInfo = DeviceList.FirstOrDefault(l => l.DevType == "006");

            if (ledInfo == null)
                return;

            JObject SendMsg = new JObject();

            SendMsg["event_code"] = "50";

            String uri = $"http://{ledInfo.IP}:{ledInfo.Port}";

            String strRet = await SendJsonData(uri, SendMsg.ToString(Newtonsoft.Json.Formatting.Indented));

            if (strRet == "")
                return;

            return;
        }

        public async Task<bool> SendLedData(DetectInfo detectInfo)
        {
            DeviceInfo ledInfo = DeviceList.FirstOrDefault(l => l.DevType == "006");

            if (ledInfo == null)
                return false;

            JObject SendMsg = new JObject();
            JArray RoadArray = new JArray();
            JObject Road = new JObject();

            Byte[] imgData = File.ReadAllBytes(detectInfo.LPRImageFilename);
            Road["Road_pic"] = Convert.ToBase64String(imgData);
            //Road["Road_text"] = Convert.ToBase64String(Encoding.Default.GetBytes(detectInfo.LPRResult.CarNum));

            if (detectInfo.LPRResult.IsSuccess)
            {
                string LPRText = $"{LPRHeader}{detectInfo.LPRResult.CarNum.Substring(detectInfo.LPRResult.CarNum.Length - LPRLenghtFromEnd)}";
                Road["Road_text"] = Convert.ToBase64String(Encoding.Default.GetBytes(LPRText));
            }
            else
            {
                Road["Road_text"] = Convert.ToBase64String(Encoding.Default.GetBytes(detectInfo.LPRResult.CarNum));
            }

            RoadArray.Add(Road);

            SendMsg["Road"] = RoadArray;

            String uri = $"http://{ledInfo.IP}:{ledInfo.Port}";

            String strRet = await SendJsonData(uri, SendMsg.ToString(Newtonsoft.Json.Formatting.Indented));

            if (strRet == "")
                return false;

            return true;
        }

        public async Task<bool> SendPostUpdateMsgToDbWorker(DetectInfo detectInfo)
        {
            DeviceInfo camInfo = DeviceList.FirstOrDefault(l => l.DevType == "002");

            string siteId = camInfo.SiteID;
            int deviceId = camInfo.DBIdx;
            // img_data
            Byte[] imgData = File.ReadAllBytes(detectInfo.LPRImageFilename);
            string base64Str = Convert.ToBase64String(imgData);
            // text_data
            string textData = $"{LPRHeader}{detectInfo.LPRResult.CarNum.Substring(detectInfo.LPRResult.CarNum.Length - LPRLenghtFromEnd)}";
            // con_time, data_time
            string curTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            using (MySqlConnection connection = new MySqlConnection(GlobalVariable.Instance().DBInfo.GetConnectString()))
            {
                try
                {
                    connection.Open();
                    string query = $"INSERT INTO tb_device_status_cur (site_id, device_id, con_time, img_data, text_data, data_time) " +
                                   $"VALUES (@site_id, @device_id, @con_time, @img_data, @text_data, @data_time) " +
                                   $"ON DUPLICATE KEY UPDATE con_time = VALUES(con_time), img_data = VALUES(img_data), text_data = VALUES(text_data), data_time = VALUES(data_time)";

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
                    return false;
                }
            }

            return true;
        }

        public async Task SendInnodepServerData(DetectInfo detectInfo)
        {
            try
            {
                if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                    return;

                JObject SendMsg = new JObject();
                JObject location_info = new JObject();
                JObject orign_msg = new JObject();

                SendMsg["area"] = "11470";
                SendMsg["event_code"] = "CROSS_STOP_LANE_EVENT";
                SendMsg["event_asset_code"] = SiteID;
                SendMsg["event_name"] = "정지 차선 위반 이벤트";
                SendMsg["event_place_name"] = SiteName;
                SendMsg["event_contents"] = "정지 차선 위반";
                #region [ event_location ]
                location_info["x"] = Longitude;
                location_info["y"] = Latitude;
                location_info["z"] = "0";
                #endregion
                SendMsg["event_location"] = location_info;
                #region [ event_time ]
                //DateTime currentTime = detectInfo.DetectTime;
                //long unixTimeStamp = (long)(currentTime - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                #endregion
                SendMsg["event_time"] = ((DateTimeOffset)detectInfo.DetectTime).ToUnixTimeSeconds();
                #region [ orign_msg ]
                if (detectInfo.LPRResult.IsSuccess)
                {
                    //string LPRText = $"{LPRHeader}{detectInfo.LPRResult.CarNum.Substring(detectInfo.LPRResult.CarNum.Length - LPRLenghtFromEnd)}";
                    //orign_msg["vhcl_no"] = LPRText;
                    orign_msg["vhcl_no"] = detectInfo.LPRResult.CarNum;
                }
                else
                {
                    //orign_msg["vhcl_no"] = Convert.ToBase64String(Encoding.Default.GetBytes(detectInfo.LPRResult.CarNum));
                    orign_msg["vhcl_no"] = detectInfo.LPRResult.CarNum;
                }

                int MinAreaId = GlobalVariable.Instance().GetMinAreaIdFromSameDeviceId(detectInfo.LaneID).ToInt();

                if (MinAreaId != 0)
                {
                    orign_msg["vhcl_lane"] = $"{detectInfo.LaneID - MinAreaId + 1} 차선";
                }

                Byte[] imgData = File.ReadAllBytes(detectInfo.LPRImageFilename);
                orign_msg["vhcl_image"] = Convert.ToBase64String(imgData);
                orign_msg["vhcl_speed"] = "";
                orign_msg["vhcl_cctv_ip"] = GetDetectCamInfo().IP;
                #endregion
                SendMsg["orign_msg"] = orign_msg;

                ServerInfo Server = GlobalVariable.Instance().InnodepServer;
                String uri = $"http://{Server.IP}:{Server.Port}/evt-rly/api/v1/event/cross_stop_lane";

                // 인증 토큰 생성
                SHA256Managed sha256Managed = new SHA256Managed();
                string str = $"CROSS_STOP_LANE_EVENT:{((DateTimeOffset)detectInfo.DetectTime).ToUnixTimeSeconds()}:********";
                byte[] encryptBytes = sha256Managed.ComputeHash(Encoding.UTF8.GetBytes(str));
                string token = Convert.ToBase64String(encryptBytes);

                var httpWebRequest = (HttpWebRequest)WebRequest.Create(uri);
                httpWebRequest.ContentType = "application/json";
                httpWebRequest.Method = "POST";
                httpWebRequest.Headers.Add("X-Access-Token", token);
                httpWebRequest.Headers.Add("Character-Encoding", "utf-8");
                httpWebRequest.Timeout = 5000;

                using (var streamWriter = new StreamWriter(httpWebRequest.GetRequestStream()))
                {
                    string json_str = SendMsg.ToString();
                    streamWriter.Write(json_str);
                }

                var httpResponse = (HttpWebResponse)httpWebRequest.GetResponse();

                using (Stream dataStream = httpResponse.GetResponseStream())
                using (StreamReader reader = new StreamReader(dataStream))
                {
                    string msg = reader.ReadToEnd();
                    LogFile.WriteLog($"[{SiteID}] SendInnodepServerData Status Code : {(int)httpResponse.StatusCode} Time : {detectInfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss.fff")}, CarNum : {detectInfo.LPRResult.CarNum}\n(Response)\n{msg}");
                }

                httpResponse.Close();
                httpResponse.Dispose();
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"[{SiteID}] SendInnodepServerData Error : {ex.Message}\n(Stack Trace)\n{ex.StackTrace}");
            }
            
        }

        //==============================================================================
        // [2020-11-29, By Shark] - 검지 차량 데이터 DB 업로드
        //==============================================================================

        public async Task SaveDetectInfo(DetectInfo detectinfo)
        {
            try
            {
                string strQuery = "";
                bool isUpdate = false;

                if (detectinfo.EventID != 0 && detectinfo.IsIntrudeCar)
                {
                    // Event Update
                    isUpdate = true;

                    strQuery = string.Format("UPDATE tb_event_info SET START_DATE_TIME='{0}', END_DATE_TIME='{1}', ENF_STEP_CD='003', CAR_NUM='{2}' WHERE event_id = '{3}';",
                        detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        detectinfo.LPRResult.CarNum,
                        detectinfo.EventID);
                }
                else if (detectinfo.EventID == 0)
                {
                    // Event Insert
                    isUpdate = false;

                    strQuery = string.Format("INSERT INTO tb_event_info " +
                        "(EVENT_GUBUN_CD, EVENT_TYPE_ID, EVENT_NAME, DEVICE_ID, SITE_ID, REG_DATE_TIME, START_DATE_TIME, END_DATE_TIME, EVENT_STATUS_CD, FRAME_WIDTH, FRAME_HEIGHT, OBJECT_BOX_X, OBJECT_BOX_Y, OBJECT_BOX_WIDTH, OBJECT_BOX_HEIGHT, AREA_ID, ENF_STEP_CD, CAR_NUM, SIGUGUN_CD, DONG_CD, COMPANY_CD, USER_ID, INACCURACY_CD, ACCURACY_TYPE_CD, EVALUATION_ID) values " +
                        "('002', '001', '정지선위반이벤트 ({0})', {1}, '{2}', '{3}', '{4}', '{5}', '002', 0, 0, 0, 0, 0, 0, {6}, '{7}', '{8}', '{9}', '{10}', '001', '{10}', '007', '001', 'SYSTEM'); " +
                        "SELECT LAST_INSERT_ID() AS Result;",
                        SiteName,
                        GetDetectCamInfo().DBIdx,
                        SiteID,
                        detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        detectinfo.LaneID,
                        detectinfo.IsIntrudeCar ? "002" : "001",
                        detectinfo.LPRResult.CarNum,
                        SigugunCode,
                        DongCode,
                        GlobalVariable.Instance().UserID);
                }

                if (strQuery == "")
                    return;

                if (isUpdate)
                {
                    // Event Update
                    if (!GlobalVariable.Instance().DBInfo.ExcuteNonQuery(strQuery))
                    {
                        LogFile.WriteLog($"SaveDetectInfo Update Error\n(Query)\n{strQuery}");
                        return;
                    }
                }
                else
                {
                    // Event Insert
                    SqlData data = GlobalVariable.Instance().DBInfo.ExcuteQuery(strQuery);

                    if (data.Data == null)
                    {
                        LogFile.WriteLog($"SaveDetectInfo Insert Error\n(Query)\n{strQuery}");
                        return;
                    }

                    detectinfo.EventID = uint.Parse(data.Data["Result"][0]);
                }

                // Image Server Upload
                // 3회 재전송
                for (int i = 0; i < 3; i++)
                {
                    if (ReqUploadImageData(isUpdate, detectinfo))
                    {
                        IsCurrentDetectUpload = true;
                        GlobalVariable.Instance().IsConnectUpload = true;
                        break;
                    }
                    else if (i == 2)
                    {
                        GlobalVariable.Instance().IsConnectUpload = false;
                    }
                }
            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"SaveDetectInfo Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                return;
            }
            
            
        }

        public bool ReqUploadImageData(bool isUpdate, DetectInfo detectinfo)
        {
            bool Result = false;

            ServerInfo ImageServer = GlobalVariable.Instance().ImageServer;
            string URL = $"http://{ImageServer.IP}:{ImageServer.Port}/";

            string strID = "admin";
            string strAuth = "********";
            string strCmd = isUpdate ? "platform/updateEventImg.req" : "platform/saveEventImg.req";
            URL = $"{URL}{strCmd}";

            RequestMultipart multipart = new RequestMultipart(URL);

            // Access id
            multipart.AddParam("access_id", new FormText() { Text = strID });

            // Access Token
            multipart.AddParam("access_token", new FormText() { Text = strAuth });

            // event_id
            multipart.AddParam("event_id", new FormText() { Text = detectinfo.EventID.ToString() });

            // site_id
            multipart.AddParam("site_id", new FormText() { Text = SiteID });

            // device_id
            multipart.AddParam("device_id", new FormText() { Text = GetDetectCamInfo().DBIdx.ToString() });

            string strSECD = "001";
            string strDetectDate = detectinfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss");

            for (int i = 1; i <= 2; i++)
            {
                // ENF IMG SE CD
                multipart.AddParam($"enf_img_se_cd_{i}", new FormText() { Text = strSECD });

                // DetectDate
                multipart.AddParam($"event_date_time{i}", new FormText() { Text = strDetectDate });

                // order
                multipart.AddParam($"ord_{i}", new FormText() { Text = i.ToString() });

                if (i == 1)
                {
                    // LPR Image
                    multipart.AddParam($"image_{i}", new FormFile()
                    {
                        ContentType = ContentTypes.JPEG,
                        FilePath = detectinfo.LPRImageFilename
                    });
                }
                else if (i == 2)
                {
                    // LPR Back Image
                    multipart.AddParam($"image_{i}", new FormFile()
                    {
                        ContentType = ContentTypes.JPEG,
                        FilePath = detectinfo.BackImageFilename
                    });
                }
            }

            ResponseData ResData = multipart.Send();

            if (ResData.IsSuccess)
            {
                try
                {
                    JObject ResJson = JObject.Parse(ResData.Response);
                    if (ResJson.ContainsKey("result_code"))
                    {
                        if (int.Parse(ResJson["result_code"].ToString()) == 0)
                        {
                            Result = true;
                        }
                        else
                            Result = false;

                    }
                    else
                        Result = false;

                }
                catch
                {
                    Result = false;

                }
            }
            else
            {
                LogFile.WriteLog($"ReqUploadImageData Request Error\n(Exception)\n{ResData.Ex.Message}");
                Result = false;
            }

            return Result;
        }

        #endregion 

        //==============================================================================
        // [2020-11-29, By Pointor] - 위반 차량 검지 함수
        //==============================================================================
        #region [ Detect Func ]
        public async Task DetectFunc(int nDetectCount)
        {
            // 중간 신호 확인
            if (SigColor == SignalColor.Signal_Red)
            {
                DetectInfoReset();
                return;
            }

            OperMsg = $"{nDetectCount}차 단속을 시작 합니다. [사진 캡처]";
            LogFile.WriteLog($"{SiteID} " + OperMsg);



            // 현재 이미지 Capture
            bool tf = await GetCaptureImage();


            if (!tf)
            {
                OperMsg = "이미지를 얻는데 실패했습니다.";
                LogFile.WriteLog($"{SiteID} " + OperMsg);
                return;
            }

            // 중간 신호 확인
            if (SigColor == SignalColor.Signal_Red)
            {
                DetectInfoReset();
                return;
            }

            OperMsg = $"AI Server에 차량검출을 요청 합니다.";
            LogFile.WriteLog($"{SiteID} " + OperMsg);

            // AI를 통한 차량 검출 
            // 정지선 위반 검출
            // 검출된 차량 차선 확인
            int nRetCount = await GetCarInfoToAI(CamOrgName);

            if (nRetCount < 0)
            {
                OperMsg = "AI Server에 차량검출에 실패했습니다.";
                LogFile.WriteLog($"{SiteID} " + OperMsg);
                return;
            }
            else if(nRetCount == 0)
            {
                OperMsg = "AI Server - 검출된 차량이 없습니다.";
                PlayAuroraSound_StopLineNoCar();
                LogFile.WriteLog($"{SiteID} " + OperMsg);
                return;
            }
            else
            {
                OperMsg = $"AI Server - 모든 차선에서 {nRetCount}대의 차량이 검출되었습니다.";
                LogFile.WriteLog($"{SiteID} " + OperMsg);
            }

            // 중간 신호 확인
            if (SigColor == SignalColor.Signal_Red)
            {
                DetectInfoReset();
                return;
            }

            OperMsg = "번호인식을 수행합니다.";
            LogFile.WriteLog($"{SiteID} " + OperMsg);

            // 번호 인식 
            GetLPRResult_Local();
            
            // 중간 신호 확인
            if (SigColor == SignalColor.Signal_Red)
            {
                DetectInfoReset();
                return;
            }

            OperMsg = $"{nDetectCount} 차 결과를 전송 합니다.";
            LogFile.WriteLog($"{SiteID} " + OperMsg);

            // 결과 전송
            await Task.Run(() => SendDetectResult());

            OperMsg = "결과 전송 완료";
            LogFile.WriteLog($"{SiteID} " + OperMsg);
        }

        #endregion

        #region [ Aurora Emergency Bell Func ]

        public void PlayAuroraSound_StopLineNotComply()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_StopLineNotComply)
                IsAfterChangeSig_StopLineNotComply = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_StopLineNotComply);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineNotComply Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineNotComply Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }


        public void PlayAuroraSound_StopLineComply()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_StopLineComply)
                IsAfterChangeSig_StopLineComply = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_StopLineComply);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineComply Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineComply Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }

        public void PlayAuroraSound_StopLineNoCar()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_StopLineNoCar)
                IsAfterChangeSig_StopLineNoCar = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_StopLineNoCar);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineNoCar Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_StopLineNoCar Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }

        public void PlayAuroraSound_DetectBicycle()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_DetectBicycle)
                IsAfterChangeSig_DetectBicycle = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            DateTime n = DateTime.Now;
            TimeSpan timeout = TimeSpan.FromSeconds(10);
            while (true)
            {
                if (IsAfterSecFinishedFirstDetect)
                    break;
                else if ((DateTime.Now - n).TotalSeconds >= timeout.TotalSeconds)
                    return;
                else
                    Task.Delay(TimeSpan.FromMilliseconds(500));
            }

            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_DetectBicycle);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_DetectBicycle Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_DetectBicycle Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }

        public void PlayAuroraSound_SigRed()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_SigRed)
                IsAfterChangeSig_SigRed = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_SigRed);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] layAuroraSound_SigRed Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_SigRed Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }

        public void PlayAuroraSound_DetectJaywalk()
        {
            if (AuroraBellPhoneNum == null || AuroraBellPhoneNum == "")
                return;

            if (IsAfterChangeSig_DetectJaywalk)
                IsAfterChangeSig_DetectJaywalk = false;
            else
                return;

            if (!GlobalVariable.Instance().IsAuroraEmergencyBellRunTime())
                return;

            // 원래 무단횡단 멘트가 있었으나 신호변경멘트와 동일하게 표출
            var result = GlobalVariable.Instance().AuroraEmergencyServerLib.PlaySoundNum(AuroraBellPhoneNum, GlobalVariable.Instance().SoundNum_SigRed);

            if (result.IsSuccess)
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_DetectJaywalk Send Sucess");
            }
            else
            {
                LogFile.WriteLog($"[{SiteID}] PlayAuroraSound_DetectJaywalk Send Failed\n(Message)\n{result.Ex.Message}");
            }
        }

        public void Init_SoundFlag()
        {
            IsAfterChangeSig_StopLineNotComply = true;
            IsAfterChangeSig_StopLineComply = true;
            IsAfterChangeSig_StopLineNoCar = true;
            IsAfterChangeSig_SigRed = true;
            IsAfterChangeSig_DetectBicycle = true;
            IsAfterSecFinishedFirstDetect = false;
            IsAfterChangeSig_DetectJaywalk = true;
        }

        public void Init_IsAfterSecFinishedFirstDetect()
        {
            Task.Run(() =>
            {
                Task.Delay(TimeSpan.FromSeconds(5));
                IsAfterSecFinishedFirstDetect = true;
            });
        }

        #endregion

        #region [ Serialize & Deserialize ]

        public JObject SerializeFailover()
        {
            JObject json = new JObject();

            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(SiteName)] = SiteName.ToString();
            json[nameof(ServerId)] = ServerId.ToString();
            json[nameof(SiteDesc)] = SiteDesc.ToString();
            json[nameof(SigugunCode)] = SigugunCode.ToString();
            json[nameof(DongCode)] = DongCode.ToString();
            json[nameof(Title)] = Title.ToString();
            json[nameof(LaneCount)] = LaneCount.ToString();

            JArray dinfos = new JArray();
            foreach (DeviceInfo dinfo in DeviceList)
            {
                dinfos.Add(dinfo.Serialize());
            }
            json[nameof(DeviceList)] = dinfos;

            JArray DetectArray = new JArray();
            foreach (var detectinfo in DetectDic)
            {
                if (detectinfo.Value.CarBoundary != null)
                {
                    JObject detectjson = new JObject();
                    detectjson["key"] = detectinfo.Key.ToString();
                    detectjson["value"] = detectinfo.Value.Serialize();
                    DetectArray.Add(detectjson);
                }
            }

            json[nameof(DetectDic)] = DetectArray;

            return json;
        }

        public void DeserializeFailover(JObject json)
        {
            SiteName = json[nameof(SiteName)].ToString();
            ServerId = json[nameof(ServerId)].ToString().ToInt();
            SiteDesc = json[nameof(SiteDesc)].ToString();
            SigugunCode = json[nameof(SigugunCode)].ToString();
            DongCode = json[nameof(DongCode)].ToString();
            Title = json[nameof(Title)].ToString();
            LaneCount = json[nameof(LaneCount)].ToString().ToInt();

            JArray DeviceArray = JArray.Parse(json[nameof(DeviceList)].ToString());
            foreach (JObject dinfo in DeviceArray)
            {
                DeviceInfo deviceinfo = new DeviceInfo();
                deviceinfo.Deserialize(dinfo, this);
                DeviceList.Add(deviceinfo);
            }

            JArray DetectArray = JArray.Parse(json[nameof(DetectDic)].ToString());
            foreach (JObject dinfo in DetectArray)
            {
                int key = dinfo["key"].ToString().ToInt();

                DetectInfo detectinfo = new DetectInfo();
                detectinfo.Deserialize(dinfo["value"] as JObject);

                DetectDic[key] = detectinfo;
            }
        }

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(SiteName)] = SiteName.ToString();
            json[nameof(ServerId)] = ServerId.ToString();
            json[nameof(SiteDesc)] = SiteDesc.ToString();
            json[nameof(SigugunCode)] = SigugunCode != null ? SigugunCode.ToString() : "";
            json[nameof(DongCode)] = DongCode != null ? DongCode.ToString() : "";
            json[nameof(Title)] = Title.ToString();
            json[nameof(LaneCount)] = LaneCount.ToString();

            JArray dinfos = new JArray();
            foreach (DeviceInfo dinfo in DeviceList)
            {
                dinfos.Add(dinfo.Serialize());
            }
            json[nameof(DeviceList)] = dinfos;

            return json;
        }

        public void Deserialize(JObject json)
        {
            SiteID = json[nameof(SiteID)].ToString();
            SiteName = json[nameof(SiteName)].ToString();
            ServerId = json[nameof(ServerId)].ToString().ToInt();
            SiteDesc = json[nameof(SiteDesc)].ToString();
            SigugunCode = json[nameof(SigugunCode)].ToString();
            DongCode = json[nameof(DongCode)].ToString();
            Title = json[nameof(Title)].ToString();
            LaneCount = json[nameof(LaneCount)].ToString().ToInt();

            JArray dinfos = JArray.Parse(json[nameof(DeviceList)].ToString());
            foreach (JObject dinfo in dinfos)
            {
                DeviceInfo deviceinfo = new DeviceInfo();
                deviceinfo.Deserialize(dinfo, this);
                DeviceList.Add(deviceinfo);
            }
        }

        #endregion

    }
}

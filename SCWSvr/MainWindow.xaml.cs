using IctSkCommon;
using Newtonsoft.Json.Linq;
using SCWSvr.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Telerik.Windows.Controls;
using log4net;
using System.Collections.ObjectModel;
using System.Threading;
using SCWSvr.Web;
using System.Net;
using System.Windows.Threading;
using WatsonWebserver;
using IctSkCommon.Sys;
using IctSkCommon.Utils;
using System.Text.RegularExpressions;
using System.Net.NetworkInformation;

namespace SCWSvr
{
    public class MainWindowVM : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(MainWindowVM));

        public MainWindowVM()
        {
            Sites = GlobalVariable.Instance().Sites;
            CreateServer();

            systemTimer.Interval = TimeSpan.FromMilliseconds(1000);
            systemTimer.Tick += SystemTimer_Tick;
            systemTimer.Start();

            StartLEDPingState();
        }

        private void SystemTimer_Tick(object sender, EventArgs e)
        {
            SystemDate = DateTime.Now.ToString("yyyy-MM-dd");
            SystemTime = DateTime.Now.ToString("HH:mm:ss");
        }


        #region [ Field ]
        DispatcherTimer systemTimer = new DispatcherTimer();

        private string _SystemDate;
        public string SystemDate
        {
            set { _SystemDate = value; OnPropertyChanged("SystemDate"); }
            get { return _SystemDate; }
        }

        private string _SystemTime;
        public string SystemTime
        {
            get { return _SystemTime; }
            set { _SystemTime = value; OnPropertyChanged("SystemTime"); }
        }

        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return _Sites; }
            set { _Sites = value; OnPropertyChanged("Sites"); }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); }
            get { return _SelectedSite; }
        }

        //private HttpServer httpServer = null;   // Web Server instance


        // 2021-05-04, By Pointor - 로그인 관련
        private bool _IsLogin;
        public bool IsLogin
        {
            set
            {
                _IsLogin = value;
                OnPropertyChanged("IsShowLoginBtn");
                OnPropertyChanged("IsShowUserInfo");
            }

            get { return _IsLogin; }
        }

        public Visibility IsShowLoginBtn
        {
            get { return _IsLogin ? Visibility.Collapsed : Visibility.Visible; }
        }

        public Visibility IsShowUserInfo
        {
            get { return _IsLogin ? Visibility.Visible : Visibility.Collapsed; }
        }

        private AuthInfo _UserInfo;
        public AuthInfo UserInfo
        {
            set { _UserInfo = value; OnPropertyChanged("UserInfo"); }
            get { return _UserInfo; }
        }

        #endregion


        #region [ Event ]

        private RelayCommand<MainWindow> _LoginCommand;
        public RelayCommand<MainWindow> LoginCommand
        {
            get { return _LoginCommand ?? (_LoginCommand = new RelayCommand<MainWindow>(OnLogin)); }
        }

        private RelayCommand<MainWindow> _VideoCommand;
        public RelayCommand<MainWindow> VideoCommand
        {
            set { _VideoCommand = value; OnPropertyChanged("VideoCommand"); }
            get { return _VideoCommand ?? (_VideoCommand = new RelayCommand<MainWindow>(OnVideo, CanVideo)); }
        }

        private bool CanVideo(MainWindow mainWin)
        {
            if (SelectedSite == null)
                return false;

            return true;
        }

        public void OnVideo(MainWindow mainWin)
        {
            DeviceInfo cam = SelectedSite.GetDetectCamInfo();

            if (cam == null)
                return;

            // 영상 보기
            VideoWin win = new VideoWin(cam);
            win.Owner = mainWin;
            win.ShowDialog();
        }

        private void OnLogin(MainWindow mainwin)
        {
            LoginWin win = new LoginWin();
            win.Owner = mainwin;
            if (win.ShowDialog() == true)
            {
                UserInfo = win.Model.UserInfo;
                IsLogin = true;
            }
        }

        private RelayCommand _LogoutCommand;
        public RelayCommand LogoutCommand
        {
            get { return _LogoutCommand ?? (_LogoutCommand = new RelayCommand(OnLogout)); }
        }

        private void OnLogout()
        {
            IsLogin = false;
            RadWindow.Alert("사용자 로그아웃 되었습니다.");
        }

        private RelayCommand<MainWindow> _SettingCommand;
        public RelayCommand<MainWindow> SettingCommand
        {
            get { return _SettingCommand ?? (_SettingCommand = new RelayCommand<MainWindow>(OnSetting)); }
        }

        private void OnSetting(MainWindow mainWin)
        {
            SettingWin settingWin = new SettingWin();
            settingWin.Owner = mainWin;
            settingWin.ShowDialog();
        }
        #endregion


        //#region [ Web Server ]
        //private void CreateWebServer()
        //{
        //    var route_config = new List<Route>() {
        //        new Route {
        //            Name = "Hello Handler",
        //            UrlRegex = @"^/$",
        //            Method = "GET",
        //            Callable = HomeIndex
        //        },
        //        new Route {
        //            Name = "SignalChange",
        //            UrlRegex = @"^/signallight/setColor(.*)$",
        //            Method = "POST",
        //            Callable = SignalChangeHandler
        //        },
        //        new Route()
        //            {
        //                Callable = new FileSystemRouteHandler()
        //                {
        //                    BasePath = AppDomain.CurrentDomain.BaseDirectory + "Result"
        //                }.Handle,
        //                UrlRegex = "^\\/result\\/(.*)$",
        //                Method = "GET"
        //            }
        //    };

        //    httpServer = new HttpServer(
        //        GlobalVariable.Instance().WebServerPort,
        //        route_config);

        //    Thread thread = new Thread(new ThreadStart(httpServer.Listen));
        //    thread.Start();
        //}


        //private HttpResponse HomeIndex(HttpRequest request)
        //{
        //    return new HttpResponse()
        //    {
        //        ContentAsUTF8 = "Hello",
        //        ReasonPhrase = "OK",
        //        StatusCode = "200"
        //    };

        //}

        //public async Task<String> SendJsonData(String uri, String jsonData)
        //{
        //    String ret = "";

        //    try
        //    {
        //        using (MyWebClient client = new MyWebClient())
        //        {
        //            client.Headers[HttpRequestHeader.ContentType] =
        //                "application/json; charset=utf-8";

        //            client.TimeOut = 3000;

        //            ret = await client.UploadStringTaskAsync(new Uri(uri), jsonData);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        LogFile.WriteLog($"[SendJsonData] uri={uri} => {ex.Message}");
        //        return "";
        //    }


        //    return ret;
        //}

        //private HttpResponse SignalChangeHandler(HttpRequest request)
        //{
        //    //==============================================================================
        //    // [2020-11-27, By Pointor] - 신호 변경 요청 처리
        //    //==============================================================================

        //    // Signal Change (보행신호 변경)
        //    String str = request.Content;

        //    JObject ret = new JObject();
        //    ret["result_code"] = "00";
        //    ret["result_desc"] = "Success";

        //    try
        //    {
        //        JObject obj = JObject.Parse(str);

        //        if (obj != null)
        //        {
        //            String SiteID = obj["site_id"].ToString();
        //            String strColor = obj["color"].ToString();

        //            SiteInfo siteInfo = GlobalVariable.Instance().Sites.FirstOrDefault(
        //                x => x.SiteID == SiteID);

        //            if (siteInfo != null)
        //            {
        //                // 1. 연결된 클라이언트에 신호변경 이벤트 전송
        //                SendSignalLightInfoToAllClient(obj);

        //                siteInfo.DoDetect(
        //                    (strColor == "0" ? SignalColor.Signal_Red : SignalColor.Signal_Green));
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        LogFile.WriteLog(ex.Message);

        //        ret["result_code"] = "99";
        //        ret["result_desc"] = "Failed";

        //        return new HttpResponse()
        //        {
        //            ContentAsUTF8 = ret.ToString(Newtonsoft.Json.Formatting.Indented),
        //            ReasonPhrase = "OK",
        //            StatusCode = "200"
        //        };
        //    }

        //    return new HttpResponse()
        //    {
        //        ContentAsUTF8 = ret.ToString(Newtonsoft.Json.Formatting.Indented),
        //        ReasonPhrase = "OK",
        //        StatusCode = "200"
        //    };
        //}

        //public async void SendSignalLightInfoToAllClient(JObject obj)
        //{
        //    foreach (ClientInfo cli in GlobalVariable.Instance().Clients)
        //    {
        //        String uri = $"http://{cli.IP}:{cli.Port}/signallight/setColor.req";

        //        SendJsonData(uri, obj.ToString());
        //    }
        //}



        //private void DestroyWebServer()
        //{
        //    if (httpServer != null)
        //    {
        //        httpServer.Stop();
        //    }
        //}

        //#endregion

        #region [ Web Server Watson ]

        Server WebSvr = null;

        void CreateServer()
        {
            WebSvr = new Server(Network.GetIP(), GlobalVariable.Instance().WebServerPort, false, HomeIndex);
            WebSvr.Routes.Dynamic.Add(HttpMethod.POST, new Regex(@"^/signallight/setColor(.*)$"), SignalChangeHandler);

            WebSvr.Start();
        }

        void DestroyServer()
        {
            if (WebSvr != null)
            {
                if (WebSvr.IsListening)
                    WebSvr.Stop();

                WebSvr.Dispose();
                WebSvr = null;
            }
        }

        #region [ Request ]

        async Task HomeIndex(HttpContext ctx)
        {
            LogFile.WriteLog($"Request to {ctx.Request.Url} Default", $"Request");
            ctx.Response.StatusCode = 200;
            ctx.Response.StatusDescription = "OK";

            string Name = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
            await ctx.Response.Send($"(Default URL) {Name} is running !!!!");
        }

        async Task SignalChangeHandler(HttpContext ctx)
        {
            // 신호 변경 요청 처리 - By Shark

            string request = ctx.Request.DataAsString;
            string response = "";

            try
            {
                JObject obj = JObject.Parse(request);

                if (obj != null)
                {
                    String SiteID = obj["site_id"].ToString();
                    String strColor = obj["color"].ToString();

                    SiteInfo siteInfo = GlobalVariable.Instance().Sites.FirstOrDefault(
                        x => x.SiteID == SiteID);

                    if (siteInfo != null)
                    {
                        // 1. 연결된 클라이언트에 신호변경 이벤트 전송
                        Task t1 = Task.Run(() => SendSignalLightInfoToAllClient(obj));

                        // 2. 정지선 처리
                        Task t2 = Task.Run(() =>
                        siteInfo.DoDetect(
                            (strColor == "0" ? SignalColor.Signal_Red : SignalColor.Signal_Green)));

                        // 3. 신호 상태 값 업데이트
                        Task t3 = Task.Run(() => siteInfo.UpdateSignalState(strColor == "0" ? SignalColor.Signal_Red : SignalColor.Signal_Green));
                    }
                }
            }
            catch (Exception ex)
            {
                JObject json = new JObject();
                json["result_code"] = "99";
                json["result_desc"] = "Failed";

                response = json.ToString();

                LogFile.WriteLog($"SignalChangeHandler\n(Error)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}\n(Request)\n{request}");
                return;
            }
            finally
            {
                ctx.Response.StatusCode = 200;
                ctx.Response.StatusDescription = "OK";
                await ctx.Response.Send(response);
            }
        }

        #endregion

        public async void SendSignalLightInfoToAllClient(JObject obj)
        {
            foreach (ClientInfo cli in GlobalVariable.Instance().Clients)
            {
                String uri = $"http://{cli.IP}:{cli.Port}/signallight/setColor.req";

                SendJsonData(uri, obj.ToString());
            }
        }

        public async Task<String> SendJsonData(String uri, String jsonData)
        {
            String ret = "";

            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] =
                        "application/json; charset=utf-8";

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

        #endregion

        #region [ LED 상태 체크 ]

        DateTime ThreadLEDPingStateLastStart = DateTime.Now;

        public void StartLEDPingState()
        {
            Task t = Task.Run(() => LEDPingState());
        }

        public void StopLEDPingState()
        {
            ThreadLEDPingStateLastStart = DateTime.Now;
        }

        public void RestartLEDPingState()
        {
            StopLEDPingState();
            StartLEDPingState();
        }

        async void LEDPingState()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(5));
            while (DateTime.Compare(ThreadLEDPingStateLastStart, CurrentThreadStartTime) <= 0)
            {
                try
                {
                    foreach (SiteInfo site in Sites)
                    {
                        foreach (DeviceInfo dev in site.DeviceList)
                        {
                            if (dev.DevType == "006")
                            {
                                string query = "";
                                string ip = dev.IP;

                                if (PingTest(ip))
                                {
                                    query = string.Format("UPDATE tb_device_info SET mod_date_time='{0}', device_con_status_cd='003', device_disp_status='표출중' WHERE device_ip='{1}'; ",
                                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                        ip);
                                }
                                else
                                {
                                    query = string.Format("UPDATE tb_device_info SET device_disp_status='', device_con_status_cd='001' WHERE device_ip='{0}'; ",
                                        ip);
                                }

                                GlobalVariable.Instance().ExecuteQuery(query);
                                await Task.Delay(TimeSpan.FromSeconds(1));
                            }
                        }
                    }
                }
                catch(Exception ex)
                {
                    LogFile.WriteLog($"< (LEDPingState) Error >\n(Message)\n{ex.Message}\n(Stack Track)\n{ex.StackTrace}");
                }
                finally
                {
                    await Task.Delay(TimeSpan.FromMinutes(5));
                }                
            }
        }

        static bool PingTest(string ip)
        {
            bool IsSuccess = false;

            try
            {
                Ping ping = new Ping();
                int timems = 120;

                PingReply reply = ping.Send(IPAddress.Parse(ip), timems);

                if (reply.Status == IPStatus.Success)
                {
                    IsSuccess = true;
                }
                else
                {
                    IsSuccess = false;
                }
            }
            catch
            {
                IsSuccess = false;
            }

            return IsSuccess;
        }

        #endregion

        public void Close()
        {
            DestroyServer();
        }
    }

    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : RadWindow
    {

        MainWindowVM Model = new MainWindowVM();

        public MainWindow()
        {
            StyleManager.ApplicationTheme = new CrystalTheme();

            //InitPalette();
            //InitFont();
            CrystalPalette.LoadPreset(CrystalPalette.ColorVariation.Dark);
            CrystalPalette.Palette.WindowButtonsAlignment = ButtonsAlignment.Right;
            
            InitializeComponent();

            IconTemplate = this.Resources["WindowIconTemplate"] as DataTemplate;
            HeaderTemplate = this.Resources["WindowHeaderTemplate"] as DataTemplate;

            this.DataContext = Model;
        }

        private void RadWindow_Closed(object sender, WindowClosedEventArgs e)
        {
            CloseModel();
        }

        public void CloseModel()
        {
            Model.Close();
            GlobalVariable.Instance().DeInit();
        }
    }
}

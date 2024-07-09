using IctSkCommon;
using IctSkCommon.Utils;
using MySql.Data.MySqlClient;
using Newtonsoft.Json.Linq;
using SCWProxy.Model;
using SCWProxy.RelaySocket;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using Telerik.Windows.Controls;
using WatsonWebserver;

namespace SCWProxy.ViewModel
{
    public class MainWindowVM : Notifier, IDisposable
    {
        #region [ Field ]
        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return _Sites; }
            set
            {
                _Sites = value; OnPropertyChanged("Sites");

                if (IsExtendMode == Visibility.Visible)
                {
                    OnPropertyChanged("WebSvrPort");
                    OnPropertyChanged("DetectSvrIP");
                    OnPropertyChanged("DetectSvrPort");
                    OnPropertyChanged("SigIP");
                    OnPropertyChanged("SigPort");
                }
            }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); }
            get { return _SelectedSite; }
        }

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

        private RelayCommand<MainWindow> _LoginCommand;
        public RelayCommand<MainWindow> LoginCommand
        {
            get { return _LoginCommand ?? (_LoginCommand = new RelayCommand<MainWindow>(OnLogin)); }
        }


        private void OnLogin(MainWindow mainwin)
        {
            LoginWin win = new LoginWin();
            win.Owner = mainwin;
            if(win.ShowDialog() == true)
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

        RelayCommand<MainWindow> _ControlDevCmd = null;
        public RelayCommand<MainWindow> ControlDevCmd
        {
            get { return _ControlDevCmd ?? (_ControlDevCmd = new RelayCommand<MainWindow>(OnControlDev)); }
        }

        void OnControlDev(MainWindow mainWin)
        {
            ControlDevWin win = new ControlDevWin();
            
            win.Owner = GlobalVariable.Instance.MainWin; 
            win.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            win.ShowDialog();
        }

        string _TitleName;
        public string TitleName
        {
            get { return _TitleName; }
            set { _TitleName = value; OnPropertyChanged("TitleName"); }
        }

        int _MainWidth;
        public int MainWidth
        {
            get { return _MainWidth; }
            set { _MainWidth = value; OnPropertyChanged("MainWidth"); }
        }

        int _MainHeight;
        public int MainHeight
        {
            get { return _MainHeight; }
            set { _MainHeight = value; OnPropertyChanged("MainHeight"); }
        }

        ResizeMode _MainResizeMode;
        public ResizeMode MainResizeMode
        {
            get { return _MainResizeMode; }
            set { _MainResizeMode = value; OnPropertyChanged("MainResizeMode"); }
        }

        Visibility _IsDefaultMode = Visibility.Hidden;
        public Visibility IsDefaultMode
        {
            get { return _IsDefaultMode; }
            set { _IsDefaultMode = value; OnPropertyChanged("IsDefaultMode"); }
        }

        Visibility _IsExtendMode = Visibility.Hidden;
        public Visibility IsExtendMode
        {
            get { return _IsExtendMode; }
            set { _IsExtendMode = value; OnPropertyChanged("IsExtendMode"); }
        }

        bool _IsDefaultModeEnable = false;
        public bool IsDefaultModeEnable
        {
            get { return _IsDefaultModeEnable; }
            set { _IsDefaultModeEnable = value; OnPropertyChanged("IsDefaultModeEnable"); }
        }

        bool _IsExtendModeEnable = false;
        public bool IsExtendModeEnable
        {
            get { return _IsExtendModeEnable; }
            set { _IsExtendModeEnable = value; OnPropertyChanged("IsExtendModeEnable"); }
        }

        private RelayCommand<MainWindow> _LocalSettingCommand;
        public RelayCommand<MainWindow> LocalSettingCommand
        {
            get { return _LocalSettingCommand ?? (_LocalSettingCommand = new RelayCommand<MainWindow>(OnLocalSetting)); }
        }

        private void OnLocalSetting(MainWindow mainWin)
        {
            SettingLocalWin settingWin = new SettingLocalWin();
            settingWin.Owner = mainWin;
            if (settingWin.ShowDialog() == true)
            {
                RestartWebServer();
            }
        }

        RelayCommand _LocalHelper;
        public RelayCommand LocalHelper
        {
            get { return _LocalHelper ?? (_LocalHelper = new RelayCommand(OnLocalHelper)); }
        }

        public void OnLocalHelper()
        {
            //RadWindow.Alert("도움말 Open");
            //string a = (new Uri("/Resources/helper.chm", UriKind.RelativeOrAbsolute)).AbsolutePath;
            System.Diagnostics.Process.Start(@".\Resources\helper.chm");
        }

        private RelayCommand _DevTestCommand = null;
        public RelayCommand DevTestCommand
        {
            get { return _DevTestCommand ?? (_DevTestCommand = new RelayCommand(OnDevTestCommand)); }
        }

        private void OnDevTestCommand()
        {
            LocalDebugTestWin TestWin = new LocalDebugTestWin();
            TestWin.Owner = GlobalVariable.Instance.MainWin;
            TestWin.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            TestWin.ShowDialog();
        }

        #region [ ExtendMode Prop ]

        public string WebSvrPort
        {
            get { return GlobalVariable.Instance.WebSvrPort.ToString(); }
        }

        public string DetectSvrIP
        {
            get { return GlobalVariable.Instance.ExtendDetectServer.IP; }
        }

        public string DetectSvrPort
        {
            get { return GlobalVariable.Instance.ExtendDetectServer.Port.ToString(); }
        }

        public string SigIP
        {
            get { return Sites[0].DeviceList[0].IP; }
        }

        public string SigPort
        {
            get { return Sites[0].DeviceList[0].Port.ToString(); }
        }

        #endregion

        #endregion


        public MainWindowVM()
        {
            Sites = GlobalVariable.Instance.Sites;

            IsLogin = false;

            UserInfo = new AuthInfo()
            {
                UserID = "admin",
                UserPwd = "********"
            };

            InitMode();
        }

        void InitMode()
        {
            if (GlobalVariable.Instance.IsUseExtend)
            {
                InitExtend();
            }
            else
            {
                InitNormal();
            }
        }

        #region [ Mode ]

        void InitNormal()
        {
            IsDefaultMode = Visibility.Visible;
            IsDefaultModeEnable = true;

            TitleName = "교통신호 연계 서버 (V1.0 - 202011)";

            MainWidth = 1024;
            MainHeight = 800;

            MainResizeMode = ResizeMode.CanResize;

            CreateServer();
            CreateWebServer();
        }

        void InitExtend()
        {
            IsExtendMode = Visibility.Visible;
            IsExtendModeEnable = true;

            TitleName = $"신호제어기 연동 모듈 (v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Major}.{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Minor})";

            MainWidth = 450;
            MainHeight = 350;

            MainResizeMode = ResizeMode.NoResize;

            CreateWebServer();
        }

        #endregion


        #region [ MainServer ]

        AsyncPassnetServerSocket _PassnetServer = null;

        public void CreateServer()
        {
            _PassnetServer = new AsyncPassnetServerSocket();
            _PassnetServer.MaxConnect = 1000;
            _PassnetServer.Port = GlobalVariable.Instance.WebSvrPort;
            _PassnetServer.Start();

            LogFile.WriteLog($"패스넷 서버 시작 포트 : {GlobalVariable.Instance.WebSvrPort}");
        }

        public void DestroyServer()
        {
            if(_PassnetServer != null)
            {
                if (_PassnetServer.IsStarted)
                    _PassnetServer.Stop();
            }

        }


        #endregion

        #region [ WebServer ]

        Server WebServer = null;

        static async Task HomeIndex(HttpContext ctx)
        {
            LogFile.WriteLog($"Request Default", "Request");
            ctx.Response.StatusCode = 200;
            ctx.Response.StatusDescription = "OK";
            await ctx.Response.Send("IctSKSCWProxy ExtendSignalServer is running !!!!");
        }

        static async Task ReqGroundLight(HttpContext ctx)
        {
            try
            {
                string ReqStr = ctx.Request.DataAsString;

                JObject ReqJson = JObject.Parse(ReqStr);

                LogFile.WriteLog($"ReqGroundLight\n{ReqJson.ToString()}", "Request");

                string device_ip = ReqJson["ground_ip"].ToString();
                List<SiteInfo> Sites = GlobalVariable.Instance.GetSiteByDevIP(device_ip);

                foreach (SiteInfo site in Sites)
                {
                    site.GroundLightChange(ReqJson);
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"ReqGroundLight() Error -> {ex.Message},\nStackTrace\n{ex.StackTrace}", "WebServer");
            }
            finally
            {
                JObject Resp = new JObject();
                Resp["result_code"] = "00";

                ctx.Response.StatusCode = 200;
                ctx.Response.StatusDescription = "OK";
                await ctx.Response.Send(Resp.ToString());
            }
        }

        static async Task ReqExtendSignal(HttpContext ctx)
        {
            try
            {
                string ReqStr = ctx.Request.DataAsString;

                JObject ReqJson = JObject.Parse(ReqStr);

                LogFile.WriteLog($"ReqExtendSignal\n{ReqJson.ToString()}", "Request");

                string TimeExtend = ReqJson["time_extend"].ToString();
                string Time = ReqJson["time"].ToString();

                SiteInfo site = GlobalVariable.Instance.Sites[0];

                if (!GlobalVariable.Instance.IsExtendManualModeActivate)
                {
                    site.extend_selection = TimeExtend == "1" ? 1 : 0;
                    site.extend_time = int.Parse(Time);
                }


            }
            catch(Exception ex)
            {
                LogFile.WriteLog($"ReqExtendSignal() Error -> {ex.Message},\nStackTrace\n{ex.StackTrace}", "WebServer");
            }
            finally
            {
                JObject Resp = new JObject();
                Resp["result_code"] = "0";
                Resp["result_desc"] = "success";

                ctx.Response.StatusCode = 200;
                ctx.Response.StatusDescription = "OK";
                await ctx.Response.Send(Resp.ToString());
            }
        }

        static async Task ReqSendLED(HttpContext ctx)
        {
            try
            {
                string ReqStr = ctx.Request.DataAsString;

                JObject ReqJson = JObject.Parse(ReqStr);

                LogFile.WriteLog($"ReqSendLEDExtend\n{ReqJson.ToString()}", "Request");

                string ip = ReqJson["ip"].ToString();
                string port = ReqJson["port"].ToString();

                SiteInfo site = GlobalVariable.Instance.Sites[0];
                site.SendJsonLEDData($"http://{ip}:{port}/", ReqJson.ToString());

            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"ReqExtendSignal() Error -> {ex.Message},\nStackTrace\n{ex.StackTrace}", "WebServer");
            }
            finally
            {
                JObject Resp = new JObject();
                Resp["result_code"] = "0";
                Resp["result_desc"] = "success";

                ctx.Response.StatusCode = 200;
                ctx.Response.StatusDescription = "OK";
                await ctx.Response.Send(Resp.ToString());
            }
        }

        public void CreateWebServer()
        {
            //int port = AppConfiguration.GetAppConfig("ExtendWebServerPort") == null ? 9400 : int.Parse(AppConfiguration.GetAppConfig("ExtendWebServerPort"));
            int port = 9301;

            if (GlobalVariable.Instance.IsUseExtend)
            {
                port = GlobalVariable.Instance.WebSvrPort;
            }
            else
            {
                port = GlobalVariable.Instance.WebSvrPort + 1;
            }

            string hostname = GlobalVariable.Instance.WebSvrIP;
            //string hostname = IctSkCommon.Utils.IctSkUtils.GetMyIP();

            WebServer = new Server(hostname, port, false, HomeIndex);
            WebServer.Routes.Dynamic.Add(HttpMethod.POST, new Regex(@"^/ReqExtend(.*)$"), ReqExtendSignal);
            WebServer.Routes.Dynamic.Add(HttpMethod.POST, new Regex(@"^/ReqSendLED(.*)$"), ReqSendLED);
            WebServer.Routes.Dynamic.Add(HttpMethod.POST, new Regex(@"^/floor_light(.*)$"), ReqGroundLight);

            WebServer.Start();
        }

        public void DestroyWebServer()
        {
            if(WebServer != null)
            {
                WebServer.Stop();
            }
        }

        public void RestartWebServer()
        {
            DestroyWebServer();
            Sites = GlobalVariable.Instance.Sites;
            CreateWebServer();
        }

        #endregion

        public void Dispose()
        {
            DestroyServer();
            DestroyWebServer();
        }
    }
}

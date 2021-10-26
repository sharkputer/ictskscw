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
            set { _Sites = value; OnPropertyChanged("Sites"); }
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

        string _TitleName;
        public string TitleName
        {
            get { return _TitleName; }
            set { _TitleName = value; OnPropertyChanged("TitleName"); }
        }

        bool _IsExtendMode = false;
        public bool IsExtendMode
        {
            get { return _IsExtendMode; }
            set { _IsExtendMode = value; OnPropertyChanged("IsExtendMode"); }
        }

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
            TitleName = "교통신호 연계 서버 (V1.0 - 202011)";
            CreateServer();
        }

        void InitExtend()
        {
            IsExtendMode = true;
            TitleName = "신호제어기 연동 모듈";
            CreateWebServer();
        }

        #endregion


        #region [ MainServer ]

        AsyncPassnetServerSocket _PassnetServer = null;

        public void CreateServer()
        {
            _PassnetServer = new AsyncPassnetServerSocket();
            _PassnetServer.MaxConnect = 1000;
            _PassnetServer.Port = 9300;
            _PassnetServer.Start();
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

        static async Task ReqExtendSignal(HttpContext ctx)
        {
            try
            {
                string ReqStr = ctx.Request.DataAsString;

                JObject ReqJson = JObject.Parse(ReqStr);

                LogFile.WriteLog($"Request\n{ReqJson.ToString()}", "Request");

                string SiteId = ReqJson["Site_Id"].ToString();
                string TimeExtend = ReqJson["Time_Extend"].ToString();
                string Time = ReqJson["Time"].ToString();

                SiteInfo site = GlobalVariable.Instance.Sites.Where(x => x.SiteID == SiteId).First();

                if (site != null &&
                    site.SiteID != "")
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

        public void CreateWebServer()
        {
            //int port = AppConfiguration.GetAppConfig("ExtendWebServerPort") == null ? 9400 : int.Parse(AppConfiguration.GetAppConfig("ExtendWebServerPort"));
            int port = 9300;

            WebServer = new Server(IctSkCommon.Utils.IctSkUtils.GetMyIP(), port, false, HomeIndex);
            WebServer.Routes.Dynamic.Add(HttpMethod.POST, new Regex(@"^/ReqExtend(.*)$"), ReqExtendSignal);
            WebServer.Start();

        }

        public void DestroyWebServer()
        {
            if(WebServer != null)
            {
                WebServer.Stop();
            }
        }

        #endregion

        public void Dispose()
        {
            DestroyServer();
            DestroyWebServer();
        }
    }
}

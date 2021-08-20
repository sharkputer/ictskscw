using IctSkCommon;
using MySql.Data.MySqlClient;
using SCWProxy.Model;
using SCWProxy.RelaySocket;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Telerik.Windows.Controls;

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
        #endregion


        public MainWindowVM()
        {
            Sites = GlobalVariable.Instance.Sites;
            CreateServer();

            IsLogin = false;

            UserInfo = new AuthInfo()
            {
                UserID = "admin",
                UserPwd = "********"
            };
        }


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

        public void Dispose()
        {
            DestroyServer();
        }
    }
}

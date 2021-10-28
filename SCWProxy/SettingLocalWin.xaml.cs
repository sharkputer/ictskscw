using IctSkCommon;
using IctSkCommon.Utils;
using SCWProxy.Converter;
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
using System.Windows.Shapes;
using Telerik.Windows.Controls;

namespace SCWProxy
{
    public class SettingLocalWinModel : Notifier
    {
        public SettingLocalWinModel()
        {
            InitUI();
        }

        void InitUI()
        {
            WebSvrPort = GlobalVariable.Instance.WebSvrPort.ToString();

            //string[] DetectSvrIPSplit = GlobalVariable.Instance.ExtendDetectServer.IP.Split('.');
            //DetectSvrIP = new IpAddressPresentation((byte)int.Parse(DetectSvrIPSplit[0]), (byte)int.Parse(DetectSvrIPSplit[1]), (byte)int.Parse(DetectSvrIPSplit[2]), (byte)int.Parse(DetectSvrIPSplit[3])) { IsValid = true };
            DetectSvrIP = GlobalVariable.Instance.ExtendDetectServer.IP;
            DetectSvrPort = GlobalVariable.Instance.ExtendDetectServer.Port.ToString();

            //string[] SigIPSplit = GlobalVariable.Instance.Sites[0].DeviceList[0].IP.Split('.');
            //SigIP = new IpAddressPresentation((byte)int.Parse(SigIPSplit[0]), (byte)int.Parse(SigIPSplit[1]), (byte)int.Parse(SigIPSplit[2]), (byte)int.Parse(SigIPSplit[3])) { IsValid = true };
            SigIP = GlobalVariable.Instance.Sites[0].DeviceList[0].IP;
            SigPort = GlobalVariable.Instance.Sites[0].DeviceList[0].Port.ToString();

        }

        #region [ Prop ]

        string _WebSvrPort;
        public string WebSvrPort
        {
            get { return _WebSvrPort; }
            set { _WebSvrPort = value; OnPropertyChanged("WebSvrPort"); }
        }

        //IpAddressPresentation _DetectSvrIP;
        //public IpAddressPresentation DetectSvrIP
        //{
        //    get { return _DetectSvrIP; }
        //    set
        //    {
        //        if(_DetectSvrIP != value)
        //        {
        //            _DetectSvrIP = value;
        //            if(!value.IsValid)
        //            {
        //                RadWindow.Alert("보행 안전 검지 모듈 IP 입력 형식이 잘못되었습니다.");
        //                _DetectSvrIP = new IpAddressPresentation(127, 0, 0, 1);
        //            }

        //            OnPropertyChanged("DetectSvrIP");
        //        }
        //    }
        //}

        string _DetectSvrIP;
        public string DetectSvrIP
        {
            get { return _DetectSvrIP; }
            set { _DetectSvrIP = value; OnPropertyChanged("DetectSvrIP"); }
        }

        string _DetectSvrPort;
        public string DetectSvrPort
        {
            get { return _DetectSvrPort; }
            set { _DetectSvrPort = value; OnPropertyChanged("DetectSvrPort"); }
        }

        //IpAddressPresentation _SigIP;
        //public IpAddressPresentation SigIP
        //{
        //    get { return _SigIP; }
        //    set
        //    {
        //        if (_SigIP != value)
        //        {
        //            _SigIP = value;
        //            if (!value.IsValid)
        //            {
        //                RadWindow.Alert("신호제어기 연동 모듈 IP 입력 형식이 잘못되었습니다.");
        //                _SigIP = new IpAddressPresentation(127, 0, 0, 1);
        //            }

        //            OnPropertyChanged("SigIP");
        //        }
        //    }
        //}

        string _SigIP;
        public string SigIP
        {
            get { return _SigIP; }
            set { _SigIP = value; OnPropertyChanged("SigIP"); }
        }

        string _SigPort;
        public string SigPort
        {
            get { return _SigPort; }
            set { _SigPort = value; OnPropertyChanged("SigPort"); }
        }

        #endregion

        #region [ Event ]

        private RelayCommand<SettingLocalWin> _OKCommand;
        public RelayCommand<SettingLocalWin> OKCommand
        {
            get { return _OKCommand ?? (_OKCommand = new RelayCommand<SettingLocalWin>(OnOK)); }
        }
        private void OnOK(SettingLocalWin win)
        {
            if (CheckAllValue()) 
            {
                GlobalVariable.Instance.WebSvrPort = int.Parse(WebSvrPort);

                GlobalVariable.Instance.ExtendDetectServer.IP = DetectSvrIP;
                GlobalVariable.Instance.ExtendDetectServer.Port = int.Parse(DetectSvrPort);

                GlobalVariable.Instance.ResetLocalSite(SigIP, int.Parse(SigPort));

                SaveINI();

                win.DialogResult = true;
                win.Close();
            }
        }

        #endregion

        bool CheckAllValue()
        {
            if (!CheckPort(WebSvrPort.ToString()))
            {
                RadWindow.Alert("웹 서버의 Port 값을 올바르게 입력하시오. (범위 : 1024 ~ 49151)");
                return false;
            }

            if (!CheckIP(DetectSvrIP))
            {
                RadWindow.Alert("보행 안전 검지 모듈의 IP 값을 올바르게 입력하시오.");

                return false;
            }

            if (!CheckPort(DetectSvrPort.ToString()))
            {
                RadWindow.Alert("보행 안전 검지 모듈의 Port 값을 올바르게 입력하시오. (범위 : 1024 ~ 49151)");
                return false;
            }

            if (!CheckIP(SigIP))
            {
                RadWindow.Alert("신호 제어기의 IP 값을 올바르게 입력하시오.");
                return false;
            }

            if (!CheckPort(SigPort.ToString()))
            {
                RadWindow.Alert("신호 제어기의 Port 값을 올바르게 입력하시오. (범위 : 1024 ~ 49151)");
                return false;
            }

            return true;
        }

        bool CheckIP(string input)
        {
            try
            {
                string[] ipset = input.Split('.');

                if (ipset.Length != 4)
                {
                    return false;
                }

                foreach (string iponce in ipset)
                {
                    if (int.Parse(iponce) > 255 ||
                        int.Parse(iponce) < 0)
                    {
                        return false;
                    }
                }

                return true;
            }
            catch { return false; }
        }

        bool CheckPort(string input)
        {
            try
            {
                if (!(int.Parse(input) >= 1024 &&
                    int.Parse(input) <= 49151)) 
                {
                    return false;
                }

                return true;
            }
            catch { return false; }
        }

        void SaveINI()
        {
            Setting.INI.SetValue("WebSvr", "Port", WebSvrPort);
            Setting.INI.SetValue("DetectSvr", "IP", DetectSvrIP);
            Setting.INI.SetValue("DetectSvr", "Port", DetectSvrPort);
            Setting.INI.SetValue("Sig", "IP", SigIP);
            Setting.INI.SetValue("Sig", "Port", SigPort);
        }
    }

    /// <summary>
    /// SettingLocalWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class SettingLocalWin : RadWindow
    {
        SettingLocalWinModel Model = new SettingLocalWinModel();

        public SettingLocalWin()
        {
            InitializeComponent();

            this.DataContext = Model;
        }
    }
}

using IctSkCommon;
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
using log4net;
using SCWSvr.Model;

namespace SCWSvr
{

    public class DevInfoWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(DevInfoWinModel));
        private DevInfoWin _devInfoWin = null;

        
        public DevInfoWinModel()
        {
            DevInfo = new DeviceInfo();
            
            DevTypes.Add("002");    // 카메라
            DevTypes.Add("006");    // 전광판
            DevTypes.Add("008");    // 음성안내보조장치
            DevTypes.Add("027");    // 신호제어기
            DevTypes.Add("028");    // 신호연계 모듈

            DevMakers.Add("001");   // 서경산업
            DevMakers.Add("004");   // 테크윈
            DevMakers.Add("006");   // 포스텍
            DevMakers.Add("007");   // 라이브시큐
            DevMakers.Add("010");   // 패스넷
            DevMakers.Add("019");   // 한국전기교통
        }

        public DevInfoWinModel(DevInfoWin win)
           : this()
        {
            _devInfoWin = win;
        }

        public DevInfoWinModel(DevInfoWin win, DeviceInfo devInfo)
           : this(win)
        {
            DevInfo = devInfo;
        }

        #region [ Field ]
        private List<string> _DevTypes;
        public List<string> DevTypes
        {
            get { return _DevTypes ?? (_DevTypes = new List<string>()); }
        }
        private List<string> _DevMakers;
        public List<string> DevMakers
        {
            get { return _DevMakers ?? (_DevMakers = new List<string>()); }
        }
        public DeviceInfo DevInfo { set; get; }

        #endregion

        #region [ Event Handler ]
        private RelayCommand<DevInfoWin> _OKCommand;
        public RelayCommand<DevInfoWin> OKCommand
        {
            get { return _OKCommand ?? (_OKCommand = new RelayCommand<DevInfoWin>(OnOK, CanOK)); }
        }
        private void OnOK(DevInfoWin win)
        {
            win.DialogResult = true;
            win.Close();
        }

        private bool CanOK(DevInfoWin win)
        {
            if (DevInfo.DevType == "")
                return false;

            if (DevInfo.Maker == "")
                return false;

            if (DevInfo.IP == "")
                return false;

            if (DevInfo.Port == 0)
                return false;

            if (DevInfo.DevName == "")
                return false;

            if (DevInfo.UserID == "")
                return false;

            if (DevInfo.UserPwd == "")
                return false;

            return true;

        }
        #endregion
    }
    /// <summary>
    /// DevInfoWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class DevInfoWin : RadWindow
    {
        public DevInfoWinModel Model { set; get; }
        public DevInfoWin()
        {
            InitializeComponent();

            Model = new DevInfoWinModel(this);

            this.DataContext = Model;
        }
    }
}

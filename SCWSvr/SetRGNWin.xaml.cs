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
using System.Collections.ObjectModel;
using SCWSvr.Model;

namespace SCWSvr
{

    public class SetRGNWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(SetRGNWinModel));
        private SetRGNWin _SetRgnWin = null;
        public SetRGNWinModel()
        {

        }
        public SetRGNWinModel(SetRGNWin win)
            : this()
        {
            _SetRgnWin = win;
        }

        #region [ Filed ]

        private bool _IsChanged = false;

        public ObservableCollection<SiteInfo> Sites
        {
            get { return GlobalVariable.Instance().Sites; }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); OnChangedSelectedSite(); }
            get { return _SelectedSite; }
        }
        #endregion

        #region [ Event ]
        private RelayCommand _ApplyChangeCommand;
        public RelayCommand ApplyChangeCommand
        {
            get { return _ApplyChangeCommand ?? (_ApplyChangeCommand = new RelayCommand(OnApply)); }
        }

        private RelayCommand _MakeDefaultCarLaneCommnad;
        public RelayCommand MakeDefaultCarLaneCommnad
        {
            get { return _MakeDefaultCarLaneCommnad ?? (_MakeDefaultCarLaneCommnad = new RelayCommand(OnMakeDefaultCarLane, CanMakeDefaultCarLane)); }
        }

        private RelayCommand _ConnectCamWebCommand;
        public RelayCommand ConnectCamWebCommand
        {
            get { return _ConnectCamWebCommand ?? (_ConnectCamWebCommand = new RelayCommand(OnConnectCamWeb)); }
        }

        private RelayCommand<SetRGNWin> _OnOKCommand;
        public RelayCommand<SetRGNWin> OnOKCommand
        {
            get { return _OnOKCommand ?? (_OnOKCommand = new RelayCommand<SetRGNWin>(OnOK)); }
        }

        #endregion

        #region [ Event Handler ]

        private void OnChangedSelectedSite()
        {
            DeviceInfo camInfo = SelectedSite.GetDetectCamInfo();

            if(camInfo != null)
            {
                _SetRgnWin.Viewer.VideoModel.Connect(camInfo);
                //_SetRgnWin.Viewer.VideoModel.Connect(camInfo.IP, 554, camInfo.UserID, camInfo.UserPwd, $"{camInfo.DevName}", true);
                //_SetRgnWin.Viewer.VideoModel.CameraInfo = camInfo;
                _SetRgnWin.Viewer.VideoModel.ReloadAreaInfo();
            }
        }

        private void OnApply()
        {
            DeviceInfo camInfo = SelectedSite.GetDetectCamInfo();

            if (camInfo == null)
                return;

            _SetRgnWin.Viewer.GetAreaInfo(camInfo);

            GlobalVariable.Instance().DeleteAreaInfoToDB(camInfo);
            GlobalVariable.Instance().InsertAreaInfoToDB(camInfo);
        }

        private void OnMakeDefaultCarLane()
        {
            // TODO : Image Size 하드 코딩 되어 있는 부분 수정 해야 함
            // Ict융합인증 절차 끝나면 변경할 것
            DeviceInfo camInfo = SelectedSite.GetDetectCamInfo();

            if(SelectedSite.LaneCount > 0 && camInfo != null)
            {
                int init_x = 30;
                int init_y = 30;
                int width = 60;
                int height = 60;

                for(int i = 0;i < SelectedSite.LaneCount; i++)
                {
                    AreaInfo area = new AreaInfo()
                    {
                        Pt1 = new System.Drawing.Point(init_x, init_y),
                        Pt2 = new System.Drawing.Point(init_x + width, init_y),
                        Pt3 = new System.Drawing.Point(init_x + width, init_y + height),
                        Pt4 = new System.Drawing.Point(init_x, init_y + height),
                        //Width = 640,
                        //Height = 480,
                        Width = 3840,
                        Height = 2160,
                        ZoneID = ZoneInfo.LaneArea,
                        LaneID = i + 1
                    };

                    camInfo.AreaList.Add(area);

                    init_x += width + 5;
                    init_y += height + 5;
                }

                AreaInfo stopLine = new AreaInfo()
                {
                    Pt1 = new System.Drawing.Point(init_x, init_y),
                    Pt2 = new System.Drawing.Point(init_x + width, init_y),
                    Pt3 = new System.Drawing.Point(init_x, init_y),
                    Pt4 = new System.Drawing.Point(init_x + width, init_y),
                    //Width = 640,
                    //Height = 480,
                    Width = 3840,
                    Height = 2160,
                    ZoneID = ZoneInfo.StopLine
                };

                camInfo.AreaList.Add(stopLine);

            }

            _SetRgnWin.Viewer.VideoModel.ReloadAreaInfo();
        }

        private bool CanMakeDefaultCarLane()
        {
            if (SelectedSite == null)
                return false;

            if (SelectedSite.GetDetectCamInfo() == null)
                return false;

            DeviceInfo cam = SelectedSite.GetDetectCamInfo();

            if (cam.AreaList != null && cam.AreaList.Count() > 0)
                return false;

            return true;
        }

        private void OnConnectCamWeb()
        {
            if (SelectedSite == null)
                return;

            if (SelectedSite.GetDetectCamInfo() == null)
                return;

            DeviceInfo cam = SelectedSite.GetDetectCamInfo();

            System.Diagnostics.Process.Start("http://" + cam.IP);
        }

        private void OnOK(SetRGNWin win)
        {
            win.DialogResult = _IsChanged;
            win.Close();
        }
        #endregion
    }

    /// <summary>
    /// SetRGNWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class SetRGNWin : RadWindow
    {
        public SetRGNWinModel Model { set; get; }

        public SetRGNWin()
        {
            InitializeComponent();

            Model = new SetRGNWinModel(this);

            Viewer.VideoModel.IsEdit = true;

            this.DataContext = Model;
        }
    }
}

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
using IctSkCommon;
using System.Collections.ObjectModel;
using SCWSvr.Model;
using Telerik.Windows.Data;

namespace SCWSvr
{

    public class SettingWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(SettingWinModel));
        
        public SettingWin MainView { set; get; }

        public SettingWinModel()
        {
            for(int i = 0; i < 10; i++)
            {
                ProcNums.Add(i);

                InitWaitSecs.Add(i);
            }

            SelectedProcNum = 2;

            SelectedInitWaitSec = 7;
        }

        #region [ Field ]
        private string _SearchSiteName;
        public string SearchSiteName
        {
            get { return _SearchSiteName; }
            set { _SearchSiteName = value; OnPropertyChanged("SearchSiteName"); OnSearchSiteName(value); }
        }

        public ObservableCollection<SiteInfo> AllSites
        {
            get { return GlobalVariable.Instance().Sites; }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); OnSelectedSite(); }
            get { return _SelectedSite; }
        }

        private string _SearchCamName;
        public string SearchCamName
        {
            get { return _SearchCamName; }
            set { _SearchCamName = value; OnPropertyChanged("SearchCamName"); OnSearchCamName(value); }
        }

        private ObservableCollection<DeviceInfo> _AllDevs;
        public ObservableCollection<DeviceInfo> AllDevs
        {
            get { return _AllDevs ?? (_AllDevs = new ObservableCollection<DeviceInfo>()); }
            set { _AllDevs = value; OnPropertyChanged("AllDevs"); }
        }

        private DeviceInfo _SelectedDev;
        public DeviceInfo SelectedDev
        {
            set { _SelectedDev = value; OnPropertyChanged("SelectedDev"); }
            get { return _SelectedDev; }
        }

        public ObservableCollection<int> _ProcNums;
        public ObservableCollection<int> ProcNums
        {
            get { return _ProcNums ?? (_ProcNums = new ObservableCollection<int>()); }
        }
        private int _SelectedProcNum;
        public int SelectedProcNum
        {
            set { _SelectedProcNum = value; OnPropertyChanged("SelectedProcNum"); }
            get { return _SelectedProcNum; }
        }

        public ObservableCollection<int> _InitWaitSecs;
        public ObservableCollection<int> InitWaitSecs
        {
            get { return _InitWaitSecs ?? (_InitWaitSecs = new ObservableCollection<int>()); }
        }

        private int _SelectedInitWaitSec;
        public int SelectedInitWaitSec
        {
            set { _SelectedInitWaitSec = value; OnPropertyChanged("SelectedInitWaitSec"); }
            get { return _SelectedInitWaitSec; }
        }
        #endregion

        #region [ event ]
        private RelayCommand<SettingWin> _AddSiteCommand;
        public RelayCommand<SettingWin> AddSiteCommand
        {
            get { return _AddSiteCommand ?? (_AddSiteCommand = new RelayCommand<SettingWin>(OnAddSite)); }
        }

        private RelayCommand _DeleteSiteCommand;
        public RelayCommand DeleteSiteCommand
        {
            get { return _DeleteSiteCommand ?? (_DeleteSiteCommand = new RelayCommand(OnDelSite, CanDelSite)); }
        }

        private RelayCommand _SetRgnCommand;
        public RelayCommand SetRgnCommand
        {
            get { return _SetRgnCommand ?? (_SetRgnCommand = new RelayCommand(OnSetRgn)); }
        }

        private RelayCommand<SettingWin> _AddCamCommand;
        public RelayCommand<SettingWin> AddCamCommand
        {
            get { return _AddCamCommand ?? (_AddCamCommand = new RelayCommand<SettingWin>(OnAddCam)); }
        }

        private RelayCommand _DeleteCamCommand;
        public RelayCommand DeleteCamCommand
        {
            get { return _DeleteCamCommand ?? (_DeleteCamCommand = new RelayCommand(OnDelCam, CanDelCam)); }
        }

        private RelayCommand _ProcNumCommand;
        public RelayCommand ProcNumCommand
        {
            get { return _ProcNumCommand ?? (_ProcNumCommand = new RelayCommand(OnSetProcNum)); }
        }

        private RelayCommand _InitWaitSecCommand;
        public RelayCommand InitWaitSecCommand
        {
            get { return _InitWaitSecCommand ?? (_InitWaitSecCommand = new RelayCommand(OnSetInitWaitSec)); }
        }
        #endregion

        #region [ Envet Handler ]
        // 사이트 추가
        private void OnAddSite(SettingWin win)
        {
            SiteInfoWin Sitewin = new SiteInfoWin();
            Sitewin.Owner = win;
            if(Sitewin.ShowDialog() == true)
            {
                GlobalVariable.Instance().AddSiteInfo(Sitewin.Model.Site);
            }
        }

        private bool CanDelSite()
        {
            if (SelectedSite == null)
                return false;

            return true;
        }

        private void OnDelSite()
        {
            string strTmp = $"{SelectedSite.SiteName}를 삭제 하시겠습니까?";

            RadWindow.Confirm(new DialogParameters()
            {
                Content = strTmp,
                Closed = this.OnClosed
            });
        }
        private void OnClosed(object sender, WindowClosedEventArgs e)
        {
            var result = e.DialogResult;
            if (result == true)
            {
                // Delete
                GlobalVariable.Instance().DeleteSiteInfo(SelectedSite);
            }
        }

        // 영역 설정
        private void OnSetRgn()
        {
            SetRGNWin win = new SetRGNWin();
            win.Owner = MainView;
            win.Model.SelectedSite = SelectedSite;

            if(win.ShowDialog() == true) 
            {
                // Apply
            }
        }

        private void OnAddCam(SettingWin win)
        {
            DevInfoWin devWin = new DevInfoWin();
            devWin.Owner = win;

            if(devWin.ShowDialog() == true)
            {
                DeviceInfo dev = devWin.Model.DevInfo;
                dev.Site = SelectedSite;
                dev.SiteID = SelectedSite.SiteID;

                // Apply
                GlobalVariable.Instance().AddDevInfo(SelectedSite, dev);
            }
        }

        private void OnDelCam()
        {
            string strTmp = $"[{SelectedDev.DevName}]를 삭제 하시겠습니까?";

            RadWindow.Confirm(new DialogParameters()
            {
                Content = strTmp,
                Closed = this.OnDelDevClosed
            });
        }

        private void OnDelDevClosed(object sender, WindowClosedEventArgs e)
        {
            var result = e.DialogResult;
            if (result == true)
            {
                // Delete
                GlobalVariable.Instance().DelDevInfo(SelectedSite, SelectedDev);
            }
        }

        private bool CanDelCam()
        {
            if (SelectedDev == null)
                return false;

            return true;
        }

        private void OnSetProcNum()
        {
            if (SelectedSite == null)
                return;

            SelectedSite.DetectProcNum = SelectedProcNum;
            SelectedSite.SaveSiteExtinfo();
        }

        private void OnSetInitWaitSec()
        {
            if (SelectedSite == null)
                return;

            SelectedSite.DetectInitSleep = SelectedInitWaitSec * 1000;
            SelectedSite.SaveSiteExtinfo();
        }

        private void OnSearchSiteName(String filter)
        {
            if (MainView == null)
                return;

            MainView.radGridViewSite.FilterDescriptors.Clear();
            FilterDescriptor filter1 = new FilterDescriptor();
            filter1.Member = "Title";
            filter1.Operator = FilterOperator.Contains;
            filter1.Value = filter;
            MainView.radGridViewSite.FilterDescriptors.Add(filter1);
        }

        public void OnSearchCamName(String filter)
        {
            if (MainView == null)
                return;

            MainView.radGridViewCam.FilterDescriptors.Clear();
            FilterDescriptor filter1 = new FilterDescriptor();
            filter1.Member = "DevName";
            filter1.Operator = FilterOperator.Contains;
            filter1.Value = filter;
            MainView.radGridViewCam.FilterDescriptors.Add(filter1);
        }

        private void OnSelectedSite()
        {
            if (SelectedSite == null)
            {
                AllDevs = null;
                return;
            }

            AllDevs = SelectedSite.DeviceList;

            SelectedProcNum = SelectedSite.DetectProcNum;

            SelectedInitWaitSec = SelectedSite.DetectInitSleep / 1000;
        }
        #endregion
    }
    /// <summary>
    /// SettingWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class SettingWin : RadWindow
    {

        SettingWinModel Model = new SettingWinModel();

        public SettingWin()
        {
            InitializeComponent();

            Model.MainView = this;

            this.DataContext = Model;
        }
    }
}

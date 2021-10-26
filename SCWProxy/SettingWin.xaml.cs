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
using SCWProxy.Model;
using IctSkCommon;

namespace SCWProxy
{
    public class SettingWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(SettingWinModel));

        public SettingWinModel()
        {

        }

        #region [ Field ]
        public ObservableCollection<SiteInfo> Sites
        {
            get { return GlobalVariable.Instance.Sites; }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); }
            get { return _SelectedSite; }
        }

        #endregion

        #region [ Event ]

        private RelayCommand<RadWindow> _AddCommand;
        public RelayCommand<RadWindow> AddCommand
        {
            get { return _AddCommand ?? (_AddCommand = new RelayCommand<RadWindow>(OnAdd)); }
        }
        public void OnAdd(RadWindow win)
        {
            SiteInfoWin siteWin = new SiteInfoWin();
            siteWin.Owner = win;
            if(siteWin.ShowDialog() == true &&
                siteWin.Model.Site != null)
            {
                if(siteWin.Model.DevIP != "")
                {
                    DeviceInfo dev = new DeviceInfo();
                    dev.IP = siteWin.Model.DevIP;
                    
                    if(dev.IP == "192.168.219.18")
                    {
                        dev.Maker = "001";
                        dev.Model = "KETC";
                        dev.Port = 4470;
                        dev.DevType = "027";
                    }
                    else if(dev.IP == "192.168.219.19")
                    {
                        dev.Maker = "001";
                        dev.Model = "B1Image";
                        dev.Port = 100;
                        dev.DevType = "028";
                    }
                    else if(GlobalVariable.Instance.IsUseExtend)
                    {
                        dev.Maker = "001";
                        dev.Model = "KETC";
                        dev.Port = 4470;
                        dev.DevType = "027";
                    }
                    else
                    {
                        dev.Maker = "001";
                        dev.Model = "PASSNET";
                        dev.Port = 9300;
                        dev.DevType = "008";
                    }
                    dev.SiteID = siteWin.Model.SiteID;
                    dev.Site = siteWin.Model.Site;

                    siteWin.Model.Site.DeviceList.Add(dev);

                    siteWin.Model.Site.ConnectDev();
                }

                GlobalVariable.Instance.InsertSiteInfo(siteWin.Model.Site);
            }
        }

        private RelayCommand<RadWindow> _DeleteCommand;
        public RelayCommand<RadWindow> DeleteCommand
        {
            get { return _DeleteCommand ?? (_DeleteCommand = new RelayCommand<RadWindow>(OnDelete)); }
        }
        public void OnDelete(RadWindow win)
        {
            if(SelectedSite == null)
            {
                RadWindow.Alert("삭제할 사이트를 선택해 주세요");
                return;
            }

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
                GlobalVariable.Instance.DeleteSiteInfo(SelectedSite);
            }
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

            this.DataContext = Model;
        }
    }
}

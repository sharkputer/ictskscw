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
                Sites.Add(siteWin.Model.Site);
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
                Sites.Remove(SelectedSite);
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

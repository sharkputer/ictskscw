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
using log4net;
using SCWSvr.Model;
using System.Collections.ObjectModel;
using Telerik.Windows.Controls;

namespace SCWSvr
{
    public class SiteInfoWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(SiteInfoWinModel));

        public SiteInfoWinModel()
        {
            for(int i = 1; i < 4; i++)
            {
                CarLaneNums.Add(i);
            }
        }

        #region [ Field ]
        private SiteInfo _Site;
        public SiteInfo Site
        {
            set { _Site = value; OnPropertyChanged("Site"); }
            get { return _Site ?? (_Site = new SiteInfo()); }
        }
        /*
        public string SiteID
        {
            get { return Site.SiteID; }
        }

        public string SiteName
        {
            get { return Site.SiteName; }
        }
        */
        private ObservableCollection<int> _CarLaneNums;
        public ObservableCollection<int> CarLaneNums
        {
            set { _CarLaneNums = value; OnPropertyChanged("CarLaneNums"); }
            get { return _CarLaneNums ?? (_CarLaneNums = new ObservableCollection<int>()); }
        }
        /*
        public int SelectedCarLane
        {
            get { return Site.LaneCount; }
        }

        public string SiteDesc
        {
            get { return Site.SiteDesc; }
        }
        */
        #endregion

        #region [ Event ]
        private RelayCommand<SiteInfoWin> _OKCommand;
        public RelayCommand<SiteInfoWin> OKCommand
        {
            get { return _OKCommand ?? (_OKCommand = new RelayCommand<SiteInfoWin>(OnOK, CanOK)); }
        }
        private void OnOK(SiteInfoWin win)
        {
            Site.Title = "[" + Site.SiteID + "]" + Site.SiteName;
            win.DialogResult = true;
            win.Close();
        }

        private bool CanOK(SiteInfoWin win)
        {
            if (Site.SiteID == "")
                return false;

            if(Site.SiteName == "")
                return false;

            if (Site.LaneCount == 0)
                return false;

            return true;

        }
        #endregion
    }

    /// <summary>
    /// SiteInfoWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class SiteInfoWin : RadWindow
    {
        public SiteInfoWinModel Model = new SiteInfoWinModel();
        public SiteInfoWin()
        {
            InitializeComponent();

            this.DataContext = Model;
        }
    }
}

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
using SCWProxy.Model;
using IctSkCommon;

namespace SCWProxy
{

    public class SiteInfoWinModel : Notifier
    {
        private readonly ILog log = LogManager.GetLogger(typeof(SiteInfoWinModel));

        public SiteInfoWinModel()
        {

        }

        #region [ Field ]
        public SiteInfo Site { set; get; }

        private string _SiteID;
        public string SiteID
        {
            get { return _SiteID; }
            set { _SiteID = value; OnPropertyChanged("SiteID"); }
        }

        private string _SiteName;
        public string SiteName
        {
            get { return _SiteName; }
            set { _SiteName = value; OnPropertyChanged("SiteName"); }
        }

        private string _SiteDesc;
        public string SiteDesc
        {
            get { return _SiteDesc; }
            set { _SiteDesc = value; OnPropertyChanged("SiteDesc"); }
        }

        private string _DevIP;
        public string DevIP
        {
            get { return _DevIP; }
            set { _DevIP = value; OnPropertyChanged("DevIP"); }
        }
        #endregion

        #region [ Event ]
        private RelayCommand<SiteInfoWin> _OKCommand;
        public RelayCommand<SiteInfoWin> OKCommand
        {
            get { return _OKCommand ?? (_OKCommand = new RelayCommand<SiteInfoWin>(OnOK)); }
        }
        private void OnOK(SiteInfoWin win)
        {
            Site = new SiteInfo()
            {
                SiteName = this.SiteName,
                SiteID = this.SiteID,
                SiteDesc = this.SiteDesc,
                Title = "[" + SiteID + "]" + this.SiteName
            };
            
            win.DialogResult = true;
            win.Close();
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

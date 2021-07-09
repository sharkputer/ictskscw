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

        public SetRGNWinModel()
        {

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
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); }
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
            get { return _MakeDefaultCarLaneCommnad ?? (_MakeDefaultCarLaneCommnad = new RelayCommand(OnMakeDefaultCarLane)); }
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
        private void OnApply()
        {

        }

        private void OnMakeDefaultCarLane()
        {

        }

        private void OnConnectCamWeb()
        {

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
        public SetRGNWinModel Model = new SetRGNWinModel();

        public SetRGNWin()
        {
            InitializeComponent();

            this.DataContext = Model;
        }
    }
}

using IctSkCommon;
using IctSKSCWProxyStresstest.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Telerik.Windows.Controls;

namespace IctSKSCWProxyStresstest.ViewModel
{
    public class MainWindowViewModel : Notifier
    {

        #region [ Prop ]

        RadWindow OwnerWin = null;

        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return _Sites; }
            set
            {
                _Sites = value; OnPropertyChanged("Sites");

            }
        }

        int _UseThread = 0;
        public int UseThread
        {
            get { return _UseThread; }
            set { _UseThread = value; OnPropertyChanged("UseThread"); }
        }

        int _TotalThread = 0;
        public int TotalThread
        {
            get { return _TotalThread; }
            set { _TotalThread = value; OnPropertyChanged("TotalThread"); }
        }

        #endregion

        #region [ Evt ]

        #endregion

        #region [ Func ]

        void Init()
        {
            DispatcherTimer dt = new DispatcherTimer();
            dt.Interval = TimeSpan.FromSeconds(1);
            dt.Tick += Dt_Tick;
            dt.Start();
        }

        private void Dt_Tick(object sender, EventArgs e)
        {
            int worker_max = 0;
            int io_max = 0;
            int worker_avail = 0;
            int io_avail = 0;

            ThreadPool.GetMaxThreads(out worker_max, out io_max);
            ThreadPool.GetAvailableThreads(out worker_avail, out io_avail);

            UseThread = worker_max - worker_avail;
            TotalThread = worker_max;
        }

        #endregion

        public MainWindowViewModel(RadWindow owner)
        {
            OwnerWin = owner;

            Sites = GlobalVariable.Instance.Sites;

            Init();
        }

    }
}

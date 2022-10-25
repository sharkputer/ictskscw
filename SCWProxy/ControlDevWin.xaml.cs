using IctSkCommon;
using SCWProxy.Model;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// <summary>
    /// ControlDevWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class ControlDevWin : RadWindow
    {
        ControlDevWinViewModel VM = null;

        public ControlDevWin()
        {
            VM = new ControlDevWinViewModel(this);
            this.DataContext = VM;

            InitializeComponent();
        }
    }

    #region [ ControlDevState ]

    public enum ControlDevMode
    {
        None,
        SetTime,
        ReadVolume,
        WriteVolume,
        Reset
    }

    /*
     제어 상태 창 정보 클래스
         */

    public class ControlDevState : Notifier
    {
        #region [ Prop ]

        public SiteInfo Site { get; set; }

        private string _Msg = "";
        public string Msg
        {
            get { return _Msg; }
            set { _Msg = value; OnPropertyChanged("Msg"); }
        }

        public ControlDevMode CurrentMode { get; set; } = ControlDevMode.None;
        public int WriteVolumeValue { get; set; } = 0;
        public TimeSpan ControlWaitTime { get; set; } = TimeSpan.FromMinutes(5);
        public bool WaitContinue = false;

        #endregion

        #region [ Func ]

        public static ObservableCollection<ControlDevState> GetControlDevStates(ObservableCollection<SiteInfo> sites)
        {
            ObservableCollection<ControlDevState> Sites = new ObservableCollection<ControlDevState>();

            foreach (var site in sites)
            {
                ControlDevState cds = new ControlDevState
                {
                    Site = site
                };
                site.CurrentControlDevState = cds;

                Sites.Add(cds);
            }

            return Sites;
        }

        public void ControlSetTime()
        {
            Msg = "전송 대기 중";
            CurrentMode = ControlDevMode.SetTime;
            WaitControl();
        }

        public void ControlReadVolume()
        {
            Msg = "전송 대기 중";
            CurrentMode = ControlDevMode.ReadVolume;
            WaitControl();
        }

        public void ControlWriteVolume(int volume)
        {
            Msg = "전송 대기 중";
            CurrentMode = ControlDevMode.WriteVolume;
            WriteVolumeValue = volume;
            WaitControl();
        }

        public void ControlReset()
        {
            Msg = "전송 대기 중";
            CurrentMode = ControlDevMode.Reset;
            WaitControl();
        }

        public async Task WaitControl()
        {
            WaitContinue = true;
            double waitsec = ControlWaitTime.TotalSeconds;

            double i = 0;
            while (WaitContinue)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
                i++;

                if (i >= waitsec)
                    break;
            }

            if (CurrentMode == ControlDevMode.None)
                return;

            Msg = $"전송 타임 아웃 ({ControlWaitTime.TotalSeconds}초)";
            CurrentMode = ControlDevMode.None;
        }

        /// <summary>
        /// 제어 시도 상태일 경우 초기 상태로 변경
        /// </summary>
        public void ControlRelease()
        {
            Msg = "전송 초기화됨";
            CurrentMode = ControlDevMode.None;
            WaitContinue = false;
        }

        #endregion
    }

    #endregion

    public class ControlDevWinViewModel : Notifier
    {
        #region [ Prop ]

        RadWindow OwnerWin = null;

        public ObservableCollection<ControlDevState> Sites { get; set; }
        public ObservableCollection<ControlDevState> SelectedSites { get; set; } = new ObservableCollection<ControlDevState>();
        public int ReqCommandIndex { get; set; }

        

        #endregion

        #region [ Evt ]

        RelayCommand _SendCmd = null;
        public RelayCommand SendCmd
        {
            get { return _SendCmd ?? (_SendCmd = new RelayCommand(OnSend)); }
        }

        void OnSend()
        {
            switch(ReqCommandIndex)
            {
                // PassNet 장비 시간 설정
                case 0:
                    {
                        foreach (var site in SelectedSites)
                        {
                            site.ControlSetTime();
                        }
                        break;
                    }
                // Passnet 장비 볼륨 읽기
                case 1:
                    {
                        foreach (var site in SelectedSites)
                        {
                            site.ControlReadVolume();
                        }
                        break;
                    }
                // Passnet 장비 볼륨 설정
                case 2:
                    {
                        GetVolumeValueWin win = new GetVolumeValueWin();
                        win.Owner = OwnerWin;
                        win.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        win.ShowDialog();

                        if (win.DialogResult != true) 
                            return;

                        foreach (var site in SelectedSites)
                        {
                            site.ControlWriteVolume(win.VM.VolumeValue);
                        }
                        break;
                    }
                // Passnet 장비 리셋
                case 3:
                    {
                        foreach (var site in SelectedSites)
                        {
                            site.ControlReset();
                        }
                        break;
                    }
            }
        }

        RelayCommand _StateClearAllCmd = null;
        public RelayCommand StateClearAllCmd
        {
            get { return _StateClearAllCmd ?? (_StateClearAllCmd = new RelayCommand(OnStateClearAll)); }
        }

        void OnStateClearAll()
        {
            foreach (var site in Sites)
            {
                site.ControlRelease();
            }
        }

        RelayCommand _CloseCmd = null;
        public RelayCommand CloseCmd
        {
            get { return _CloseCmd ?? (_CloseCmd = new RelayCommand(OnClose)); }
        }

        void OnClose()
        {
            foreach (var site in Sites)
            {
                site.Site.CurrentControlDevState = null;
            }

            OwnerWin.Close();
        }

        #endregion

        public ControlDevWinViewModel(RadWindow owner)
        {
            OwnerWin = owner;
            Sites = ControlDevState.GetControlDevStates(GlobalVariable.Instance.Sites);
        }
    }

}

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

namespace SCWProxy
{
    /// <summary>
    /// GetVolumeValueWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class GetVolumeValueWin : RadWindow
    {
        public GetVolumevalueWinViewModel VM = null;

        public GetVolumeValueWin()
        {
            VM = new GetVolumevalueWinViewModel(this);
            this.DataContext = VM;

            InitializeComponent();
        }
    }

    public class GetVolumevalueWinViewModel : Notifier
    {
        #region [ Prop ]

        RadWindow OwnerWin = null;

        public int VolumeValue { get; set; } = 0;

        #endregion

        #region [ Evt ]

        RelayCommand _OKCmd = null;
        public RelayCommand OKCmd
        {
            get { return _OKCmd ?? (_OKCmd = new RelayCommand(OnOK)); }
        }

        void OnOK()
        {
            OwnerWin.DialogResult = true;
            OwnerWin.Close();
        }

        #endregion

        public GetVolumevalueWinViewModel(RadWindow owner)
        {
            OwnerWin = owner;
        }
    }
}

using SCWSvr.Model;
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

namespace SCWSvr
{
    /// <summary>
    /// VideoWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class VideoWin : RadWindow
    {
        public VideoWin()
        {
            InitializeComponent();
        }

        private DeviceInfo devInfo = null;

        public VideoWin(DeviceInfo dev)
            : this()
        {
            devInfo = dev;
        }

        private void VideoWin_Loaded(object sender, RoutedEventArgs e)
        {
            if (devInfo == null)
                return;

            Viewer.VideoModel.Connect(devInfo.IP, 554,
                devInfo.UserID, devInfo.UserPwd,
                $"{devInfo.DevName}", devInfo.Maker, true);
        }
    }
}

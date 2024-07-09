using SCWProxy.ViewModel;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Telerik.Windows.Controls;

namespace SCWProxy
{
    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : RadWindow
    {

        MainWindowVM Model = new MainWindowVM();
        DispatcherTimer CheckTimer = null;

        public MainWindow()
        {
            StyleManager.ApplicationTheme = new GreenTheme();

            InitPalette();
            InitFont();

            InitializeComponent();

            IconTemplate = this.Resources["WindowIconTemplate"] as DataTemplate;
            HeaderTemplate = this.Resources["WindowHeaderTemplate"] as DataTemplate;

            this.DataContext = Model;

            GlobalVariable.Instance.MainWin = this;

            CheckTimer = new DispatcherTimer();
            CheckTimer.Tick += CheckTimer_Tick;
            CheckTimer.Interval = TimeSpan.FromSeconds(1);
            CheckTimer.Start();
        }

        private void CheckTimer_Tick(object sender, EventArgs e)
        {
            CheckTimer.Stop();

            if (GlobalVariable.Instance.IsUseExtend && GlobalVariable.Instance.IsExtendManualModeActivate)
            {
                Model.TitleName = $"신호제어기 연동 모듈 (V{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Major}.{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Minor})";
            }
            else if (GlobalVariable.Instance.IsUseExtend && !GlobalVariable.Instance.IsExtendManualModeActivate)
            {
                Model.TitleName = $"신호제어기 연동 모듈 (v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Major}.{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.Minor})";
            }

            CheckTimer.Start();
        }

        private void InitFont()
        {

            GreenPalette.Palette.FontSizeXS = 10;
            GreenPalette.Palette.FontSizeS = 11;
            GreenPalette.Palette.FontSize = 12;
            GreenPalette.Palette.FontSizeL = 13;
            GreenPalette.Palette.FontSizeXL = 14;
        }

        private void InitPalette()
        {
            GreenPalette.Palette.AccentHighColor = (Color)ColorConverter.ConvertFromString("#FF4371A9");
            GreenPalette.Palette.AccentLowColor = (Color)ColorConverter.ConvertFromString("#FF00759E");
            GreenPalette.Palette.SemiAccentLowColor = (Color)ColorConverter.ConvertFromString("#FF3F7ECC");
            GreenPalette.Palette.MouseOverColor = (Color)ColorConverter.ConvertFromString("#FF1E79E7");

            GreenPalette.Palette.DisabledOpacity = 0.6;
            GreenPalette.Palette.ReadOnlyOpacity = 0.4;
        }

        private void MainWin_KeyDown(object sender, KeyEventArgs e)
        {
            if(e.Key == Key.F1)
            {
                Model.OnLocalHelper();
                e.Handled = true;
            }
        }
    }
}

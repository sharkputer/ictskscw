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
using Telerik.Windows.Controls;

namespace SCWProxy
{
    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : RadWindow
    {

        MainWindowVM Model = new MainWindowVM();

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

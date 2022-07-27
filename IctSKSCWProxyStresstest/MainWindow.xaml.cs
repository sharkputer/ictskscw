using IctSKSCWProxyStresstest.ViewModel;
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

namespace IctSKSCWProxyStresstest
{
    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : RadWindow
    {
        public MainWindowViewModel vm = null;

        public MainWindow()
        {
            InitPalette();

            InitializeComponent();

            vm = new MainWindowViewModel(this);
            this.DataContext = vm;
        }

        void InitPalette()
        {
            StyleManager.ApplicationTheme = new FluentTheme();

            FluentPalette.LoadPreset(FluentPalette.ColorVariation.Dark);
        }
    }
}

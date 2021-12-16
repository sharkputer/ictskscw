using IctSkCommon.Utils;
using log4net;
using log4net.Config;
using System;
using System.IO;
using System.Threading;
using System.Windows;
using Telerik.Windows.Controls;

namespace SCWSvr
{
    /// <summary>
    /// App.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class App : Application
    {
        Mutex _mutex = null;
        private static readonly ILog log = LogManager.GetLogger(typeof(App));

        protected override void OnStartup(StartupEventArgs e)
        {
            XmlConfigurator.Configure(new FileInfo("logConfig.xml"));

            string mutexName = "SCWSvr";
            bool isCreatedNew = false;

            log.Info("프로그램을 시작 합니다.");
            MainWindow main = null;

            try
            {
                _mutex = new Mutex(true, mutexName, out isCreatedNew);

                if (isCreatedNew)
                {
                    // 라이센스 기능 사용
                    //if(Security.License.IsCorrectMac("ictsk@4574"))
                    //{
                    //    GlobalVariable.Instance().Init();

                    //    main = new MainWindow();
                    //    main.Show();
                    //    base.OnStartup(e);
                    //}
                    //else
                    //{
                    //    RadWindow.Alert("라이센스 값이 올바르지 않습니다.");
                    //}


                    // 라이센스 기능 미사용
                    GlobalVariable.Instance().Init();

                    main = new MainWindow();
                    main.Show();
                    base.OnStartup(e);
                }
                else
                {
                    log.Error("이미 프로그램이 실행 중 입니다.");
                    RadWindow.Alert("이미 프로그램이 실행중 입니다.");

                    Application.Current.Shutdown();
                }
            }
            catch (Exception ex)
            {
                log.Error(ex);

                if (main != null)
                    main.CloseModel();

                Application.Current.Shutdown();
            }

            this.Dispatcher.UnhandledException += Dispatcher_UnhandledException;

        }

        private void Dispatcher_UnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            log.Fatal(e.Exception);
            e.Handled = true;
        }

      
    }
}

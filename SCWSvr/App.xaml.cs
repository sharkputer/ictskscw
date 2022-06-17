using IctSkCommon;
using IctSkCommon.Display;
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

            LogFile.WriteLog("프로그램을 시작 합니다.");
            MainWindow main = null;

            int minThreads = 0;
            try { minThreads = int.Parse(AppConfiguration.GetAppConfig("MinTaskCount") ?? "1000"); ThreadPool.SetMinThreads(minThreads, minThreads); }
            catch { ThreadPool.SetMinThreads(1000, 1000); }

            LocalizationManager.Manager = new TelerikLocalization.KR();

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
                    LogFile.WriteLog("이미 프로그램이 실행 중 입니다.");
                    RadWindow.Alert("이미 프로그램이 실행중 입니다.");

                    Application.Current.Shutdown();
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"< OnStartup Error >\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");

                if (main != null)
                    main.CloseModel();

                Application.Current.Shutdown();
            }

            this.Dispatcher.UnhandledException += Dispatcher_UnhandledException;

        }

        private void Dispatcher_UnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogFile.WriteLog($"< Dispatcher_UnhandledException Error >\n(Message)\n{e.Exception.Message}\n(StackTrace)\n{e.Exception.StackTrace}");
            e.Handled = true;
        }

      
    }
}

using IctSkCommon;
using IctSkCommon.Display;
using IctSkCommon.Utils;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Telerik.Windows.Controls;

namespace IctSKSCWProxyStresstest
{
    /// <summary>
    /// App.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class App : Application
    {
        System.Threading.Mutex _mutex = null;

        protected override void OnStartup(StartupEventArgs e)
        {

            string mutexName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
            bool isCreatedNew = false;

            LocalizationManager.Manager = new TelerikLocalization.KR();

            int minThreads = 0;
            try { minThreads = int.Parse(AppConfiguration.GetAppConfig("MinTaskCount") ?? "1000"); ThreadPool.SetMinThreads(minThreads, minThreads); }
            catch { ThreadPool.SetMinThreads(1000, 1000); }


            // 프로그램 암호화 필요
            try
            {
                _mutex = new Mutex(true, mutexName, out isCreatedNew);

                if (isCreatedNew)
                {


                    LogFile.WriteLog("프로그램 시작");
                    GlobalVariable.Instance.Init();
                    new MainWindow().Show();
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
                LogFile.WriteLog("OnStartup() 오류 : " + ex.Message);
                Environment.Exit(0);
                return;
            }

            this.Dispatcher.UnhandledException += Dispatcher_UnhandledException;

        }

        private void Dispatcher_UnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogFile.WriteLog("Dispatcher_UnhandledException() 오류 : " + e.Exception.Message);
            e.Handled = true;
        }
    }
}

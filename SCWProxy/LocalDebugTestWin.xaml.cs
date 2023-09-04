using IctSkCommon;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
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
using System.Windows.Threading;
using Telerik.Windows.Controls;

namespace SCWProxy
{
    public class ListBoxWriter : TextWriter
    {
        public TextWriter originalOut;
        ObservableCollection<string> WriterMsg = new ObservableCollection<string>();

        public ListBoxWriter(ObservableCollection<string> WriterMsg)
        {
            originalOut = Console.Out;
            this.WriterMsg = WriterMsg;
        }
        public override Encoding Encoding
        {
            get { return new System.Text.ASCIIEncoding(); }
        }
        public override void WriteLine(string message)
        {
            originalOut.WriteLine(message);

            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
                WriterMsg.Add($"[{timestamp}] >>> {message}");

            }));
        }
        public override void Write(string message)
        {
            originalOut.Write(message);
        }
    }

    public class LocalDebugTestWinViewModel : Notifier
    {
        #region [ Prop ]

        private ListBoxWriter ConsoleOut;
        private ObservableCollection<string> _WriterMsg = new ObservableCollection<string>();
        public ObservableCollection<string> WriterMsg
        {
            get { return _WriterMsg; }
        }

        private bool _Logging_IsShowSerialSend = true;
        public bool Logging_IsShowSerialSend
        {
            get { return _Logging_IsShowSerialSend; }
            set { _Logging_IsShowSerialSend = value; OnPropertyChanged("Logging_IsShowSerialSend"); GlobalVariable.Instance.Logging_IsShowSerialSend = value; }
        }

        private bool _Logging_IsShowSerialRecv = true;
        public bool Logging_IsShowSerialRecv
        {
            get { return _Logging_IsShowSerialRecv; }
            set { _Logging_IsShowSerialRecv = value; OnPropertyChanged("Logging_IsShowSerialRecv"); GlobalVariable.Instance.Logging_IsShowSerialRecv = value; }
        }

        private int _ManualSend_ExtendTime = 0;
        public int ManualSend_ExtendTime
        {
            get { return _ManualSend_ExtendTime; }
            set { _ManualSend_ExtendTime = value; OnPropertyChanged("ManualSend_ExtendTime"); GlobalVariable.Instance.ManualSend_ExtendTime = value; }
        }

        private bool _ManualSend_IsActivate = false;
        public bool ManualSend_IsActivate
        {
            get { return _ManualSend_IsActivate; }
            set { _ManualSend_IsActivate = value; OnPropertyChanged("ManualSend_IsActivate"); }
        }

        #endregion

        #region [ Evt ]

        private RelayCommand _Logging_ClearLogList = null;
        public RelayCommand Logging_ClearLogList
        {
            get { return _Logging_ClearLogList ?? (_Logging_ClearLogList = new RelayCommand(OnLogging_ClearLogList)); }
        }

        private void OnLogging_ClearLogList()
        {
            WriterMsg.Clear();
        }

        private RelayCommand _ManualSend_Activate = null;
        public RelayCommand ManualSend_Activate
        {
            get { return _ManualSend_Activate ?? (_ManualSend_Activate = new RelayCommand(OnManualSend_Activate)); }
        }

        private void OnManualSend_Activate()
        {
            GlobalVariable.Instance.ManualSend_IsActivate = true;
            ManualSend_IsActivate = true;
        }

        private RelayCommand _ManualSend_Deactivate = null;
        public RelayCommand ManualSend_Deactivate
        {
            get { return _ManualSend_Deactivate ?? (_ManualSend_Deactivate = new RelayCommand(OnManualSend_Deactivate)); }
        }

        private void OnManualSend_Deactivate()
        {
            GlobalVariable.Instance.ManualSend_IsActivate = false;
            ManualSend_IsActivate = false;
        }

        #endregion

        #region [ Func ]

        public void Init()
        {
            ConsoleOut = new ListBoxWriter(WriterMsg);
            Console.SetOut(ConsoleOut);
        }

        public void DeInit()
        {
            Console.SetOut(ConsoleOut.originalOut);
        }

        #endregion

        public LocalDebugTestWinViewModel()
        {
            Init();
        }
    }

    /// <summary>
    /// LocalDebugTestWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class LocalDebugTestWin : RadWindow
    {
        LocalDebugTestWinViewModel VM = null;

        public LocalDebugTestWin()
        {
            InitializeComponent();

            VM = new LocalDebugTestWinViewModel();
            this.DataContext = VM;
        }

        private void RadWindow_Closed(object sender, WindowClosedEventArgs e)
        {
            VM.DeInit();
        }
    }
}

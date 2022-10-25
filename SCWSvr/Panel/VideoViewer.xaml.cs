using IctSkCommon.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using IctSkCommon;
using log4net;
using Rtsp;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using SCWSvr.VideoLibs;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Net.NetworkInformation;
using SCWSvr.Model;
using SCWSvr.Utils;
using IctSkCommon.Utils;

namespace SCWSvr.Panel
{
    #region [ ScreenInfo class ] 
    static class ScreenInfo
    {
        public static readonly double DpiX;
        public static readonly double DpiY;

        static ScreenInfo()
        {
            const double defaultDpi = 96.0;

            PropertyInfo dpiXProperty =
                typeof(SystemParameters).GetProperty("DpiX", BindingFlags.NonPublic | BindingFlags.Static);
            PropertyInfo dpiYProperty =
                typeof(SystemParameters).GetProperty("Dpi", BindingFlags.NonPublic | BindingFlags.Static);

            DpiX = dpiXProperty != null ? (int)dpiXProperty.GetValue(null, null) : defaultDpi;
            DpiY = dpiYProperty != null ? (int)dpiYProperty.GetValue(null, null) : defaultDpi;
        }
    }
    #endregion [ ScreenInfo class ] 


    public class VideoViewerVM : Notifier
    {

        private readonly ILog log = LogManager.GetLogger(typeof(VideoViewer));

        #region [ Field ]

        VideoViewer ViewCtrl = null;

        public DateTime LastRecvTime { set; get; }

        public RelayCommand DisconnectCommand { set; get; }
        public RelayCommand ReconnectCommand { set; get; }
        public RelayCommand PingCommand { set; get; }
        public RelayCommand OpenWebCommand { set; get; }
        /**/
        private WriteableBitmap _logoBitmap;
        public DateTime Get_Time =  DateTime.Now;
        private WriteableBitmap _VideoImage;
        public WriteableBitmap VideoImage
        {
            set { _VideoImage = value; OnPropertyChanged("VideoImage"); }
            get { return _VideoImage; }
        }
        /**/
  
        private String _ConnectString;
        public String ConnectString
        {
            get { return _ConnectString; }
            set
            {
                _ConnectString = value;
                OnPropertyChanged("ConnectString");
            }
        }

        private string _cameraName;
        public string CameraName
        {
            get { return _cameraName; }
            set
            {
                _cameraName = value;
                OnPropertyChanged("CameraName");
            }
        }

        private string DevIP = "127.0.0.1";
        private int DevPort = 554;
        private string DevType = "002";
        private string DevUserID = "admin";
        private string DevUserPwd = "********";
        private string DevTitle = "";

        public DeviceInfo CameraInfo { set; get; }

        public bool IsEdit { set; get; }
        #endregion

        #region [ rtsp field ]
        public const int H264_CODEC = 27;
        public const int H265_CODEC = 173;

        public int VideoWidth = 0;
        public int VideoHeight = 0;
        public int VideoLineSize = 0;

        bool h264 = false;
        bool h265 = false;

        RTSPClient rtspClient = null;

        int nCodecID = 0;
        int IsSuccess = 0;

        bool Select_Flag = true;

        private object _decodeLock = new object();
        private IntPtr _dllClassPtr = IntPtr.Zero;
        public Byte[] pDecData = new Byte[3840 * 2160 * 3]; // Decode Buffer
        #endregion

        public VideoViewerVM(VideoViewer viewer)
        {
            ViewCtrl = viewer;

            CameraName = "No Video";
            ConnectString = "Disconnect";
        
            VideoImage = _logoBitmap;

            DisconnectCommand = new RelayCommand(OnDisconnect);
            PingCommand = new RelayCommand(OnPing);
            ReconnectCommand = new RelayCommand(OnReconnect);
            OpenWebCommand = new RelayCommand(OnOpenWeb);            
        }

        public static bool PingTest(string ip)
        {
            try
            {
                Ping pingsender = new Ping();
                PingReply reply = pingsender.Send(ip, 1000);
                if (reply.Status == IPStatus.Success)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public void Connect(DeviceInfo dev)
        {
            this.CameraInfo = dev;

            // Connect Camera
            Connect(dev.IP, 554, dev.UserID, dev.UserPwd, dev.DevName, dev.Maker, true);

            // Load Area Info
            ReloadAreaInfo();
        }

        public void Connect(String ip, int port, String id, String pwd, String Title, string companycd, bool IsMain = false)
        {
            Disconnect();

            ConnectString = "Connecting...";


            // TODO : 추후 이부분 변경 필요함
            DevIP = ip;
            DevPort = port;
            DevUserID = id;
            DevUserPwd = pwd;
            DevType = companycd;
            DevTitle = Title;
            string rtspUrl = "";
            rtspUrl = GlobalVariable.GetRtspUrl(ip, port, companycd, IsMain);

            if (!String.IsNullOrEmpty(rtspUrl))
            {
                if (rtspClient != null)
                    Disconnect();

                CameraName = Title;

                // Create a RTSP Client
                rtspClient = new RTSPClient();

                // The SPS/PPS comes from the SDP data
                // or it is the first SPS/PPS from the H264 video stream
                rtspClient.Received_SPS_PPS += (byte[] sps, byte[] pps) => {
                    h264 = true;
                    nCodecID = H264_CODEC;      // 27 -> H.264
                };

                rtspClient.Received_VPS_SPS_PPS += (byte[] vps, byte[] sps, byte[] pps) => {
                    h265 = true;
                    nCodecID = H265_CODEC;     // 173 -> H.265(HEVC)
                };


                // Video NALs. May also include the SPS and PPS in-band for H264
                rtspClient.Received_NALs += RtspClient_Received_NALs;

                // Video Close Event Handler
                rtspClient.Received_Close += RtspClient_Received_Close;

                // Connect to RTSP Server
                rtspClient.Connect(rtspUrl,
                    RTSPClient.RTP_TRANSPORT.TCP,
                    RTSPClient.MEDIA_REQUEST.VIDEO_ONLY,
                    id,
                    pwd);
            }
        }

        private void RtspClient_Received_Close()
        {
            Debug.WriteLine("Received Close !!!!");
            VideoWidth = 0;
            VideoHeight = 0;
            VideoLineSize = 0;

            h264 = false;
            h265 = false;

            nCodecID = 0;
            IsSuccess = 0;

            rtspClient.Received_NALs -= RtspClient_Received_NALs;
            rtspClient.Received_Close -= RtspClient_Received_Close;


            if (_dllClassPtr != IntPtr.Zero)
            {
                lock(_decodeLock)
                {
                    DecodeDll.DeleteInstance(ref _dllClassPtr);
                    _dllClassPtr = IntPtr.Zero;
                }
                
            }
        }

        private void RtspClient_Received_NALs(List<byte[]> nal_units)
        {
            if ((h264 || h265) && _dllClassPtr == IntPtr.Zero)
            {
                ConnectString = "Connected";

                // 연결 완료 -> 데이터 수신중...
                lock (_decodeLock)
                {
                    IsSuccess = DecodeDll.GetInstance(ref _dllClassPtr/*생성된 클래스의 주소*/, nCodecID);//dll의 클래스 인스턴스 생성
                }
            }

            if (_dllClassPtr != IntPtr.Zero && IsSuccess == 1)
            {
                foreach (byte[] nal_unit in nal_units)
                {
                    /**/
                    byte[] tmpBuf = new byte[nal_unit.Length + 4];
                    tmpBuf[0] = 0x00;
                    tmpBuf[1] = 0x00;
                    tmpBuf[2] = 0x00;
                    tmpBuf[3] = 0x01;
                    //tmpBuf[0] = 0x01;
                    Buffer.BlockCopy(nal_unit, 0, tmpBuf, 4, nal_unit.Length);

                    int nRet = 0;

                    try
                    {
                        lock (_decodeLock)
                        {
                            nRet = DecodeDll.DecodeH26x(ref _dllClassPtr, tmpBuf, tmpBuf.Length, pDecData,
                            ref VideoWidth, ref VideoHeight, ref VideoLineSize); //여기
                        }
                    }
                    catch (System.AccessViolationException acEx)
                    {
                        LogFile.WriteLog(acEx.Message);
                        return;
                    }
                    catch (Exception ex)
                    {
                        LogFile.WriteLog($"Decode Exception => {ex.Message}");
                        return;
                    }

                    if (nRet > 0)
                    {
                        if (VideoWidth == 0 || VideoHeight == 0 || VideoLineSize == 0)
                            return;

                        ViewCtrl.Dispatcher.Invoke(() =>
                        {
                            Get_Time = DateTime.Now;
                            if (VideoImage == null ||
                            VideoImage.Width != VideoWidth ||
                            VideoImage.Height != VideoHeight)
                            {
                                if (VideoWidth == 0 || VideoHeight == 0 || VideoLineSize == 0)
                                    return;

                                VideoImage = new WriteableBitmap(
                                    VideoWidth,
                                    VideoHeight,
                                    ScreenInfo.DpiX,
                                    ScreenInfo.DpiY,
                                    PixelFormats.Rgb24,
                                    null);
                            }
                            /**/
                            VideoImage.Lock();

                            DecodeDll.CopyMemory(VideoImage.BackBuffer, Marshal.UnsafeAddrOfPinnedArrayElement(pDecData, 0)
                                , VideoLineSize * VideoHeight);

                            VideoImage.AddDirtyRect(new Int32Rect(0, 0, VideoWidth, VideoHeight));

                            VideoImage.Unlock();
                            /**/
                        });
                    }
                }
            }
        }

        public void Disconnect()
        {
           LogFile.WriteLog("Camera Disconnect !!!!");

            if (rtspClient != null)
            {
                if (IsSuccess == 1)
                {
                    rtspClient.Stop();
                    rtspClient.Stop();
                }
                rtspClient.Stop();
                rtspClient.Stop();
            }
            CameraName = "No Video";
            ConnectString = "Disconnect";
            
            VideoImage = _logoBitmap;
        }


        public void ReloadAreaInfo()
        {
            if (CameraInfo == null)
                return;

            ViewCtrl.ZoneLayer.Children.Clear();

            foreach (AreaInfo area in CameraInfo.AreaList)
            {
                if (area.ZoneID == Model.ZoneInfo.LaneArea)
                {
                    List<Point> ptList = new List<Point>();
                    ptList.Add(new Point(area.Pt1.X, area.Pt1.Y));
                    ptList.Add(new Point(area.Pt2.X, area.Pt2.Y));
                    ptList.Add(new Point(area.Pt3.X, area.Pt3.Y));
                    ptList.Add(new Point(area.Pt4.X, area.Pt4.Y));

                    DrawUtil.AddPolygon(ViewCtrl.ZoneLayer, ptList, area.Width, area.Height, area.LaneID);
                }
                else if (area.ZoneID == Model.ZoneInfo.StopLine)
                {
                    DrawUtil.AddLine(ViewCtrl.ZoneLayer, new Point(area.Pt1.X, area.Pt1.Y),
                        new Point(area.Pt2.X, area.Pt2.Y));
                }
            }
        }


        #region [ Event Handler ]
        Rectangle SelectedMarker = null;
        Polygon SelectedPoly = null;
        Line SelectedLine = null;
        int SelectedPtIdx = 0;

        public void OnMouseLeftDown(MouseButtonEventArgs e)
        {
            if (IsEdit == false) return;

            Canvas canvas = ViewCtrl.ZoneLayer;
            Point pt = e.GetPosition(canvas);

            SelectedPoly = null;
            SelectedPtIdx = 0;
            SelectedLine = null;
            SelectedMarker = null;

            // Find Position
            foreach (Polygon polygon1 in canvas.Children.OfType<Polygon>())
            {
                int idx = 0;
                foreach(Point ppt in polygon1.Points)
                {
                    if(DrawUtil.PtInPt(ppt, pt))
                    {
                        SelectedPoly = polygon1;
                        SelectedPtIdx = idx;
                        break;
                    }
                    idx++;
                }
            }

            if(SelectedPoly == null)
            {
                foreach(Line line in canvas.Children.OfType<Line>())
                {
                    if (DrawUtil.PtInPt(new Point(line.X1, line.Y1), pt))
                    {
                        SelectedLine = line;
                        SelectedPtIdx = 0;
                    }

                    if (DrawUtil.PtInPt(new Point(line.X2, line.Y2), pt))
                    {
                        SelectedLine = line;
                        SelectedPtIdx = 1;
                    }
                }
            }

            // Find maker
            foreach (Rectangle rt in canvas.Children.OfType<Rectangle>())
            {
                double left = Canvas.GetLeft(rt);
                double top = Canvas.GetTop(rt);
                double right = left + rt.Width;
                double bottom = top + rt.Height;

                if(left <= pt.X && pt.X <= right)
                {
                    if (top <= pt.Y && pt.Y <= bottom)
                    {
                        SelectedMarker = rt;
                        break;
                    }
                }
            }
        }


        public void OnMouseLeftUp(MouseButtonEventArgs e)
        {
            if (IsEdit == false) return;

            SelectedMarker = null;
            SelectedPoly = null;
            SelectedLine = null;
            SelectedPtIdx = 0;
        }

        public void OnMouseMove(MouseEventArgs e)
        {
            if (IsEdit == false) return;

            if (SelectedMarker == null) return;

            if(e.LeftButton == MouseButtonState.Pressed)
            {
                Canvas canvas = ViewCtrl.ZoneLayer;
                Point pt = e.GetPosition(canvas);

                if(SelectedPoly != null)
                {
                    Canvas.SetLeft(SelectedMarker, pt.X - 3);
                    Canvas.SetTop(SelectedMarker, pt.Y - 3);

                    SelectedPoly.Points[SelectedPtIdx] = pt;
                }
                else if(SelectedLine != null)
                {
                    Canvas.SetLeft(SelectedMarker, pt.X - 3);
                    Canvas.SetTop(SelectedMarker, pt.Y - 3);

                    if (SelectedPtIdx == 0)
                    {
                        SelectedLine.X1 = pt.X;
                        SelectedLine.Y1 = pt.Y;
                    }
                    else if(SelectedPtIdx == 1)
                    {
                        SelectedLine.X2 = pt.X;
                        SelectedLine.Y2 = pt.Y;
                    }
                }
            }
        }
        #endregion

        #region [ Popup Menu ]
        public void OnPing()
        {
            ProcessStartInfo cmdProcess = new ProcessStartInfo();
            cmdProcess.CreateNoWindow = true;
            cmdProcess.FileName = "cmd";
            cmdProcess.Arguments = String.Format("/c ping.exe {0} -t", DevIP);

            Process pro = new Process();
            pro.StartInfo = cmdProcess;
            pro.Start();
        }

        public void OnOpenWeb()
        {
            System.Diagnostics.Process.Start("http://"+DevIP);
            
        }
        public void OnReconnect()
        {
            Disconnect();

            Thread.Sleep(1000);

            Connect(DevIP, DevPort, DevUserID, DevUserPwd, DevTitle, DevType);
        }

        public void OnDisconnect()
        {
            Disconnect();
        }

        public void Dispose()
        {
            Disconnect();
        }
        #endregion
    }

    /// <summary>
    /// VideoViewer.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class VideoViewer : UserControl
    {
        #region [ Field ]
        public VideoViewerVM VideoModel = null;
        SolidColorBrush highlightBrush;
        #endregion [ Field ]

        public VideoViewer()
        {
            VideoModel = new VideoViewerVM(this);
            InitializeComponent();
            this.DataContext = VideoModel;

            highlightBrush = new SolidColorBrush(Colors.Blue);//FindResource("HighLight") as SolidColorBrush;
        }

        public VideoViewer(int index)
            : this()
        {
            
        }

        #region [UI]


        #region [Grid Event]


        private void Grid_VideoViewer_MouseEnter(object sender, MouseEventArgs e)
        {
            
           
        }

        private void Grid_VideoViewer_MouseLeave(object sender, MouseEventArgs e)
        {
            
        }

        private void Grid_VideoViewer_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (VideoModel != null && e.LeftButton == MouseButtonState.Pressed)
                VideoModel.OnMouseLeftDown(e);
        }


        private void Grid_VideoViewer_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (VideoModel != null && e.LeftButton == MouseButtonState.Pressed)
                VideoModel.OnMouseLeftUp(e);
        }

        private void Grid_VideoViewer_MouseMove(object sender, MouseEventArgs e)
        {
            if (VideoModel != null)
                VideoModel.OnMouseMove(e);
        }
        #endregion


        public void Grid_Drop(object dragItem)
        {
            System.Diagnostics.Debug.WriteLine("Down== Drop !!!");
         
        }


        #endregion

        public void GetAreaInfo(DeviceInfo camInfo)
        {
            camInfo.AreaList.Clear();

            foreach(Polygon poly in ZoneLayer.Children.OfType<Polygon>())
            {
                AreaInfo area = new AreaInfo()
                {
                    Pt1 = new System.Drawing.Point((int)poly.Points[0].X, (int)poly.Points[0].Y),
                    Pt2 = new System.Drawing.Point((int)poly.Points[1].X, (int)poly.Points[1].Y),
                    Pt3 = new System.Drawing.Point((int)poly.Points[2].X, (int)poly.Points[2].Y),
                    Pt4 = new System.Drawing.Point((int)poly.Points[3].X, (int)poly.Points[3].Y),
                    Width = 640, // fixed
                    Height = 480,// fixed
                    ZoneID = Model.ZoneInfo.LaneArea,
                    LaneID = (int)poly.Tag
                };

                camInfo.AreaList.Add(area);
            }

            foreach (Line line in ZoneLayer.Children.OfType<Line>())
            {
                AreaInfo stopLine = new AreaInfo()
                {
                    Pt1 = new System.Drawing.Point((int)line.X1, (int)line.Y1),
                    Pt2 = new System.Drawing.Point((int)line.X2, (int)line.Y2),
                    Pt3 = new System.Drawing.Point((int)line.X1, (int)line.Y1),
                    Pt4 = new System.Drawing.Point((int)line.X2, (int)line.Y2),
                    Width = 640, // fixed
                    Height = 480,// fixed
                    ZoneID = Model.ZoneInfo.StopLine
                };

                camInfo.AreaList.Add(stopLine);

                break;
            }
        }
    }
}

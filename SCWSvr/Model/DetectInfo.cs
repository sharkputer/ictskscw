using SCWSvr.LPR;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SCWSvr.Model
{
    public class DetectInfo
    {
        // 차선 정보
        public int LaneID { set; get; }
        // 검출 차량 Boundary
        public Rectangle? CarBoundary { set; get; }

        // 변경 Flag
        public bool IsChange { set; get; }

        // 이벤트 저장 번호
        public UInt32 EventID { set; get; }

        // Image 
        public String LPRImageFilename { set; get; }
        public String BackImageFilename { set; get; }

        // LPR Info
        public LPRData LPRResult { set; get; }

        // Detect Time
        public DateTime DetectTime { set; get; }            // 사진 Capture
        public DateTime SignalTime { set; get; }            // 신호 들어온 시간
        public DateTime RecvAITime { set; get; }            // AI 응답 시간
        public DateTime LPRtime { set; get; }               // LPR 응답시간
        public DateTime SendLEDTime { set; get; }           // LED 전송 시간

        // LPR Event Handle
        public EventWaitHandle LPRWaitEvent = new EventWaitHandle(false, EventResetMode.AutoReset);

        //==============================================================================
        // [2020-10-13, By Pointor] - 검지선 침범 구분 Flag ( 모든 차량 저장을 위해서)
        //==============================================================================
        public bool IsIntrudeCar { set; get; }

        public DetectInfo()
        {
            Reset();
        }

        public void Reset()
        {
            EventID = 0;

            LPRImageFilename = "";
            BackImageFilename = "";
            CarBoundary = null;
            LPRResult = null;

            IsChange = false;
            IsIntrudeCar = false;
        }
    }
}

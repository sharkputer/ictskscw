using Newtonsoft.Json.Linq;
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

        // DB
        public bool IsUploadData { get; set; } = false;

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
            IsUploadData = false;
        }

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(LaneID)] = LaneID.ToString();
            json["CarBoundary_X"] = CarBoundary.Value.X.ToString();
            json["CarBoundary_Y"] = CarBoundary.Value.Y.ToString();
            json["CarBoundary_W"] = CarBoundary.Value.Width.ToString();
            json["carBoundary_H"] = CarBoundary.Value.Height.ToString();
            json[nameof(IsChange)] = IsChange.ToString();
            json[nameof(LPRResult)] = LPRResult.Serialize();
            json[nameof(DetectTime)] = DetectTime.ToString("yyyy-MM-dd HH:mm:ss:fff");
            json[nameof(SignalTime)] = SignalTime.ToString("yyyy-MM-dd HH:mm:ss:fff");
            json[nameof(RecvAITime)] = RecvAITime.ToString("yyyy-MM-dd HH:mm:ss:fff");
            json[nameof(LPRtime)] = LPRtime.ToString("yyyy-MM-dd HH:mm:ss:fff");
            json[nameof(SendLEDTime)] = SendLEDTime.ToString("yyyy-MM-dd HH:mm:ss:fff");
            json[nameof(IsIntrudeCar)] = IsIntrudeCar.ToString();

            return json;
        }

        public void Deserialize(JObject json)
        {
            LaneID = json[nameof(LaneID)].ToString().ToInt();
            int X = json["CarBoundary_X"].ToString().ToInt();
            int Y = json["CarBoundary_Y"].ToString().ToInt();
            int W = json["CarBoundary_W"].ToString().ToInt();
            int H = json["CarBoundary_H"].ToString().ToInt();
            CarBoundary = new Rectangle(X, Y, W, H);
            IsChange = bool.Parse(json[nameof(IsChange)].ToString());
            LPRResult = new LPRData();
            LPRResult.Deserialize(json[nameof(LPRResult)] as JObject);

            string DtFormat = "yyyy-MM-dd HH:mm:ss:fff";

            DetectTime = DateTime.ParseExact(json[nameof(DetectTime)].ToString(), DtFormat, null);
            SignalTime = DateTime.ParseExact(json[nameof(SignalTime)].ToString(), DtFormat, null);
            RecvAITime = DateTime.ParseExact(json[nameof(RecvAITime)].ToString(), DtFormat, null);
            LPRtime = DateTime.ParseExact(json[nameof(LPRtime)].ToString(), DtFormat, null);
            SendLEDTime = DateTime.ParseExact(json[nameof(SendLEDTime)].ToString(), DtFormat, null);
            IsIntrudeCar = bool.Parse(json[nameof(IsIntrudeCar)].ToString());

        }

        #endregion


    }
}

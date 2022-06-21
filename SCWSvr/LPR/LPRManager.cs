using IctSkCommon;
using IctSkCommon.Utils;
using log4net;
using Newtonsoft.Json.Linq;
using SCWSvr.Model;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telerik.Windows.Controls;

namespace SCWSvr.LPR
{
    public class LPRData
    {
        public Rectangle LPRRect { set; get; }
        public String LPRResult { set; get; }
        public String CarNum { set; get; }
        public String CarType { set; get; }
        public bool IsSuccess { set; get; }

        public double SpentTime { set; get; }

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json["LPRRect_X"] = LPRRect.X.ToString();
            json["LPRRect_Y"] = LPRRect.Y.ToString();
            json["LPRRect_W"] = LPRRect.Width.ToString();
            json["LPRRect_H"] = LPRRect.Height.ToString();
            json[nameof(LPRResult)] = LPRResult.ToString();
            json[nameof(CarNum)] = CarNum.ToString();
            json[nameof(CarType)] = CarType.ToString();
            json[nameof(IsSuccess)] = IsSuccess.ToString();
            json[nameof(SpentTime)] = SpentTime.ToString();

            return json;
        }

        public void Deserialize(JObject info)
        {
            int X = info["LPRRect_X"].ToString().ToInt();
            int Y = info["LPRRect_Y"].ToString().ToInt();
            int W = info["LPRRect_W"].ToString().ToInt();
            int H = info["LPRRect_H"].ToString().ToInt();

            LPRRect = new Rectangle(X, Y, W, H);
            LPRResult = info[nameof(LPRResult)].ToString();
            CarNum = info[nameof(CarNum)].ToString();
            CarType = info[nameof(CarType)].ToString();
            IsSuccess = bool.Parse(info[nameof(IsSuccess)].ToString());
            SpentTime = info[nameof(SpentTime)].ToString().ToDouble();
        }

        #endregion
    }

    public class LPRManager : IDisposable
    {
        private readonly ILog log = LogManager.GetLogger(typeof(LPRManager));

        public long m_nInitDLL = 0; // 1:Opened..
        object LPRLock = new object();

        Thread LPRThread = null;
        Queue<DetectInfo> LPRQ = new Queue<DetectInfo>();
        bool IsRunLPR = false;

        string LPRDefault { set; get; }

        public LPRManager()
        {
            if(InitLPR() > 0)
            {
                IsRunLPR = true;
                LPRThread = new Thread(OnLPRRun);
                LPRThread.Start();
            }


            LPRDefault = (AppConfiguration.GetAppConfig("LPRDefault") == null ? "XX가XXXX" : AppConfiguration.GetAppConfig("LPRDefault"));
        }

        public void OnLPRRun()
        {
            while(IsRunLPR)
            {
                if(LPRQ.Count() > 0)
                {
                    DetectInfo detect = null;
                    lock (LPRLock)
                    {
                        detect = LPRQ.Dequeue();
                    }

                    if(detect != null)
                    {
                        GetLPR(detect);
                    }
                }
                else
                {
                    Thread.Sleep(100);
                }
            }
        }


        public int InitLPR()
        {
            if (m_nInitDLL != 1)
            {
                int nOpenRes = ThreeModule32.SPT_EngineOpen32T();

                if (nOpenRes <= 0)
                {
                    if (nOpenRes == 0)
                    {
                        LogFile.WriteLog("번호판인식모듈 초기화 실패!\r\n\r\n동일한 증상이 반복될 경우, 모듈 공급자에게 문의하세요!!");
                        RadWindow.Alert("번호판인식모듈 초기화 실패!\r\n\r\n동일한 증상이 반복될 경우, 모듈 공급자에게 문의하세요!!");
                        return nOpenRes;
                    }

                    return nOpenRes;
                }

                m_nInitDLL = nOpenRes;
                return nOpenRes;
            }

            return -1;
        }

        public void DeinitLPR()
        {

            if (m_nInitDLL == 1)
                ThreeModule32.SPT_EngineClose32T();
        }

        public void AddLPRQueue(DetectInfo detect)
        {
            lock(LPRLock)
            {
                LPRQ.Enqueue(detect);
            }
        }

        unsafe public void GetLPR(DetectInfo detect)
        {
            //////////////////////////////////////////////////

            String strFilename = detect.LPRImageFilename;
            char[] pPath = strFilename.ToCharArray();
            char[] pNums = new char[500];
            int nL, nT, nR, nB;

            long nSTicks = DateTime.UtcNow.Ticks;

            int nRes = ThreeModule32.SPT_Engine32T_CS(pPath, 0, 0, 0, 0, 0, 0, 0, 0, pNums, &nL, &nT, &nR, &nB);

            double dSpent = (DateTime.UtcNow.Ticks - nSTicks) / 1000.0 / TimeSpan.TicksPerMillisecond;

            detect.LPRtime = DateTime.Now;

            if (nRes >= 0)
            {
                LPRData lpr = new LPRData();
                lpr.LPRRect = new Rectangle(nL, nT, (nR - nL), (nB - nT));
                lpr.LPRResult = GetResultString(nRes);
                lpr.IsSuccess = false;

                if (nRes != 0)
                {
                    lpr.CarNum = new string(pNums);
                    lpr.CarNum = lpr.CarNum.Replace("\0", "");
                    lpr.IsSuccess = true;
                }
                else
                {
                    // default car num
                    lpr.CarNum = LPRDefault;
                }
                lpr.CarType = GetCarType(lpr.CarNum);
                lpr.SpentTime = dSpent;

                detect.LPRResult = lpr;
            }

            detect.LPRWaitEvent.Set();
            return;
        }

        public String GetCarType(String lpr)
        {
            return "승용";
        }

        public string GetResultString(int nRes)
        {
            switch (nRes)
            {
                case 0: return "0.오류인식";
                case 1: return "1.성공!";     //(서울12 가1234)
                case 2: return "2.성공.OLD";  //(서울3 가1234)
                case 3: return "3.성공.2004"; //(12가 1234)
                case 4: return "4.성공.2005"; //(가로 1줄짜리 번호판, 현재 경찰차)
                case 5: return "5.성공.특장";   //(주황색 특장차 번호판)
                case 6: return "6.성공.2006"; //(가로 1줄짜리 번호판, 신번호판);
                case 7: return "7.성공.3자리";
            }

            return "인식실패";
        }

        public void Dispose()
        {
            IsRunLPR = false;

            DeinitLPR();
        }
    }
}

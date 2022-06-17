using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWSvr.Model
{
    public enum ZoneInfo
    {
        StopLine = 14,
        LaneArea = 15,
    };

    public class AreaInfo
    {
        public int DBIdx { set; get; }


        // Left-Top
        public Point Pt1 { set; get; }
        // Right-Top
        public Point Pt2 { set; get; }
        // Left-Bottom
        public Point Pt3 { set; get; }
        // Right-Bottom
        public Point Pt4 { set; get; }

        // Image Width
        public int Width { set; get; }
        // Image Height
        public int Height { set; get; }

        // 영역 정보
        public ZoneInfo ZoneID { set; get; }
        // 차선 정보
        public int LaneID { set; get; }

        public Squad ToSquad()
        {
            return new Squad()
            {
                ID = LaneID,
                LT = Pt1,
                RT = Pt2,
                RB = Pt3,
                LB = Pt4
            };
        }

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(DBIdx)] = DBIdx.ToString();
            json["Pt1_X"] = Pt1.X.ToString();
            json["Pt1_Y"] = Pt1.Y.ToString();
            json["Pt2_X"] = Pt2.X.ToString();
            json["Pt2_Y"] = Pt2.Y.ToString();
            json["Pt3_X"] = Pt3.X.ToString();
            json["Pt3_Y"] = Pt3.Y.ToString();
            json["Pt4_X"] = Pt4.X.ToString();
            json["Pt4_Y"] = Pt4.Y.ToString();
            json[nameof(Width)] = Width.ToString();
            json[nameof(Height)] = Height.ToString();
            json[nameof(ZoneID)] = ((int)ZoneID).ToString();
            json[nameof(LaneID)] = LaneID.ToString();

            return json;
        }

        public void Deserialize(JObject json)
        {
            DBIdx = json[nameof(DBIdx)].ToString().ToInt();

            int x = json["Pt1_X"].ToString().ToInt();
            int y = json["Pt1_Y"].ToString().ToInt();
            Pt1 = new Point(x, y);

            x = json["Pt2_X"].ToString().ToInt();
            y = json["Pt2_Y"].ToString().ToInt();
            Pt2 = new Point(x, y);

            x = json["Pt3_X"].ToString().ToInt();
            y = json["Pt3_Y"].ToString().ToInt();
            Pt3 = new Point(x, y);

            x = json["Pt4_X"].ToString().ToInt();
            y = json["Pt4_Y"].ToString().ToInt();
            Pt4 = new Point(x, y);

            Width = json[nameof(Width)].ToString().ToInt();
            Height = json[nameof(Height)].ToString().ToInt();

            ZoneID = (ZoneInfo)json[nameof(ZoneID)].ToString().ToInt();
            LaneID = json[nameof(LaneID)].ToString().ToInt();
        }

        #endregion
    }
}

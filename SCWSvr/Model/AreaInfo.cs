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
    }
}

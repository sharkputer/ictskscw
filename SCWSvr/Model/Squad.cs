using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SCWSvr.Model
{
    public class Squad
    {
        public int ID;
        public Point LT;
        public Point RT;
        public Point LB;
        public Point RB;

        public static Squad operator *(Squad s, Pair<double, double> factor)
        {
            Squad rtn = new Squad()
            {
                ID = s.ID,
                LT = new Point((int)((double)s.LT.X * factor.First), (int)((double)s.LT.Y * factor.Second)),
                RT = new Point((int)((double)s.RT.X * factor.First), (int)((double)s.RT.Y * factor.Second)),
                LB = new Point((int)((double)s.LB.X * factor.First), (int)((double)s.LB.Y * factor.Second)),
                RB = new Point((int)((double)s.RB.X * factor.First), (int)((double)s.RB.Y * factor.Second))
            };

            return rtn;
        }
    }
}

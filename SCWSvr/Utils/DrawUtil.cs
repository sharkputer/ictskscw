using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SCWSvr.Utils
{
    public class DrawUtil
    {
        public const int Gap = 5;

        public static void AddEllipse(Canvas canvas, Point pt)
        {
            Ellipse ellipse = new Ellipse();
            ellipse.Fill = Brushes.Red;
            ellipse.Stroke = Brushes.Red;
            Canvas.SetTop(ellipse, pt.Y - Gap);
            Canvas.SetLeft(ellipse, pt.X - Gap);
            ellipse.Width = (2 * Gap);
            ellipse.Height = (2 * Gap);

            canvas.Children.Add(ellipse);
        }

        public static void AddMarker(Canvas canvas, Point pt)
        {
            Rectangle rect = new Rectangle();
            rect.Fill = Brushes.Red;
            rect.Stroke = Brushes.Red;
            Canvas.SetTop(rect, pt.Y - Gap);
            Canvas.SetLeft(rect, pt.X - Gap);
            rect.Width = (2 * Gap);
            rect.Height = (2 * Gap);

            canvas.Children.Add(rect);
        }


        public static void AddLine(Canvas canvas, Point pt1, Point pt2)
        {
            Line line = new Line();
            line.Stroke = Brushes.Red;
            line.X1 = pt1.X;
            line.Y1 = pt1.Y;
            line.X2 = pt2.X;
            line.Y2 = pt2.Y;
            line.StrokeThickness = 2;

            canvas.Children.Add(line);

            AddMarker(canvas, new Point(line.X1, line.Y1));
            AddMarker(canvas, new Point(line.X2, line.Y2));
        }

        public static void AddPolygon(Canvas canvas, List<Point> ptList, int nWidth, int nHeight, int tag)
        {
            Polygon p = new Polygon();
            p.Stroke = Brushes.Red;
            p.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(75, 255, 20, 20));
            p.StrokeThickness = 1;
            p.HorizontalAlignment = HorizontalAlignment.Left;
            p.VerticalAlignment = VerticalAlignment.Center;
            //p.Points = rgn.RgnPtList;
            // 정규화 된 데이터를 사이즈에 맞게 추가 함
            p.Tag = tag;

            foreach (Point pt in ptList)
            {
                Point AddPt = new Point(pt.X, pt.Y);

                p.Points.Add(AddPt);

                AddMarker(canvas, AddPt);
            }

            canvas.Children.Add(p);
        }

        public static void RemoveLastLine(Canvas canvas)
        {
            for (int i = canvas.Children.Count - 1; i >= 0; i--)
            {
                UIElement el = canvas.Children[i];

                if (el is Line || el is Ellipse)
                {
                    canvas.Children.RemoveAt(i);
                }
            }
        }

        public static bool AreClose(Point a, Point b)
        {
            double distance = Math.Sqrt(Math.Pow(a.X - b.X, 4) + Math.Pow(a.Y - b.Y, 4));
            return distance <= 4.0;
        }

        public static bool PtInPt(Point a, Point b, int nGap = 5)
        {
            if(a.X - nGap < b.X && b.X < a.X + nGap)
            {
                if (a.Y - nGap < b.Y && b.Y < a.Y + nGap)
                    return true;
            }

            return false;
        }
    }
}

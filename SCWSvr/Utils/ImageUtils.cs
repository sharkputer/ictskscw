using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IctSkCommon.Utils;
using log4net;
using SCWSvr.Model;

namespace SCWSvr.Utils
{
    public class ImageUtils
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ImageUtils));

        public static void SaveJpeg(string path, Bitmap img, long quality)
        {
            // Encoder parameter for image quality
            EncoderParameter qualityParam = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);

            // Jpeg image codec
            ImageCodecInfo jpegCodec = GetEncoderInfo("image/jpeg");

            if (jpegCodec == null)
                return;

            EncoderParameters encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = qualityParam;

            img.Save(path, jpegCodec, encoderParams);
        }

        private static ImageCodecInfo GetEncoderInfo(string mimeType)
        {
            // Get image codecs for all image formats
            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageEncoders();

            // Find the correct image codec
            for (int i = 0; i < codecs.Length; i++)
                if (codecs[i].MimeType == mimeType)
                    return codecs[i];
            return null;
        }

        public static Image CropImage(Image img, Rectangle cropArea)
        {
            Bitmap bmpImage = new Bitmap(img);
            Bitmap bmpCrop = bmpImage.Clone(cropArea,
            bmpImage.PixelFormat);
            return (Image)(bmpCrop);
        }

        public static bool CropImageFile(string orgPath, string destPath, Rectangle cropArea)
        {
            try
            {
                Image img = Image.FromFile(orgPath);
                Image crop = CropImage(img, cropArea);
                crop.Save(destPath, ImageFormat.Jpeg);
            }
            catch(Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return false;
            }

            return true;
        }

        public static bool ScaleUpCropImageFile(string orgPath, string destPath, Rectangle cropArea)
        {
            try
            {
                Image img = Image.FromFile(orgPath);
                Image crop = CropImage(img, cropArea);
                Image resize = resizeImage(crop, new Size(crop.Width * 3 / 2, crop.Height * 3 / 2));
                resize.Save(destPath, ImageFormat.Jpeg);
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return false;
            }

            return true;
        }


        public static Image resizeImage(Image imgToResize, Size size)
        {
            int sourceWidth = imgToResize.Width;
            int sourceHeight = imgToResize.Height;

            float nPercent = 0;
            float nPercentW = 0;
            float nPercentH = 0;

            nPercentW = ((float)size.Width / (float)sourceWidth);
            nPercentH = ((float)size.Height / (float)sourceHeight);

            if (nPercentH < nPercentW)
                nPercent = nPercentH;
            else
                nPercent = nPercentW;

            int destWidth = (int)(sourceWidth * nPercent);
            int destHeight = (int)(sourceHeight * nPercent);

            Bitmap b = new Bitmap(destWidth, destHeight);
            Graphics g = Graphics.FromImage((Image)b);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            g.DrawImage(imgToResize, 0, 0, destWidth, destHeight);
            g.Dispose();

            return (Image)b;
        }

        public static void DrawAllRectImage(string orgFile, string destFile, 
            Dictionary<int, DetectInfo> DetectDic, Point linePt1, Point linePt2)
        {
            Image img = Image.FromFile(orgFile);
            using (var g = Graphics.FromImage(img))
            {
                foreach (KeyValuePair<int, DetectInfo> k in DetectDic)
                {
                    DetectInfo detectInfo = k.Value;

                    if (detectInfo.CarBoundary != null)
                    {
                        Pen DrawPen = new Pen(Color.Green, 2);

                        if (detectInfo.IsIntrudeCar)
                            DrawPen = new Pen(Color.Red, 2);

                        g.DrawRectangle(DrawPen, detectInfo.CarBoundary.Value);
                    }
                }

                Pen bluePen = new Pen(Color.Blue, 2);
                g.DrawLine(bluePen, linePt1, linePt2);
                
            }

            img.Save(destFile, ImageFormat.Jpeg);
        }

        public static void DrawImage(string orgFile, string destFile,
            DetectInfo detectInfo, Point linePt1, Point linePt2)
        {
            Image img = Image.FromFile(orgFile);
            using (var g = Graphics.FromImage(img))
            {
                if (detectInfo.CarBoundary != null)
                {
                    Pen DrawPen = new Pen(Color.Green, 2);

                    if (detectInfo.IsIntrudeCar)
                        DrawPen = new Pen(Color.Red, 2);

                    g.DrawRectangle(DrawPen, detectInfo.CarBoundary.Value);
                }

                Pen bluePen = new Pen(Color.Blue, 2);
                g.DrawLine(bluePen, linePt1, linePt2);
            }

            // 640 X 480으로  Resize
            Image resize = resizeImage(img, new Size(752, 480));
            resize.Save(destFile, ImageFormat.Jpeg);
        }
    }
}

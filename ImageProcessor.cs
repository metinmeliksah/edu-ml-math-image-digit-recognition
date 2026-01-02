using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace EduMLMathImageDigitRecognition
{
    /// <summary>
    /// Resim işleme sınıfı: resize, grayscale, normalize
    /// </summary>
    public class ImageProcessor
    {
        private const int TARGET_SIZE = 28;

        /// <summary>
        /// Resmi 28x28 boyutuna getirir, gri ton yapar ve normalize eder
        /// </summary>
        /// <param name="image">İşlenecek resim</param>
        /// <returns>784 boyutlu normalize edilmiş vektör (0-1 arası)</returns>
        public static double[] ProcessImage(Bitmap image)
        {
            // 1. Rakamı bul ve ortala (bounding box)
            Bitmap centered = CenterAndCrop(image);
            
            // 2. Resmi 28x28 boyutuna getir (padding ile)
            Bitmap resized = ResizeWithPadding(centered, TARGET_SIZE, TARGET_SIZE);
            centered?.Dispose();

            // 3. Gri ton yap
            Bitmap grayscale = ConvertToGrayscale(resized);
            resized?.Dispose();

            // 4. Binary threshold uygula (daha net)
            Bitmap thresholded = ApplyBinaryThreshold(grayscale);
            grayscale?.Dispose();

            // 5. Piksel değerlerini 0-1 arasına normalize et
            double[] vector = NormalizePixels(thresholded);

            // Memory temizliği
            thresholded?.Dispose();

            return vector;
        }

        /// <summary>
        /// Resmi belirtilen boyuta yeniden boyutlandırır
        /// </summary>
        private static Bitmap ResizeImage(Bitmap image, int width, int height)
        {
            Bitmap resized = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(resized))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, 0, 0, width, height);
            }
            return resized;
        }

        /// <summary>
        /// Resmi gri ton yapar
        /// </summary>
        private static Bitmap ConvertToGrayscale(Bitmap image)
        {
            Bitmap grayscale = new Bitmap(image.Width, image.Height);
            
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = image.GetPixel(x, y);
                    // Gri ton formülü: 0.299*R + 0.587*G + 0.114*B
                    int grayValue = (int)(0.299 * pixel.R + 0.587 * pixel.G + 0.114 * pixel.B);
                    grayscale.SetPixel(x, y, Color.FromArgb(grayValue, grayValue, grayValue));
                }
            }
            
            return grayscale;
        }

        /// <summary>
        /// Rakamı bul, ortala ve kırp (bounding box)
        /// </summary>
        private static Bitmap CenterAndCrop(Bitmap image)
        {
            // Siyah pikselleri bul (rakam)
            int minX = image.Width, minY = image.Height;
            int maxX = 0, maxY = 0;
            bool foundPixel = false;

            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = image.GetPixel(x, y);
                    // Siyah veya koyu gri (threshold: 200'den küçük)
                    if (pixel.R < 200)
                    {
                        foundPixel = true;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            // Eğer hiç piksel yoksa, orijinal resmi döndür
            if (!foundPixel)
                return new Bitmap(image);

            // Bounding box'a padding ekle (%20)
            int width = maxX - minX + 1;
            int height = maxY - minY + 1;
            int paddingX = (int)(width * 0.2);
            int paddingY = (int)(height * 0.2);

            minX = Math.Max(0, minX - paddingX);
            minY = Math.Max(0, minY - paddingY);
            maxX = Math.Min(image.Width - 1, maxX + paddingX);
            maxY = Math.Min(image.Height - 1, maxY + paddingY);

            width = maxX - minX + 1;
            height = maxY - minY + 1;

            // Kırp
            Bitmap cropped = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(cropped))
            {
                g.DrawImage(image, new Rectangle(0, 0, width, height),
                    new Rectangle(minX, minY, width, height), GraphicsUnit.Pixel);
            }

            return cropped;
        }

        /// <summary>
        /// Resmi belirtilen boyuta getirir (aspect ratio korunarak, padding ile)
        /// </summary>
        private static Bitmap ResizeWithPadding(Bitmap image, int targetWidth, int targetHeight)
        {
            Bitmap result = new Bitmap(targetWidth, targetHeight);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.Clear(Color.White); // Beyaz arka plan

                // Aspect ratio'yu koru
                double scaleX = (double)targetWidth / image.Width;
                double scaleY = (double)targetHeight / image.Height;
                double scale = Math.Min(scaleX, scaleY) * 0.9; // %90 scale (kenarlarda boşluk)

                int newWidth = (int)(image.Width * scale);
                int newHeight = (int)(image.Height * scale);
                int x = (targetWidth - newWidth) / 2;
                int y = (targetHeight - newHeight) / 2;

                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, x, y, newWidth, newHeight);
            }
            return result;
        }

        /// <summary>
        /// Binary threshold uygular (siyah/beyaz)
        /// </summary>
        private static Bitmap ApplyBinaryThreshold(Bitmap image)
        {
            Bitmap thresholded = new Bitmap(image.Width, image.Height);
            
            // Adaptive threshold: ortalama değerin altındakiler siyah
            int total = 0;
            int count = 0;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    int gray = image.GetPixel(x, y).R;
                    total += gray;
                    count++;
                }
            }
            int threshold = count > 0 ? total / count : 127;

            // Binary threshold
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    int gray = image.GetPixel(x, y).R;
                    // Threshold'un altındakiler siyah (0), üstündekiler beyaz (255)
                    int value = gray < threshold ? 0 : 255;
                    thresholded.SetPixel(x, y, Color.FromArgb(value, value, value));
                }
            }

            return thresholded;
        }

        /// <summary>
        /// Piksel değerlerini 0-1 arasına normalize eder (MNIST formatı: beyaz arka plan=0, siyah rakam=1)
        /// </summary>
        private static double[] NormalizePixels(Bitmap image)
        {
            int size = image.Width * image.Height; // 28 * 28 = 784
            double[] vector = new double[size];
            
            // MNIST formatı: beyaz arka plan = 0, siyah rakam = 1
            // Kullanıcının resmi muhtemelen beyaz arka plan üzerinde siyah rakam
            // Bu yüzden: (255 - grayValue) / 255 yaparak tersine çeviriyoruz
            
            int index = 0;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = image.GetPixel(x, y);
                    double grayValue = pixel.R; // Gri ton için R=G=B
                    
                    // MNIST formatına çevir: beyaz=0, siyah=1
                    // Beyaz arka plan (255) → 0, siyah rakam (0) → 1
                    double normalized = (255.0 - grayValue) / 255.0;
                    vector[index++] = normalized;
                }
            }
            
            return vector;
        }

        /// <summary>
        /// Resmi 28x28 boyutuna getirir (gösterim için)
        /// </summary>
        public static Bitmap ResizeForDisplay(Bitmap image, int displaySize = 280)
        {
            return ResizeImage(image, displaySize, displaySize);
        }
    }
}


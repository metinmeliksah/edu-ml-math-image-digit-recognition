using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EduMLMathImageDigitRecognition
{
    /// <summary>
    /// MNIST CSV formatındaki verileri yükler
    /// Format: label, pixel1, pixel2, ..., pixel784
    /// </summary>
    public class MnistDataLoader
    {
        /// <summary>
        /// CSV dosyasından eğitim verilerini yükler
        /// </summary>
        /// <param name="csvPath">CSV dosya yolu</param>
        /// <param name="maxSamples">Maksimum örnek sayısı (0 = hepsi)</param>
        /// <returns>Eğitim örnekleri listesi</returns>
        public static List<TrainingSample> LoadFromCsv(string csvPath, int maxSamples = 0)
        {
            List<TrainingSample> samples = new List<TrainingSample>();

            if (!File.Exists(csvPath))
            {
                throw new FileNotFoundException($"CSV dosyası bulunamadı: {csvPath}");
            }

            using (StreamReader reader = new StreamReader(csvPath))
            {
                string? firstLine = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(firstLine))
                {
                    throw new FormatException("CSV dosyası boş!");
                }

                // İlk satır header mı kontrol et
                string[] firstValues = firstLine.Split(',');
                bool hasHeader = firstValues.Length > 0 && !int.TryParse(firstValues[0].Trim(), out _);
                
                // Header varsa atla, yoksa ilk satırı kullan
                int lineCount = 0;
                string? line;
                
                if (!hasHeader)
                {
                    // Header yoksa ilk satırı işle
                    line = firstLine;
                }
                else
                {
                    // Header varsa sonraki satırdan başla
                    line = reader.ReadLine();
                }
                
                while (line != null)
                {
                    if (maxSamples > 0 && lineCount >= maxSamples)
                        break;

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    try
                    {
                        TrainingSample sample = ParseCsvLine(line);
                        if (sample != null)
                        {
                            samples.Add(sample);
                            lineCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        // Hatalı satırları atla
                        Console.WriteLine($"Satır parse edilemedi: {ex.Message}");
                    }
                    
                    // Sonraki satırı oku
                    line = reader.ReadLine();
                }
            }

            return samples;
        }

        /// <summary>
        /// CSV satırını parse eder
        /// </summary>
        private static TrainingSample ParseCsvLine(string line)
        {
            string[] values = line.Split(',');

            if (values.Length < 785) // label + 784 pixel
            {
                throw new FormatException($"Satır formatı hatalı: {values.Length} değer bulundu, 785 bekleniyor");
            }

            // İlk değer etiket (0-9)
            if (!int.TryParse(values[0].Trim(), out int label) || label < 0 || label > 9)
            {
                throw new FormatException($"Geçersiz etiket: {values[0]}");
            }

            // Kalan 784 değer piksel değerleri (0-255)
            double[] features = new double[784];
            for (int i = 0; i < 784; i++)
            {
                if (!int.TryParse(values[i + 1].Trim(), out int pixelValue))
                {
                    throw new FormatException($"Geçersiz piksel değeri: {values[i + 1]}");
                }
                
                // Normalize et: 0-255 -> 0-1
                features[i] = pixelValue / 255.0;
            }

            return new TrainingSample
            {
                Label = label,
                Features = features
            };
        }

        /// <summary>
        /// CSV dosyasının geçerli olup olmadığını kontrol eder
        /// </summary>
        public static bool ValidateCsvFile(string csvPath)
        {
            if (!File.Exists(csvPath))
                return false;

            try
            {
                using (StreamReader reader = new StreamReader(csvPath))
                {
                    string? firstLine = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(firstLine))
                        return false;

                    // İlk satır header olabilir (label, pixel1, ... gibi)
                    // Eğer ilk değer sayı değilse header'dır, ikinci satırı kontrol et
                    string[] values = firstLine.Split(',');
                    
                    // Header kontrolü: ilk değer sayı değilse header'dır
                    if (values.Length > 0 && !int.TryParse(values[0].Trim(), out _))
                    {
                        // Header varsa ikinci satırı oku
                        firstLine = reader.ReadLine();
                        if (string.IsNullOrWhiteSpace(firstLine))
                            return false;
                        values = firstLine.Split(',');
                    }

                    // En az 785 değer olmalı (label + 784 pixel)
                    // Biraz toleranslı olalım (780+ yeterli)
                    return values.Length >= 780;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}


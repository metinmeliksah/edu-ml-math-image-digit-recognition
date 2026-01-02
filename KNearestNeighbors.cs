using System;
using System.Collections.Generic;
using System.Linq;

namespace EduMLMathImageDigitRecognition
{
    /// <summary>
    /// k-Nearest Neighbors algoritması implementasyonu
    /// </summary>
    public class KNearestNeighbors
    {
        private List<TrainingSample> _trainingData;
        private int _k;

        public KNearestNeighbors(int k = 3)
        {
            _k = k;
            _trainingData = new List<TrainingSample>();
        }

        /// <summary>
        /// Eğitim verilerini yükler
        /// </summary>
        public void LoadTrainingData(List<TrainingSample> trainingData)
        {
            _trainingData = trainingData ?? new List<TrainingSample>();
        }

        /// <summary>
        /// Test vektörü için tahmin yapar
        /// </summary>
        /// <param name="testVector">784 boyutlu normalize edilmiş vektör</param>
        /// <returns>Tahmin edilen rakam (0-9)</returns>
        public int Predict(double[] testVector)
        {
            if (_trainingData.Count == 0)
                throw new InvalidOperationException("Eğitim verisi yüklenmemiş!");

            if (testVector.Length != 784)
                throw new ArgumentException("Vektör boyutu 784 olmalı!");

            // Tüm eğitim örnekleriyle mesafeyi hesapla
            List<DistanceResult> distances = new List<DistanceResult>();

            foreach (var sample in _trainingData)
            {
                double distance = CalculateEuclideanDistance(testVector, sample.Features);
                distances.Add(new DistanceResult
                {
                    Label = sample.Label,
                    Distance = distance
                });
            }

            // Mesafeye göre sırala ve en yakın k komşuyu al
            var nearestNeighbors = distances
                .OrderBy(d => d.Distance)
                .Take(_k)
                .ToList();

            // En çok görülen etiketi bul (majority voting)
            var labelCounts = nearestNeighbors
                .GroupBy(n => n.Label)
                .Select(g => new { Label = g.Key, Count = g.Count(), AvgDistance = g.Average(x => x.Distance) })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.AvgDistance) // Eşitlik durumunda mesafeye göre
                .ToList();

            if (labelCounts.Count == 0)
                throw new InvalidOperationException("Komşu bulunamadı!");

            // Debug: En yakın komşuları göster
            System.Diagnostics.Debug.WriteLine($"En yakın {_k} komşu:");
            foreach (var neighbor in nearestNeighbors.Take(5))
            {
                System.Diagnostics.Debug.WriteLine($"  Etiket: {neighbor.Label}, Mesafe: {neighbor.Distance:F4}");
            }
            System.Diagnostics.Debug.WriteLine($"Tahmin: {labelCounts[0].Label} (Oylar: {string.Join(", ", labelCounts.Select(l => $"{l.Label}:{l.Count}"))})");

            return labelCounts[0].Label;
        }

        /// <summary>
        /// Öklid mesafesi hesaplar: d = √(Σ(xi - yi)²)
        /// </summary>
        private double CalculateEuclideanDistance(double[] vector1, double[] vector2)
        {
            if (vector1.Length != vector2.Length)
                throw new ArgumentException("Vektör boyutları eşit olmalı!");

            double sumOfSquares = 0.0;
            for (int i = 0; i < vector1.Length; i++)
            {
                double diff = vector1[i] - vector2[i];
                sumOfSquares += diff * diff;
            }

            return Math.Sqrt(sumOfSquares);
        }

        /// <summary>
        /// Test vektörü için tahmin yapar (detaylı bilgi ile)
        /// </summary>
        public PredictionResult PredictWithDetails(double[] testVector)
        {
            if (_trainingData.Count == 0)
                throw new InvalidOperationException("Eğitim verisi yüklenmemiş!");

            if (testVector.Length != 784)
                throw new ArgumentException("Vektör boyutu 784 olmalı!");

            // Tüm eğitim örnekleriyle mesafeyi hesapla
            List<DistanceResult> distances = new List<DistanceResult>();

            foreach (var sample in _trainingData)
            {
                double distance = CalculateEuclideanDistance(testVector, sample.Features);
                distances.Add(new DistanceResult
                {
                    Label = sample.Label,
                    Distance = distance
                });
            }

            // Mesafeye göre sırala ve en yakın k komşuyu al
            var nearestNeighbors = distances
                .OrderBy(d => d.Distance)
                .Take(_k)
                .ToList();

            // Weighted voting: yakın komşulara daha fazla ağırlık ver
            // Mesafe ne kadar küçükse, oy ağırlığı o kadar büyük
            var weightedVotes = nearestNeighbors
                .GroupBy(n => n.Label)
                .Select(g => new 
                { 
                    Label = g.Key, 
                    Count = g.Count(),
                    WeightedScore = g.Sum(n => 1.0 / (1.0 + n.Distance)), // Mesafe tersine orantılı ağırlık
                    AvgDistance = g.Average(x => x.Distance),
                    MinDistance = g.Min(x => x.Distance)
                })
                .OrderByDescending(x => x.WeightedScore) // Önce weighted score'a göre
                .ThenBy(x => x.MinDistance) // Sonra en yakın mesafeye göre
                .ThenByDescending(x => x.Count) // Son olarak sayıya göre
                .ToList();

            if (weightedVotes.Count == 0)
                throw new InvalidOperationException("Komşu bulunamadı!");

            // Eğer 9 için özel durum: en yakın 3 komşudan 2'si 9 ise, 9'u seç
            var top3 = nearestNeighbors.Take(3).ToList();
            var ninesInTop3 = top3.Count(n => n.Label == 9);
            if (ninesInTop3 >= 2 && weightedVotes[0].Label != 9)
            {
                // 9'a özel: en yakın 3'te 2 tane 9 varsa, 9'u tercih et
                var nineVote = weightedVotes.FirstOrDefault(v => v.Label == 9);
                if (nineVote != null && nineVote.MinDistance < weightedVotes[0].MinDistance * 1.2)
                {
                    // 9'un mesafesi çok kötü değilse, 9'u seç
                    return new PredictionResult
                    {
                        Prediction = 9,
                        NearestNeighbors = nearestNeighbors,
                        LabelVotes = weightedVotes.Select(l => new { l.Label, l.Count, l.AvgDistance, l.WeightedScore }).ToList()
                    };
                }
            }

            return new PredictionResult
            {
                Prediction = weightedVotes[0].Label,
                NearestNeighbors = nearestNeighbors,
                LabelVotes = weightedVotes.Select(l => new { l.Label, l.Count, l.AvgDistance, l.WeightedScore }).ToList()
            };
        }

        /// <summary>
        /// K değerini değiştirir
        /// </summary>
        public void SetK(int k)
        {
            if (k < 1)
                throw new ArgumentException("K değeri 1'den küçük olamaz!");
            _k = k;
        }
    }

    /// <summary>
    /// Tahmin sonucu (detaylı bilgi ile)
    /// </summary>
    public class PredictionResult
    {
        public int Prediction { get; set; }
        public List<DistanceResult> NearestNeighbors { get; set; } = new List<DistanceResult>();
        public dynamic LabelVotes { get; set; } = new List<dynamic>();
    }

    /// <summary>
    /// Eğitim örneği: etiket ve özellik vektörü
    /// </summary>
    public class TrainingSample
    {
        public int Label { get; set; }
        public double[] Features { get; set; } = Array.Empty<double>(); // 784 boyutlu vektör
    }

    /// <summary>
    /// Mesafe sonucu (kNN için)
    /// </summary>
    public class DistanceResult
    {
        public int Label { get; set; }
        public double Distance { get; set; }
    }
}


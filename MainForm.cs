using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace EduMLMathImageDigitRecognition
{
    public partial class MainForm : Form
    {
        private Panel canvasPanel = null!;
        private Button buttonClear = null!;
        private Button buttonPredict = null!;
        private Label labelResult = null!;
        private Label labelStatus = null!;
        private KNearestNeighbors knn = null!;
        private Bitmap? canvasBitmap;
        private Graphics? canvasGraphics;
        private bool isDrawing = false;
        private Point lastPoint;
        private string mnistCsvPath = string.Empty;

        public MainForm()
        {
            InitializeComponent();
            InitializeKNN();
        }

        private void InitializeComponent()
        {
            this.Text = "Sayı Tanıma - kNN ile Rakam Tanıma (0-9)";
            this.Size = new Size(600, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // Çizim Canvas (Panel)
            canvasPanel = new Panel
            {
                Location = new Point(20, 20),
                Size = new Size(280, 280),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White,
                Cursor = Cursors.Cross
            };
            
            // Canvas için bitmap ve graphics oluştur
            canvasBitmap = new Bitmap(280, 280);
            canvasGraphics = Graphics.FromImage(canvasBitmap);
            canvasGraphics.Clear(Color.White);
            canvasGraphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            canvasGraphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            
            // Mouse event'leri
            canvasPanel.MouseDown += CanvasPanel_MouseDown;
            canvasPanel.MouseMove += CanvasPanel_MouseMove;
            canvasPanel.MouseUp += CanvasPanel_MouseUp;
            canvasPanel.Paint += CanvasPanel_Paint;

            // Butonlar
            buttonClear = new Button
            {
                Text = "Temizle",
                Location = new Point(320, 20),
                Size = new Size(200, 40),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            buttonClear.Click += ButtonClear_Click;

            buttonPredict = new Button
            {
                Text = "Tahmin Et",
                Location = new Point(320, 70),
                Size = new Size(200, 40),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            buttonPredict.Click += ButtonPredict_Click;

            // Sonuç Label
            labelResult = new Label
            {
                Text = "Sonuç: -",
                Location = new Point(320, 130),
                Size = new Size(200, 60),
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = Color.DarkBlue,
                TextAlign = ContentAlignment.MiddleCenter
            };

            // Durum Label
            labelStatus = new Label
            {
                Text = "Durum: Canvas üzerinde rakam çizin",
                Location = new Point(20, 310),
                Size = new Size(500, 30),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.Gray
            };

            // Kontrolleri ekle
            this.Controls.Add(canvasPanel);
            this.Controls.Add(buttonClear);
            this.Controls.Add(buttonPredict);
            this.Controls.Add(labelResult);
            this.Controls.Add(labelStatus);
        }

        private void InitializeKNN()
        {
            knn = new KNearestNeighbors(k: 3);

            // Proje kök dizinini bul (exe'nin 2-3 seviye üstü)
            string? projectRoot = GetProjectRootDirectory();
            
            // MNIST CSV dosyasını bul
            List<string> possiblePaths = new List<string>
            {
                "mnist_train.csv",
                "mnist_test.csv",
                Path.Combine(Application.StartupPath, "mnist_train.csv"),
                Path.Combine(Application.StartupPath, "mnist_test.csv")
            };

            // Proje kök dizinini de ekle
            if (!string.IsNullOrEmpty(projectRoot))
            {
                possiblePaths.Add(Path.Combine(projectRoot, "mnist_train.csv"));
                possiblePaths.Add(Path.Combine(projectRoot, "mnist_test.csv"));
                possiblePaths.Add(Path.Combine(projectRoot, "data", "mnist_train.csv"));
                possiblePaths.Add(Path.Combine(projectRoot, "data", "mnist_test.csv"));
            }

            // İKİ CSV DOSYASINI BUL VE BİRLEŞTİR
            List<string> foundCsvFiles = new List<string>();
            foreach (string path in possiblePaths)
            {
                if (File.Exists(path) && !foundCsvFiles.Contains(path))
                {
                    try
                    {
                        if (MnistDataLoader.ValidateCsvFile(path))
                        {
                            foundCsvFiles.Add(path);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Validate hatası - dosya formatı yanlış olabilir
                        System.Diagnostics.Debug.WriteLine($"Validate hatası ({path}): {ex.Message}");
                    }
                }
            }

            if (foundCsvFiles.Count > 0)
            {
                LoadTrainingData(foundCsvFiles);
            }
            else
            {
                // CSV bulunamazsa kullanıcıya sor
                string searchedPaths = string.Join("\n", possiblePaths.Take(6));
                MessageBox.Show(
                    "MNIST CSV dosyası bulunamadı!\n\n" +
                    $"Aranan konumlar:\n{searchedPaths}\n\n" +
                    "Lütfen 'mnist_train.csv' veya 'mnist_test.csv' dosyasını proje klasörüne ekleyin.\n\n" +
                    "Dosya formatı: label, pixel1, pixel2, ..., pixel784",
                    "Uyarı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }
        }

        /// <summary>
        /// Proje kök dizinini bulur (bin/Debug klasöründen 2-3 seviye yukarı)
        /// </summary>
        private string? GetProjectRootDirectory()
        {
            try
            {
                string currentDir = Application.StartupPath;
                
                // bin/Debug/net8.0-windows veya bin/Debug/net6.0-windows klasöründeyse
                // 3 seviye yukarı çık
                if (currentDir.Contains("bin"))
                {
                    DirectoryInfo? dir = new DirectoryInfo(currentDir);
                    for (int i = 0; i < 3; i++)
                    {
                        dir = dir?.Parent;
                        if (dir == null) break;
                    }
                    if (dir != null && File.Exists(Path.Combine(dir.FullName, "edu-ml-math-image-digit-recognition.csproj")))
                    {
                        return dir.FullName;
                    }
                }
                
                // Mevcut dizinde .csproj varsa bu kök dizindir
                if (File.Exists(Path.Combine(currentDir, "edu-ml-math-image-digit-recognition.csproj")))
                {
                    return currentDir;
                }
            }
            catch
            {
                // Hata durumunda null döndür
            }
            
            return null;
        }

        private void LoadTrainingData(List<string> csvFiles)
        {
            try
            {
                labelStatus.Text = "Durum: Eğitim verisi yükleniyor...";
                Application.DoEvents();

                // TÜM CSV DOSYALARINI BİRLEŞTİR
                List<TrainingSample> allTrainingData = new List<TrainingSample>();
                
                foreach (string csvPath in csvFiles)
                {
                    labelStatus.Text = $"Durum: {Path.GetFileName(csvPath)} yükleniyor...";
                    Application.DoEvents();
                    
                    var data = MnistDataLoader.LoadFromCsv(csvPath, maxSamples: 0);
                    allTrainingData.AddRange(data);
                }
                
                knn.LoadTrainingData(allTrainingData);
                
                // k değerini optimize et (9'u tanımak için biraz artır)
                // 70000 örnek için k=7 optimal (9 için daha iyi)
                knn.SetK(7);

                // Etiket dağılımını kontrol et
                var labelDistribution = allTrainingData
                    .GroupBy(t => t.Label)
                    .Select(g => new { Label = g.Key, Count = g.Count() })
                    .OrderBy(x => x.Label)
                    .ToList();
                
                string distributionInfo = string.Join(", ", labelDistribution.Select(x => $"{x.Label}:{x.Count}"));
                string filesInfo = string.Join(" + ", csvFiles.Select(f => Path.GetFileName(f)));
                labelStatus.Text = $"Durum: {allTrainingData.Count} örnek yüklendi ({filesInfo}) | {distributionInfo}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Eğitim verisi yüklenirken hata oluştu:\n{ex.Message}\n\n{ex.StackTrace}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                labelStatus.Text = "Durum: Eğitim verisi yüklenemedi!";
            }
        }

        // Canvas çizim event'leri
        private void CanvasPanel_MouseDown(object? sender, MouseEventArgs e)
        {
            isDrawing = true;
            lastPoint = e.Location;
        }

        private void CanvasPanel_MouseMove(object? sender, MouseEventArgs e)
        {
            if (isDrawing && canvasGraphics != null && canvasBitmap != null)
            {
                // Daha kalın fırça ile çiz (MNIST'e benzer)
                using (Pen pen = new Pen(Color.Black, 20))
                {
                    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                    canvasGraphics.DrawLine(pen, lastPoint, e.Location);
                }
                
                lastPoint = e.Location;
                canvasPanel.Invalidate(); // Yeniden çiz
            }
        }

        private void CanvasPanel_MouseUp(object? sender, MouseEventArgs e)
        {
            isDrawing = false;
        }

        private void CanvasPanel_Paint(object? sender, PaintEventArgs e)
        {
            if (canvasBitmap != null)
            {
                e.Graphics.DrawImage(canvasBitmap, 0, 0);
            }
        }

        private void ButtonClear_Click(object? sender, EventArgs e)
        {
            if (canvasGraphics != null && canvasBitmap != null)
            {
                canvasGraphics.Clear(Color.White);
                canvasPanel.Invalidate();
                labelResult.Text = "Sonuç: -";
                labelStatus.Text = "Durum: Canvas temizlendi. Rakam çizin.";
            }
        }

        private void ButtonPredict_Click(object? sender, EventArgs e)
        {
            if (canvasBitmap == null)
            {
                MessageBox.Show("Lütfen önce bir rakam çizin!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                labelStatus.Text = "Durum: Tahmin yapılıyor...";
                Application.DoEvents();

                // Canvas'taki bitmap'i kullan
                double[] testVector = ImageProcessor.ProcessImage(canvasBitmap);

                // Vektör istatistiklerini göster (debug için)
                double min = testVector.Min();
                double max = testVector.Max();
                double avg = testVector.Average();
                double nonZero = testVector.Count(v => v > 0.1);

                // kNN ile tahmin yap - detaylı bilgi al
                var predictionResult = knn.PredictWithDetails(testVector);
                int prediction = predictionResult.Prediction;

                // Sonucu göster
                labelResult.Text = $"Sonuç: {prediction}";
                labelResult.ForeColor = Color.DarkGreen;
                
                // Detaylı bilgi - en yakın komşular
                var topNeighbors = predictionResult.NearestNeighbors.Take(7).ToList();
                string neighborsInfo = string.Join(" ", topNeighbors.Select(n => $"{n.Label}({n.Distance:F1})"));
                
                // Oylama bilgisi
                var votes = predictionResult.NearestNeighbors
                    .GroupBy(n => n.Label)
                    .Select(g => new { Label = g.Key, Count = g.Count() })
                    .OrderByDescending(v => v.Count)
                    .Take(3)
                    .ToList();
                string votesInfo = string.Join(", ", votes.Select(v => $"{v.Label}:{v.Count}"));
                
                labelStatus.Text = $"Tahmin: {prediction} [{votesInfo}] | Mesafeler: {neighborsInfo}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Tahmin yapılırken hata oluştu:\n{ex.Message}\n\nDetay: {ex.StackTrace}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                labelStatus.Text = "Durum: Hata oluştu!";
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            canvasGraphics?.Dispose();
            canvasBitmap?.Dispose();
            base.OnFormClosing(e);
        }
    }
}


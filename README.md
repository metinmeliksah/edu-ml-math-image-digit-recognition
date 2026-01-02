# Sayı Tanıma - kNN ile Rakam Tanıma (0-9)

C# Windows Forms ile basit makine öğrenmesi projesi. Kullanıcı canvas üzerinde çizdiği rakamları (0-9) k-Nearest Neighbors (kNN) algoritması ile tanır.

## 🎯 Özellikler

- **k-Nearest Neighbors (kNN)** algoritması (weighted voting)
- **Canvas Çizim**: Mouse ile doğrudan rakam çizme
- **Gelişmiş Image Processing**: 
  - Otomatik bounding box ve ortalama
  - Binary threshold
  - Contrast enhancement
  - 28×28 resize ve normalizasyon
- **Matematik**: Öklid mesafesi, vektör işlemleri, weighted voting
- **Windows Forms** arayüzü
- **MNIST CSV** formatı desteği (train + test birleştirme)

## 📋 Gereksinimler

- .NET 8.0 veya üzeri
- Windows işletim sistemi
- MNIST CSV dosyaları (opsiyonel, eğitim için):
  - `mnist_train.csv`
  - `mnist_test.csv`

## 🚀 Kurulum

1. Projeyi klonlayın veya indirin
2. Terminal'de proje klasörüne gidin:
   ```bash
   cd edu-ml-math-image-digit-recognition
   ```
3. Projeyi derleyin:
   ```bash
   dotnet build
   ```
4. Çalıştırın:
   ```bash
   dotnet run
   ```

## 📊 MNIST Veri Seti

MNIST CSV dosyalarını proje klasörüne ekleyin:
- `mnist_train.csv` (60,000 örnek)
- `mnist_test.csv` (10,000 örnek)

**Format**: `label, pixel1, pixel2, ..., pixel784`

**Not**: Program otomatik olarak her iki dosyayı da bulur ve birleştirir. Toplam 70,000 örnek kullanılır.

## 🖼️ Kullanım

1. Program başladığında canvas üzerinde **mouse ile rakam çizin**
2. **"Tahmin Et"** butonuna tıklayın
3. Sonuç ekranda görüntülenecek
4. **"Temizle"** butonu ile canvas'ı temizleyip yeni rakam çizebilirsiniz

### Çizim İpuçları
- Kalın ve belirgin çizin (20px fırça)
- Rakamı canvas'ın ortasına yakın çizin
- Temiz ve okunabilir çizimler daha iyi sonuç verir

## 🧮 Matematiksel Temel

### Vektör Dönüşümü
- Çizim → 280×280 canvas
- Otomatik bounding box ve ortalama
- 28×28 resize → **784 boyutlu vektör**

### Öklid Mesafesi
```
d = √(Σ(xi - yi)²)
```

### kNN Algoritması (Weighted Voting)
1. Test vektörü ile tüm eğitim örnekleri arasındaki mesafeyi hesapla
2. En yakın k=7 komşuyu seç
3. **Weighted voting**: Mesafeye göre ağırlıklandırılmış oylama
   - Ağırlık formülü: `1 / (1 + distance)`
   - Yakın komşular daha fazla ağırlık alır
4. En yüksek weighted score'a sahip etiketi döndür

### 9 Rakamı için Özel Kural
- En yakın 3 komşudan 2'si 9 ise → 9'u seç
- 9 ve 6 karışıklığını azaltır

## 📁 Proje Yapısı

```
├── Program.cs                 # Ana giriş noktası
├── MainForm.cs               # Windows Forms arayüzü (canvas çizim)
├── ImageProcessor.cs          # Resim işleme (resize, grayscale, normalize, bounding box)
├── KNearestNeighbors.cs      # kNN algoritması (weighted voting)
├── MnistDataLoader.cs        # CSV veri yükleme (train + test birleştirme)
├── edu-ml-math-image-digit-recognition.csproj
├── edu-ml-math-image-digit-recognition.sln
└── README.md                 # Bu dosya
```

## 🔬 Algoritma Detayları

### Image Processing Pipeline
1. **Bounding Box**: Rakamı otomatik bul ve kırp
2. **Ortalama**: Rakamı canvas'ın ortasına hizala (padding ile)
3. **Resize**: 28×28 boyutuna getir (aspect ratio korunarak)
4. **Grayscale**: Gri ton dönüşümü
5. **Binary Threshold**: Adaptive threshold ile siyah/beyaz
6. **Normalizasyon**: 0-1 arasına normalize et (MNIST formatı)

### kNN Parametreleri
- **k = 7** (optimal değer, 70,000 örnek için)
- **Öklid mesafesi** kullanılır
- **Weighted voting** ile tahmin yapılır
- **9 için özel kural** uygulanır

### Performans
- Eğitim verisi: 70,000 örnek (train + test)
- Tahmin süresi: ~1-2 saniye (tüm veri seti ile mesafe hesaplama)
- Doğruluk: El yazısı kalitesine bağlı

## 🎓 Eğitim Amaçlı

Bu proje eğitim amaçlıdır ve şunları gösterir:
- Temel makine öğrenmesi (kNN)
- Vektör işlemleri ve mesafe hesaplama
- Image processing teknikleri
- Windows Forms ile GUI geliştirme
- MNIST veri seti kullanımı

## 📝 Lisans

Eğitim amaçlı proje.

## 🔧 Teknik Detaylar

- **Framework**: .NET 8.0
- **UI**: Windows Forms
- **Algoritma**: k-Nearest Neighbors
- **Mesafe Metrik**: Öklid mesafesi
- **Voting**: Weighted voting (mesafe tersine orantılı ağırlık)
- **Image Format**: 28×28 grayscale, 0-1 normalize

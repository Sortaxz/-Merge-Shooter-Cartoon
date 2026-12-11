# Merge Shooter Cartoon 🎮

Merge ve Tower Defense / Shooter mekaniklerini bir araya getiren Unity projesi.

## 📚 Dokümantasyon ve Geliştirme Kayıtları
* **Birleşik Ana Plan (Tek Yetkili Yürütme Kaynağı):** Yapılanlar, yapılmayanlar ve Faz 2–6 (`Adım 9–32`) sıralı iş listesi için [YOL_HARITASI_VE_BUYUME_PLANI.md](YOL_HARITASI_VE_BUYUME_PLANI.md) dosyasını inceleyebilirsiniz.
* **Yeni Özellik Tasarımları:** Çift katmanlı ekonomi, dinamik slotlar, yetenek kartları, rütbe, atölye/ordu, skin ve oto-yükseltme detayları için [YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md](YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md) dosyasını inceleyebilirsiniz.
* **Üretim ve yayın planı** — [Proje durumu, kampanya, ekonomi, iş listesi, QA ve ticari deneyler](Docs/Yayin-Plani/README.md)
* **Barikat ve 100 Seviye Planları:** [Barikat Planı](Docs/Merge_Shooter_Barikat_Plani.md) · [100 Seviye Tasarım Planı](LEVELS_100_DESIGN_PLAN.md)
* **Proje Durum ve Geliştirme Raporu:** Teknik denetim (`B01–B16`), kod doğrulama kayıtları ve oturum devir notları için [PROJE_DURUM_VE_GELISTIRME_RAPORU.md](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) dosyasını inceleyebilirsiniz.
* 🚀 **Geliştirme ve Hata Düzeltme Günlüğü:** Tüm güncellemeler, bug fix'ler ve mimari kararlar için [GELİŞTİRMELER.md](GELISTIRMELER.md) dosyasını inceleyebilirsiniz.
* ⚖️ **Oyun İçi Denge Sistemi (Balance):** Kule ve düşman seviye istatistikleri, matematiksel DPS/TTK formülleri ve ekonomi dengesi için [BALANCE_README.md](BALANCE_README.md) dosyasını inceleyebilirsiniz.

## 🏗️ Temel Mimari Yapı
* **[`GameManager`](Assets/Scripts/Game/GameManager.cs):** Oyun döngüsü, Singleton erişimi, grid slot yönetimi, kule ve düşman sıralı üretimleri ve genel olay akışını yönetir.
* **[`GameFactory`](Assets/Scripts/Game/GameFactory.cs) & [`IGameFactory`](Assets/Scripts/Game/IGameFactory.cs):** Kule ve düşman nesnelerinin prefab ve ScriptableObject verileriyle üretilmesini, nesnelerin türlerine göre ayrı listelerde tutulmasını ve sorgulanmasını sağlar.
* **[`GameplayData`](Assets/Scripts/Game/Data/GameplayData.cs):** Seviye ve bölüm bazlı kule ve düşman prefabları, veri şablonları (`TowerDataSO`, `EnemyDataSO`), dalga zamanlamaları ve pozisyon verilerini barındıran ScriptableObject.


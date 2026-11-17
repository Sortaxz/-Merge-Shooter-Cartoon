# Merge Shooter Cartoon 🎮

Merge ve Tower Defense / Shooter mekaniklerini bir araya getiren Unity projesi.

## 📚 Dokümantasyon ve Geliştirme Kayıtları
* **Üretim ve yayın planı** — [Proje durumu, kampanya, ekonomi, iş listesi, QA ve ticari deneyler](Docs/Yayin-Plani/README.md)
* **Proje Durum ve Geliştirme Raporu:** Yapılmış sistemler, eksikler, kodla doğrulanan bulgular, öncelikli yol haritası ve kabul testleri için [PROJE_DURUM_VE_GELISTIRME_RAPORU.md](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) dosyasını inceleyebilirsiniz.
* 🚀 **Geliştirme ve Hata Düzeltme Günlüğü:** Tüm güncellemeler, bug fix'ler ve mimari kararlar için [GELİŞTİRMELER.md](GELISTIRMELER.md) dosyasını inceleyebilirsiniz.
* ⚖️ **Oyun İçi Denge Sistemi (Balance):** Kule ve düşman seviye istatistikleri, matematiksel DPS/TTK formülleri ve ekonomi dengesi için [BALANCE_README.md](BALANCE_README.md) dosyasını inceleyebilirsiniz.

## 🏗️ Temel Mimari Yapı
* **[`GameManager`](Assets/Scripts/Game/GameManager.cs):** Oyun döngüsü, Singleton erişimi, grid slot yönetimi, kule ve düşman sıralı üretimleri ve genel olay akışını yönetir.
* **[`GameFactory`](Assets/Scripts/Game/GameFactory.cs) & [`IGameFactory`](Assets/Scripts/Game/IGameFactory.cs):** Kule ve düşman nesnelerinin prefab ve ScriptableObject verileriyle üretilmesini, nesnelerin türlerine göre ayrı listelerde tutulmasını ve sorgulanmasını sağlar.
* **[`GameplayData`](Assets/Scripts/Game/Data/GameplayData.cs):** Seviye ve bölüm bazlı kule ve düşman prefabları, veri şablonları (`TowerDataSO`, `EnemyDataSO`), dalga zamanlamaları ve pozisyon verilerini barındıran ScriptableObject.


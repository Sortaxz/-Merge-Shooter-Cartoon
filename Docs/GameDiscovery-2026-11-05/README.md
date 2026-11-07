# Merge Shooter Cartoon — keşif ve geliştirme dosyası
5 Kasım 2026 · Yalnızca analiz ve tasarım · Uygulama yapılmadı

## Okuma sırası
1. [GAME ANALYSIS](01_GAME_ANALYSIS.md)
2. [FEATURE DISCOVERY](02_FEATURE_DISCOVERY.md)
3. [FEATURE PRIORITY MATRIX](03_FEATURE_PRIORITY_MATRIX.md)
4. [GAMEPLAY EXPANSION PLAN](04_GAMEPLAY_EXPANSION_PLAN.md)
5. [DETAILED FEATURE DOCUMENTATION](05_DETAILED_FEATURE_DOCUMENTATION.md)
6. [SYSTEM INTEGRATION PLAN](06_SYSTEM_INTEGRATION_PLAN.md)
7. [GAME BALANCING PLAN](07_GAME_BALANCING_PLAN.md)
8. [DEVELOPMENT ROADMAP](08_DEVELOPMENT_ROADMAP.md)
9. [QA TEST PLAN](09_QA_TEST_PLAN.md)
10. [FUTURE EXPANSION IDEAS](10_FUTURE_EXPANSION_IDEAS.md)

## Belge sözleşmesi
**Mevcut:** disk üzerindeki kaynakta doğrulandı. **Plan:** önceki doküman/JSON'da var, çalışan mekanik olarak doğrulanmadı. **Öneri:** yeni tasarım. **Belirsiz:** çalıştırma veya cihaz testi gerekiyor. Yeni dosya adları hedef mimaridir; bugün mevcut oldukları iddia edilmez.

On iki özellik önerildi; ilk yatırım NEW-FEATURE-001–003 paketidir. Ayrıntı belgesindeki kurallar uygulama sözleşmesidir. Süreler bağımlılıklar hazırken bir deneyimli Unity geliştiricisi, gerektiğinde kısmi sanat ve QA desteği içindir. Bir kişi-gün 6 odaklı saattir. Tahminler görsel/ses entegrasyonu ve özellik QA'sını içerir; yayın ve mağaza süreçlerini içermez. Ölçülmüş süre ya da garanti değildir.

Kod, sahne YAML'i, veri varlıkları, prefab envanteri, paketler ve proje dokümanları incelendi. Unity Play Mode, cihaz, Firebase hesabı veya oyuncu testi çalıştırılmadı. Oynanış hissi, kare hızı ve tüm seviyelerin kazanılabilirliği doğrulanmış değildir. Pazar araştırması yapılmadı; öneriler projedeki kanıtlara dayanır.

Kaynak dosyaları değiştirilmedi. Bu klasördeki `source-fingerprints.json` belge üretimi öncesi oyun dosyalarının SHA-256 envanteridir. Projede önceden bulunan kullanıcı değişiklikleri korunmuştur.

## Bu keşfin doğrulaması
On numaralı belge, 12 benzersiz özellik ID'si, belge bağlantıları ve süre toplamı kontrol edildi. Özellik emeği 94–146, ortak son QA ile 102–158 kişi-gün. Assets/Packages/ProjectSettings altındaki 1521 dosyanın başlangıç ve bitiş SHA-256 değerleri aynı; oyun dosyaları değiştirilmedi. Bu doğrulama oyun testlerinin yerine geçmez; QA vakaları Not Run durumundadır.

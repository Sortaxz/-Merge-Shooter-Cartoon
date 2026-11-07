# FEATURE DISCOVERY

Tasarım ilkesi: Daha güçlü kule üretmek ile daha çok hattı savunmak arasındaki gerilimi derinleştir. Oturuma açık hedef, okunur bilgi, farklı karşı hamle ve tekrar deneme nedeni ekle. Aşağıdaki 12 özellik bu keşfin uygulamaya aday bütün önerileridir; [ayrıntı belgesindeki](05_DETAILED_FEATURE_DOCUMENTATION.md) kurallar, dosyalar, veri sözleşmeleri ve kabul testleriyle birlikte okunur.

## 1. Oyuna mutlaka eklenmesi önerilen özellikler

| ID | Özellik ve yeni katkısı | Somut oyuncu deneyimi |
|---|---|---|
| NEW-FEATURE-001 | Hazırlık–savunma–sonuç ve kampanya. Mevcut veri seçimini oynanabilir tam döngüye bağlar. | “Neyi koruyorum, ne zaman kazandım, sırada ne var?” soruları açık yanıtlanır. |
| NEW-FEATURE-002 | Koridor istihbaratı. Gerçek üretim programından önizleme ve boş hat uyarısı. | Oyuncu yaklaşan baskıyı okuyup kuleyi bilinçli taşır. |
| NEW-FEATURE-003 | Güvenli merge, önizleme ve ilk hamle rehberi. Merge mevcut; işlem güvenliği ve sonuç görünürlüğü yeni. | Üst tier ve boşalacak hat görülür, geçersiz işlem kule kaybettirmez. |

## 2. Oyunun kalitesini ciddi biçimde artıracak özellikler

| ID | Özellik ve yeni katkısı | Somut oyuncu deneyimi |
|---|---|---|
| NEW-FEATURE-004 | Savaş ikmali ve ücretli upgrade. Mevcut ödül alanları ve stat API'sine gerçek işlem ekonomisi. | Düşman öldürmek saha kararına dönüşür; başarı kalıcı ama güç vermeyen Altın kazandırır. |
| NEW-FEATURE-005 | Sürekli/Salvo ateş disiplini. Şarjör ve reload yeniden önerilmiyor; zamanlama seçimi ekleniyor. | Hızlı akın ve ağır hedef için farklı ateş planı yapılır. |
| NEW-FEATURE-006 | Kalkan eskortu. Sayısal tier'ların üzerine gerçek grup koruması. | Önce hangi düşmanın öldürülmesi gerektiği önem kazanır. |

## 3. Oyunu farklılaştıracak özgün özellikler

| ID | Özellik ve yeni katkısı | Somut oyuncu deneyimi |
|---|---|---|
| NEW-FEATURE-007 | Gezici Batarya/Mevzi doktrin seçimi. Koşuya özel iki yan oyun tarzı. | Aynı kule setiyle hareketli veya sabit savunma denenir. |
| NEW-FEATURE-008 | Enkaz rölesi. Mevcut slot imhasına bir defalık, bedelli geri dönüş. | İki yedek kuleyi feda edip kaybedilen hattı son anda geri almak. |

## 4. Uzun vadede geliştirilebilecek özellikler

| ID | Özellik ve yeni katkısı | Somut oyuncu deneyimi |
|---|---|---|
| NEW-FEATURE-009 | Koridor döven boss. Mevcut boss adlarının ötesinde haber verilen saldırı ve zayıflık penceresi. | Kuleyi çek, darbeyi boşa çıkar, salvola karşılık ver. |
| NEW-FEATURE-010 | Savunma arşivi, ustalık ve kozmetik hedefler. Veri modelleri yerine çalışan koleksiyon/başarı akışı. | Düşman kuralını öğrenmek, farklı kısıtla eski seviyeyi çözmek, görünüm kazanmak. |
| NEW-FEATURE-011 | Sabit tohumlu üç duraklı sefer. Mevcut içerikten sürümlü rota ve yerel karşılaştırma. | Aynı koşul kodunu arkadaşa verip farklı savunma çözümlerini karşılaştırmak. |

## 5. İsteğe bağlı ve deneysel özellikler

| ID | Özellik ve yeni katkısı | Somut oyuncu deneyimi |
|---|---|---|
| NEW-FEATURE-012 | Merge kondansatörü ve miras atışı. Merge sırasında kaynak hatta kısa hücum izi. | Altı isabeti merge zamanlamasına dönüştürüp iki hattı anlık senkronize etmek. |

## Değerlendirilip kapsam dışına alınanlar

- Co-op/PvP: gameplay ağ otoritesi ve oturum altyapısı doğrulanmadı; mevcut görevin teknik maliyetini gereksiz büyütür.
- Açık dünya, gizli mağaralar, NPC ilişkileri, uzun diyalog zincirleri: mevcut oyun alanı ve oyuncu eylemleriyle desteklenmiyor.
- Crafting, ticaret, malzeme envanteri ve ek para birimleri: aynı yükseltme kararına çok fazla dolaylı menü ekler.
- Dinamik hava/gün-gece: okunur lane ve beam kurallarına somut fayda şu aşamada zayıf; dekoratif içerik için sistem maliyeti yüksek.
- Günlük/haftalık zorunluluk, enerji, rastgele kasa: kısa oturum motivasyonu için gerekli değil; ana döngü henüz tamamlanmamış.
- Yeni 100 seviye veya temel slow/merge/reload: projede zaten plan/veri/uygulama karşılığı var; yeni keşif olarak sunulmadı.

Bunlar uygulama önerisi değildir; ayrıntı verilmemesinin nedeni bilinçli elemedir. Gelecek değerlendirmesi de bu 12 özelliğin genişletilmesine bağlıdır.

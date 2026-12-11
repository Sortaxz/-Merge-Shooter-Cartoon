# Merge Shooter Cartoon Oyun Tasarımı ve Uygulama Planı

> **Birleşik Ana Plan Bağlantısı (8 Aralık 2026):** Bu dokümandaki `K01–K03` ve `İ01–İ03` çekirdek kuralları (hazırlık/savaş akışı, koridor kaybı `AllLanesLost`, sürükleme sırasında ateş kesilmesi, sonuç ekranları ve yıldız kaydı) [`YOL_HARITASI_VE_BUYUME_PLANI.md`](../YOL_HARITASI_VE_BUYUME_PLANI.md) **Faz 1 — Adım 1 & Adım 5** içinde **Tamamlandı**. İsteğe bağlı hazırlık/erken başlatma UX kararı **Faz 2 — Adım 9** kapsamında netleştirilecektir.

12 Kasım 2026 · Karma oyun akışı · Tasarım kararları ve Unity entegrasyonu

Bu doküman kısa bir hazırlık evresini ve savaş sırasında kule taşıma ve birleştirmeyi bir araya getiren bölüm akışını tanımlar. İlk uygulama dilimi olarak mevcut Trail sahnesindeki birinci bölüm önerilir. Böylece yeni kurallar çalışan üretim, sürükleme ve savaş sistemleriyle birlikte denenebilir.

## 1 Onaylanan oyun kuralları

- **K01 Karma akış.** Oyuncuya saldırı öncesinde kulelerini düzenlemek için kısa bir hazırlık süresi verilir. Savaş başladıktan sonra kuleleri taşıyabilir ve mevcut birleştirme kurallarına göre birleştirebilir.
- **K02 Koridor kaybı.** Koridor kaybı bölümün yıldız değerlendirmesini düşürür. En az bir koridor ayaktayken savaş sürer. Altı koridorun tamamı kaybedildiğinde bölüm yenilgiyle biter.
- **K03 Sürükleme ve ateş.** Oyuncu kuleyi tuttuğunda kule yeni atış yapmayı keser. Geçerli bir savaş yuvasına yerleşince normal hedef, menzil ve atış koşullarına göre yeniden ateş edebilir.

## 2 Önerilen ilk bölüm deneyimi

1. Bölüm verisi yüklenir ve başlangıç kuleleri hazırlık ızgarasında oluşturulur. Oyuncu yaklaşan saldırıyı ve savunabileceği koridorları görür.
2. Hazırlık biter ve düşmanlar bölüm verisindeki zamanlara göre gelir. Oyuncu boş savaş yuvasına kule taşıyabilir veya eşleşen kuleleri birleştirebilir.
3. Koridor kaybedilirse yuvanın kapandığı görünür. Oyuncu kalan koridorları savunmaya devam eder.
4. Bölüm sonucu, kaybedilen koridor sayısını gösterir. Tekrar deneme ve kazanıldığında sonraki bölüme geçme seçenekleri ilk uygulama için önerilir.

Önerilen kazanma koşulu, son üretimin tamamlanması, yaşayan düşman kalmaması ve en az bir koridorun ayakta olmasıdır. Önerilen yıldız eşikleri 0 kayıpta 3, 1–2 kayıpta 2, 3–5 kayıpta 1 yıldızdır. Altı kayıp, onaylanan K02 kuralına göre yenilgidir. Kazanma koşulu ve sayısal yıldız eşikleri ayrıca onay bekler.

## 3 Mevcut sistemlerle entegrasyon

### İ01 Hazırlık ve savaş başlangıcı

- **Dayanak.** `GameManager.SpawnFromGameplayData` kule üretimini ve zamanlı düşman üretimini başlatır. `LevelManager` ve `GameplayData` bölüm seçimini ve üretim verisini sağlar.
- **Uygulama.** İlk kule üretimini hazırlığın başında çalıştır. Mevcut düşman üretimini savaş başlangıcına bağla. Savaş boyunca mevcut taşıma, yer değiştirme ve birleştirme yollarını kullan.
- **Kabul testi.** İlk bölümde hazırlık sırasında iki kule görülür ve düşman oluşmaz. Savaş başlayınca dört düşman mevcut bölüm zamanlamasıyla üretilir. Savaş sürerken geçerli taşıma ve birleştirme çalışır.

### İ02 Koridor kaybı ve bölüm sonucu

- **Dayanak.** `GameManager.OnActiveSlotDestroyed` koridor kaybını bildirir. `OnAllEnemiesSpawned` üretim sırasının bittiğini bildirir. `EnemyHealthController.OnDeath` düşman ölümünü bildirir.
- **Uygulama.** Koridorları indeksle ve her kaybı bir kez say. Altıncı kayıpta yenilgiyi bir kez işle. Kazanma kuralı onaylandığında, üretimin tamamlanmasını yaşayan düşman takibiyle birlikte değerlendir. Koridor kaybı gibi düşmanı savaş alanından çıkaran diğer yolları da takibe kat.
- **Kabul testi.** İlk beş koridor kaybı savaşı sonlandırmaz. Altıncı farklı koridor kaybı tek bir yenilgi sonucu üretir. Aynı koridor bildiriminin tekrarı kayıp sayısını artırmaz. Kazanma kuralı onaylandıktan sonra son düşman üretilmiş ve hâlâ yaşıyorsa bölüm sürer.

### İ03 Sürükleme sırasında ateş

- **Dayanak.** `TowerMovementController.IsDragging` ve `IsSnapping` durumları mevcut. `TowerCombatController` iki durumda da normal saldırı güncellemesini durduruyor.
- **Uygulama.** Mevcut davranışı kabul testiyle doğrula. Bir giriş yolu bu kontrolü atlıyorsa ilgili yolu düzelt. Geçerli savaş yuvasına yerleşme ve hedef koşulları, ateşin yeniden başlamasını belirler.
- **Kabul testi.** Hedefi olan kule sürüklenirken ve yuvaya otururken yeni atış üretmez. Aktif yuvaya oturduğunda koşullar uygunsa ateşe döner. Hazırlık ızgarasına bırakılan kule ateş etmez. Geçersiz bırakmada mevcut yuvaya dönme davranışı çalışır.

## 4 Uygulama sırası ve açık kararlar

1. Trail sahnesinde ilk bölümün mevcut davranışını kaydet. Üretim, sürükleme, merge, koridor kaybı ve savaş için referans senaryolarını çalıştır.
2. İ01 ile hazırlık ve savaş geçişini kur. İ03’ü mevcut kodla doğrula ve yalnızca başarısız senaryolarda düzelt.
3. İ02 ile koridor kaybını bölüm sonucuna bağla. Kazanma koşulu ve yıldız eşikleri onaylanınca sonuç ekranını, tekrar denemeyi ve sonraki bölüme geçişi tamamla.
4. İlk bölümün uçtan uca akışını doğrula. Ardından mevcut on bölümün yüklenmesini ve beklenen kule ve düşman sayılarını tekrar kontrol et.

**Açık kararlar.** Hazırlığın süresi ve oyuncunun erken başlatma seçeneği, dalga sayısı ve dalgalar arasında hazırlık olup olmayacağı, kazanma ve yıldız eşikleri, sonuç ekranının ayrıntıları ve yıldızların kalıcı kayda nasıl işleneceği.

**İsteğe bağlı fikirler.** Koridor başına düşman önizlemesi, geçerli yuva ve merge önizlemesi, birleşme animasyonu ve sesi, koridor tehlike uyarısı, kule ve düşman rolleri. Bu fikirler ayrıca değerlendirilir.

## 5 Uygulama referansları

- **Sahne ve bölüm verisi.** `Assets/Scenes/Trail.unity`, `Assets/Scripts/Game/LevelManager.cs`, `Assets/Scripts/Game/Data/GameplayData.cs`, `Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset`
- **Üretim ve koridorlar.** `Assets/Scripts/Game/GameManager.cs`, `Assets/Scripts/Game/GameFactory.cs`, `Assets/Scripts/Game/EnemyHealthController.cs`
- **Etkileşim ve savaş.** `Assets/Scripts/Game/TowerMovementController.cs`, `Assets/Scripts/Game/TowerCombatController.cs`
- **Arayüz ve ilerleme.** `Assets/Scripts/UI/UIManager.cs`, `Assets/Scripts/SaveSystem/Manager/SaveManager.cs`

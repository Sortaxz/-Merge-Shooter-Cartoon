# Merge Shooter Cartoon — Mevcut Durum, Eksikler ve Geliştirme Planı

> **AKTİF YÜRÜTME KAYNAĞI UYARISI (11 Aralık 2026):** Bu dosya teknik denetim ve tarihsel bulgu kaydıdır (`B01–B16`). **"Sıradaki aşama nedir?"** veya **"sıradaki işlemi yap"** komutlarında bu dosyadaki eski `Aşama A–D` değil, **yalnızca** [`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md) dosyasındaki `TEK YETKİLİ YÜRÜTME KAYNAĞI` ve `[ ]` işaretli ilk madde esas alınır. *(Faz 0–1 `Adım 1–8` ve Faz 2 `Adım 9–10` tamamlandı; şu anki sıradaki işlem: **Faz 2 — Adım 11**: Görsel/İşitsel Tatmin, Ayarlar ve Prefab Eşitleme)*.

**İnceleme tarihi:** 3 Kasım 2026 (Son Senkronizasyon: 6 Aralık 2026), Türkiye saati bağlamı  
**Kapsam:** Çalışma klasöründeki mevcut kod, sahne, prefab, veri varlıkları, proje ayarları ve dokümantasyon.  
**Yöntem:** Statik inceleme ve sistemler arası çağrı/bağlantı taraması. Unity Play Mode, derleme, cihaz testi veya canlı Firebase testi yapılmadı.  
**Değişiklik kapsamı:** Bu rapor hazırlanırken oyun kodu ve varlıkları değiştirilmedi. Mevcut Git değişiklikleri incelemeye dahil edildi; bunların commit edilmiş veya doğrulanmış olduğu varsayılmadı.

## 1. Genel değerlendirme

Proje, temel bileşenleri oluşturulmuş bir **merge ve kule savunma prototipi** durumunda. Kule sürükleme, yer değiştirme, birleştirme, otomatik hedefleme, hasar, düşman hareketi ve görsel efektler için uygulama bulunuyor. Kimlik doğrulama ve kayıt sistemi de ayrı katmanlar olarak yazılmış.

Ancak bu parçaların varlığı, uçtan uca tamamlanmış bir oyun anlamına gelmiyor. Ekonomi, bölüm kazanma/kaybetme, kayıt verisinden sahneyi yeniden kurma ve gerçek sosyal giriş akışları tamamlanmış değil. Bazı özelliklerde kod, prefab ayarı ve dokümantasyon farklı davranışlar tarif ediyor.

**Öncelik:** Yeni içerik eklemeden önce savaşın koordinat ve hedefleme kurallarını, güvenli birleştirmeyi, kayıt geri yüklemeyi ve temel oyun döngüsünü tamamlamak.

### Durum etiketleri

| Etiket | Anlamı |
|---|---|
| Uygulanmış | İlgili davranışın kodu mevcut. Çalıştırılarak doğrulandığı anlamına gelmez. |
| Kısmi | Veri, arayüz veya davranışın bir bölümü var; uçtan uca bağlantısı eksik. |
| Bulunamadı | İncelenen proje kodu/varlıklarında uygulama kanıtı bulunamadı. Harici servislerde bulunmadığı iddiası değildir. |
| Risk | Koddan görülen olası hata veya eksik koruma; koşulları ayrıca belirtilmiştir. |
| Öneri | Henüz talep veya ürün zorunluluğu olmayan geliştirme seçeneği. |

## 2. Proje envanteri

| Başlık | Tespit |
|---|---|
| Unity sürümü | `6000.4.7f1` |
| Projeye ait C# dosyaları | `Assets/Scripts` altında 54 dosya |
| Oyun sahnesi | `Assets/Scenes/Trail.unity` |
| Kule içeriği | 10 kule prefabı ve 10 seviyeye ait veri varlığı |
| Düşman içeriği | 10 canavar prefabı ve 10 düşman veri varlığı |
| Diğer veri varlıkları | Bir `GameplayData` ve iki genel varsayılan veri varlığı; ilgili klasörde toplam 23 `.asset` |
| Arayüz | uGUI, Canvas, RectTransform, Image ve Text ağırlıklı |
| Oynanış Canvas'ı | 1080×1920 referans çözünürlük; Screen Space Camera |
| Giriş/diğer Canvas | Sahnede Screen Space Overlay Canvas da bulunuyor |
| Firebase | App, Auth, Database ve Analytics kütüphaneleri mevcut |
| Firebase koşullu derleme | Proje ayarında `FIREBASE_ENABLED` yalnızca Standalone için tanımlı |
| Genel build sahne listesi | `EditorBuildSettings.asset` içinde boş |
| Otomatik test | Projeye ait test dosyası/assembly uygulaması bulunamadı |
| CI | `.github` klasörü bulunamadı; başka bir harici CI kurulumu doğrulanmadı |

Kaynaklar: [Unity sürümü](ProjectSettings/ProjectVersion.txt), [paketler](Packages/manifest.json), [proje ayarları](ProjectSettings/ProjectSettings.asset), [build ayarları](ProjectSettings/EditorBuildSettings.asset), [sahne](Assets/Scenes/Trail.unity).

**Yorum:** 1080×1920 Canvas tasarımı dikey ekran niyetini gösteriyor. Hedef cihaz yönü, güvenli ekran alanı ve cihaz build davranışı ayrıca doğrulanmalı; Canvas çözünürlüğü tek başına mobil sürümün hazır olduğunu göstermez.

## 3. Mevcut mimari ve çalışma akışı

### 3.1 Oyun tarafı

1. `GameManager.Awake` tekil yönetici örneğini oluşturuyor, grid slotlarını çözümlüyor ve `GameFactory` oluşturuyor.
2. `Start`, `GameplayData` varsa `SpawnFromGameplayData` çağırıyor.
3. Kuleler sıralı olarak oluşturuluyor; düşmanlar tanımlı zamanlara göre coroutine üzerinden üretiliyor.
4. `GameFactory`, prefabları oluşturuyor ve veri şablonu verilmişse kopyasını ilgili birime aktarıyor.
5. `Tower` ve `Enemy`, alt kontrolcüleri bir araya getiren merkez bileşenler olarak çalışıyor.
6. Sürükleme sonucu boş slota yerleştirme, farklı seviyede yer değiştirme veya aynı seviyede birleştirme seçiliyor.
7. Savaş kontrolcüleri hedef bulma, saldırı aralığı ve şarjör döngüsünü yönetiyor.

Kaynaklar: [GameManager](Assets/Scripts/Game/GameManager.cs), [GameFactory](Assets/Scripts/Game/GameFactory.cs), [Tower](Assets/Scripts/Game/Tower.cs), [Enemy](Assets/Scripts/Game/Enemy.cs).

### 3.2 Giriş ve kayıt tarafı

1. `AuthenticationManager`, Firebase kimlik doğrulama servisini oluşturuyor.
2. Giriş arayüzü, seçilen sağlayıcıya göre giriş metodunu çağırıyor.
3. Başarılı girişte `SaveManager.LoadGameAsync` çağrılıyor, ardından GamePlay ekranı açılıyor.
4. `SaveManager` ayrıca kendi `Start` metodunda yükleme yapıyor.
5. Kayıt katmanı JSON → AES → yerel disk/bulut sırasını kullanıyor.

**Eksik bağlantı:** Yüklenen `PlayerData` içindeki kuleleri sahneye geri kuran veya sahnedeki kuleleri kayıt modeline dönüştüren bir akış bulunamadı. `GameManager.Start` ile giriş/kayıt hazır olma durumunu yöneten ortak bir başlangıç yöneticisi de yok.

Kaynaklar: [AuthenticationUIController](Assets/Scripts/Authentication/UI/AuthenticationUIController.cs), [SaveManager](Assets/Scripts/SaveSystem/Manager/SaveManager.cs).

## 4. Şimdiye kadar yapılanlar

### 4.1 Kule üretimi ve yönetimi — uygulanmış

- Prefab ve veri şablonundan kule üretme.
- İlk boş slotu bulma ve belirli slota yerleştirme.
- Tekli, indeksli ve sıralı üretim metotları.
- Oluşturulan kulelerin listelenmesi; kimlik, isim ve koşula göre sorgulanması.
- Üretim ve ilerleme olaylarının yayınlanması.
- Eksik bileşenlerin dinamik eklenmesi ve Resources üzerinden yedek veri arama.

**Sınır:** Eksik bileşeni otomatik eklemek yanlış prefabı gizleyebilir. Bazı fabrika yollarında veri şablonu yoksa `Initialize` çağrılmıyor. Sahneye elle bırakılan ve fabrikadan üretilen birimlerin aynı biçimde başlatıldığı ayrıca doğrulanmalı.

### 4.2 Kule sürükleme, yerleştirme ve birleştirme — uygulanmış, korumaları eksik

- Pointer/drag arayüzleriyle sürükleme.
- Sürükleme katmanı, raycast ve collider kontrolü.
- En uygun slotun bulunması.
- Boş slota taşıma ve animasyonlu yerleştirme.
- Farklı seviyeli kulelerin slot değiştirmesi.
- Geçersiz bırakmada eski slota dönüş.
- Aynı seviyeli kulelerde bir üst seviye prefab ve veri arama.

Kaynak: [TowerMovementController](Assets/Scripts/Game/TowerMovementController.cs), `EndDragging`, `CanMergeWith`; [GameManager](Assets/Scripts/Game/GameManager.cs), `MergeTowers`.

### 4.3 Kule savaş ve sağlık sistemi — uygulanmış

- Fizik sorgusuyla en yakın düşmanı arama; 3D sorgudan sonra 2D sorgu desteği.
- Atış sıklığı, şarjör kapasitesi ve yeniden doldurma.
- Iskalama olasılığı.
- Doğrudan hasar verme yolu.
- Zırh ve can yönetimi; ölümde kuleyi pasif yapıp slottan ayırma.
- Sürükleme/yerleşme sırasında ateşi durdurma.
- Aktif savaş slotu koşulunu destekleyen seçenek.
- `TowerBeamEffect`, LineRenderer ve özel `BulletStream.shader` ile akış/pulse görseli.

**Önemli ayar farkı:** İncelenen 10 kule prefabının tamamında `onlyFireInActiveSlot: 0` ve `requireTargetInRange: 0`. Dolayısıyla aktif savaş alanına özel ateş kuralı kodda mevcut olsa da prefab düzeyinde etkin değil. İkinci ayar ışının görünürlüğünü etkiliyor; gerçek hedef arama yine menzil kontrolü yapıyor. Işının görünmesi hasar verildiğini kanıtlamaz.

Kaynaklar: [TowerCombatController](Assets/Scripts/Game/TowerCombatController.cs), [TowerBeamEffect](Assets/Scripts/Game/TowerBeamEffect.cs), [örnek kule prefabı](Assets/Resources/Prefabs/Towers/Tower1_Prefab.prefab).

### 4.4 Kule geliştirme — kısmi

- Birleştirmeyle değişen `Tier` değerinden ayrı upgrade seviyesi var.
- Maksimum upgrade seviyesi ve sonraki uygun seviyeyi bulma var.
- Maliyet sorgusu ve stat bonusları mevcut.
- Can, zırh, hasar, menzil, atış hızı, şarjör ve doldurma süresi değiştirilebiliyor.
- Başarı/başarısızlık olayları yayınlanıyor.

**Eksik:** `TryUpgrade` para kontrol etmiyor ve para düşmüyor. Oyuncu arayüzünden bu metoda bağlanan çağrı bulunamadı. `ApplyUpgrade` aynı konfigürasyonla tekrar çağrılırsa bonuslar yeniden eklenebilir. Konfigürasyon yokken seviye artışı sayısal güç artışı sağlamayabilir.

Kaynak: [TowerUpgradeController](Assets/Scripts/Game/TowerUpgradeController.cs), [TowerUpgradeData](Assets/Scripts/Game/Data/TowerUpgradeData.cs).

### 4.5 Düşman sistemi — uygulanmış, davranış bağlantıları kısmi

- `EnemyHealthController`: can, zırh, blok şansı, iyileştirme ve ölüm olayları.
- `EnemyMovementController`: aşağı yönlü hareket, hız çarpanı, hedef varsa mesafeye göre durma, geçici yavaşlatma.
- `EnemyCombatController`: yakındaki kuleyi seçme, hasar verme, şarjör ve doldurma.
- `EnemyVisualController`: can barı, hasar flaşı, ölüm kareleri ve pasifleştirme.
- 10 düşman prefabında yeni kontrolcü bileşenleri bulunuyor.
- Hat bazlı düşman oluşturma yardımcı metodu mevcut.

**Eksik:** Savaş hedefi ile hareket hedefi birbirine bağlanmamış. `OnTargetTowerChanged` olayının tüketicisi ve `TargetTransform` özelliğine dışarıdan atama bulunamadı. Hedefe varınca durma kodu mevcut, fakat normal üretim akışında bu hedef atanmıyor.

### 4.6 İçerik ve denge — veri altyapısı uygulanmış

- 10 kule seviyesi için ayrı istatistikler.
- 10 düşman tipi için can, hız, zırh, blok, saldırı ve ödül değerleri.
- DPS/TTK ve ekonomi niyetini anlatan denge dokümanı.
- Bölüm üretim listeleri ve tekrarlı şablon kullanımı.

**Sınır:** Düşman isimlerinde tank, koşucu ve boss rolleri bulunması, bu rollere özel yapay zekâ veya boss yetenekleri olduğu anlamına gelmiyor. Mevcut davranışlar ortak kontrolcüler üzerinden sayısal olarak farklılaşıyor.

### 4.7 Arayüz — ekran altyapısı uygulanmış, ürün akışları kısmi

- `UIManager` tek veya çoklu ekran açma/kapatma sağlıyor.
- `UIScreen` açılma/kapanma olayları sunuyor.
- Enum içinde SignIn, MainMenu, GamePlay, Upgrade, Settings, Shop tanımları var.
- Sahnede SignIn, GamePlay, Upgrade ve Shop türünde `UIScreen` kayıtları bulundu.
- Mağaza ve upgrade görsel alanları, mağaza öğeleri ve çeşitli butonlar mevcut.

**Eksik:** Enum veya görsel pencere tek başına çalışan özellik sayılmamalı. Mağaza satın alma, ayar uygulama ve upgrade işlem kontrolcüleri bulunamadı. Sahnedeki kalıcı buton metotları taramasında misafir giriş çağrısı bulundu; giriş butonları ayrıca koddan bağlanıyor. Diğer ürün akışları için bağlayıcı kod kanıtı bulunamadı.

### 4.8 Kimlik doğrulama — misafir akışı uygulanmış, sosyal giriş kısmi

- Servis arayüzü, giriş durumları ve sonuç modeli var.
- Firebase bağımlılık kontrolü ve anonim giriş uygulaması var.
- Google/Facebook/Apple credential ve hesap bağlama metotları var.
- Hata metinleri, yükleniyor durumu ve işlem sırasında buton kilitleme var.
- Başarılı girişten sonra kayıt yükleme ve oyun ekranına geçiş var.

**Eksik:** Sosyal giriş butonları gerçek SDK tokenı yerine boş değer gönderiyor. Apple buton referansı sahnede boş. Firebase konsolu sağlayıcı ayarları ve gerçek cihaz giriş başarısı bu incelemede doğrulanmadı.

### 4.9 Kayıt sistemi — katmanlar uygulanmış, dayanıklılık ve entegrasyon eksik

- Generic kayıt arayüzü ve JSON serileştirme.
- AES şifreleme/çözme.
- Yerel `.save`, geçici `.tmp` ve `.bak` dosyaları.
- Firebase Realtime Database yükleme/indirme adaptörü.
- Model sürüm geçişi için `IMigratable`.
- Oyuncu parası, gems, ayarlar, kuleler ve satın alımlar için veri modelleri.
- Duraklama/çıkışta kayıt çağrısı.
- İnternetten UTC zaman alma ve çevrimdışı durumda cihaz saatine dönüş.

**Sınır:** Şifreleme, sunucu otoriteli ekonomi veya tam zaman hilesi koruması sağlamıyor. Kayıt modellerinin varlığı, oynanış değişikliklerinin bu modellere işlendiğini göstermiyor.

## 5. Somut hata ve entegrasyon bulguları

Öncelikler: **P0** veri kaybı veya temel döngüyü engelleme riski; **P1** oynanış/entegrasyon hatası; **P2** sağlamlık ve bakım; **P3** isteğe bağlı kapsam. Bunlar gözlemlenmiş canlı hata sıklığı değil, önerilen iş sırasıdır.

### B01 — Yeni cihazda bulut kaydı yükleme yolu kesiliyor — P0

**Kanıt:** `DefaultSaveSystem.LoadAsync`, `_storage.Exists(saveName)` false ise `ReadAsync` çağırmadan yeni veri döndürüyor. `CloudSyncStorage.Exists` yalnızca yerel dosyaya bakıyor.

**Sonuç:** Yerel kaydı olmayan bir cihazda, bulutta kayıt olsa bile indirme denenmez. Kullanıcı daha sonra varsayılan veriyi kaydederse mevcut bulut ilerlemesini ezme riski doğar.

**Yapılacak:** Asenkron yüklemede bulut/yerel kaynak çözümünü storage katmanına bırakmak; “kayıt yok”, “erişim başarısız” ve “bozuk kayıt” durumlarını ayırmak.

**Kabul ölçütü:** Yerel dosyası bulunmayan cihaz, mevcut hesapla giriş yaptığında buluttaki kulelerini ve parasını yüklemeli; ağ hatası boş kayıtla otomatik üzerine yazmaya dönüşmemeli.

Kaynak: [DefaultSaveSystem](Assets/Scripts/SaveSystem/Core/DefaultSaveSystem.cs), [CloudSyncStorage](Assets/Scripts/SaveSystem/Storage/CloudSyncStorage.cs).

**Güncelleme (4 Aralık 2026 — Doğrulama bekliyor):** `DefaultSaveSystem.LoadAsync` içindeki yerel `_storage.Exists(saveName)` kısa devresi kaldırıldı; asenkron yükleme doğrudan `_storage.ReadAsync` üzerinden bulut/yerel akışa devredildi. Değişen dosya: `Assets/Scripts/SaveSystem/Core/DefaultSaveSystem.cs`. Test durumu: Unity Play Mode / yeni cihaz doğrulaması bekliyor.

### B02 — Bulut/yerel çakışma ve hesap ayrımı eksik — P0

**Kanıt:** Buluttan içerik gelirse zaman/revizyon karşılaştırması yapılmadan yerel dosyaya yazılıyor. Yerel dosya adı tipe göre `PlayerData.save`; kullanıcı kimliği dosya yoluna dahil değil.

**Risk:** Çevrimdışı ilerleme eski bulut verisiyle ezilebilir. Aynı cihazda hesap değişiminde önceki hesabın yerel verisiyle devam etme ve başka hesaba yükleme riski var.

**Yapılacak:** Kullanıcıya göre yerel kayıt alanı, kayıt sahibi, revizyon, son senkronizasyon durumu ve açık çakışma çözümü eklemek. Başarısız yüklemeleri yeniden denemek için kuyruk oluşturmak.

**Kabul ölçütü:** İki cihazda çevrimdışı ilerleme ve aynı cihazda A→B→A hesap geçişi veri karışmasına yol açmamalı.

**Güncelleme (6 Aralık 2026 — Tamamlandı, EditMode Testleri Geçti):** `ISaveMetadata` (`OwnerPlayerId`, `Revision`, `LastModifiedUtc`, `LastSyncedUtc`, `PendingCloudSync`), `SaveKeyHelper` (`PlayerData_{uid}.save` hesap ayrımı), `SaveConflictResolver` (sahiplik + revizyon + UTC zaman damgası çakışma çözümü), kullanıcı bazlı başarısız bulut yükleme retry kuyruğu (`CloudSyncStorage.FlushPendingUploadsAsync`) ve `SaveManager` hesap uyuşmazlığı korumaları eklendi. Değişen/eklenen dosyalar: `ISaveMetadata.cs`, `SaveStorageModels.cs`, `DataModels.cs`, `CloudSyncStorage.cs`, `DefaultSaveSystem.cs`, `SaveManager.cs`, `FirebaseRealtimeSyncService.cs`, `SaveSystemResilienceTests.cs`. Test durumu: Unity EditMode `SaveSystemResilienceTests` (12/12) + `MergeShooterAcceptanceTests` (34/34) = 46/46 geçti; gerçek Firebase canlı cihaz testi Aşama 1 Madde 6'da yapılacaktır.

### B03 — Kapanış kaydı ağ isteğine bağlı — P0

**Kanıt:** `SaveGameAsync` yerel yazmadan önce internet zamanı bekliyor. Çıkış/pause callback'leri asenkron çağrı yapıyor. Zaman isteğinde açık timeout yok. Yükleme tamamlanmadan `CurrentPlayerData` erişimine karşı kontrol yok.

**Risk:** Uygulama kapanırken bekleyen işlem tamamlanmayabilir; erken pause/çıkış null veriyle çalışabilir. Eşzamanlı kayıtlar aynı geçici dosyaya yazabilir.

**Yapılacak:** Önce hazır veri anlık görüntüsünü yerel kaydetmek; işlemleri sıraya almak; ağ senkronizasyonunu ayrı yürütmek; önemli oyun işlemlerinden sonra otomatik kayıt ve yükleme hazır kontrolü eklemek.

**Kabul ölçütü:** İnternet kapalıyken uygulamayı arka plana alma/sonlandırma testi son tamamlanan işlemi korumalı.

Kaynak: [SaveManager](Assets/Scripts/SaveSystem/Manager/SaveManager.cs), [WorldTimeApiProvider](Assets/Scripts/SaveSystem/Time/WorldTimeApiProvider.cs).

**Güncelleme (4 Aralık 2026 — Doğrulama bekliyor):** `SaveManager.SaveGameAsync` içine eşzamanlı kayıt kilidi (`_isSaving` / `_pendingSaveRequested`) ve zaman API'si için 1.5 sn zaman aşımı eklendi; `OnApplicationQuit` ağ beklemeden anında senkron yerel kayıt yapacak şekilde güncellendi. Değişen dosya: `Assets/Scripts/SaveSystem/Manager/SaveManager.cs`. Test durumu: Unity Play Mode / çevrimdışı kapanış testi bekliyor.

### B04 — Atomik kayıt ve yedekten kurtarma iddiası eksik karşılanıyor — P0

**Kanıt:** `DiskSaveStorage` geçici dosyayı ana dosyaya `File.Copy(..., true)` ile kopyalıyor. Yedek okuma yalnızca dosya okuma exception'ında deneniyor. Ana dosya yoksa veya içerik okunup şifre çözme/JSON aşamasında bozuk çıkarsa kurtarma yolu devreye girmiyor.

**Risk:** Kopyalama sırasında kesinti veya okunabilir ama bozuk dosya halinde yeni boş veriyle devam edilebilir.

**Yapılacak:** Hedef platformda desteklenen güvenli dosya değiştirme yöntemi; içerik doğrulama; son sağlam yedekten kurtarma; bozuk kaydı ayrı saklama; yeni kayıtla sessizce ezmeme.

**Kabul ölçütü:** Ana dosya eksik, kesilmiş, geçersiz Base64 ve geçersiz JSON senaryoları ayrı ayrı kurtarılmalı.

Kaynak: [DiskSaveStorage](Assets/Scripts/SaveSystem/Storage/DiskSaveStorage.cs), [AesEncryptor](Assets/Scripts/SaveSystem/Encryption/AesEncryptor.cs).

**Güncelleme (6 Aralık 2026 — Tamamlandı, EditMode Testleri Geçti):** `DiskSaveStorage` benzersiz `.tmp` + `FileStream.Flush(true)` + atomik `File.Replace` (ve güvenli fallback) ile güncellendi; `IValidatedSaveStorage` üzerinden ana dosya eksik, kesik, geçersiz Base64 ve geçersiz JSON senaryolarında bozuk dosya `quarantine/` klasörüne taşınıp `.bak` yedeğinden otomatik kurtarılıyor, her ikisi de bozuksa sessiz üzerine yazma engelleniyor (`SaveLoadStatus.CorruptedQuarantined`). Test durumu: `SaveSystemResilienceTests` içindeki tüm B04 senaryoları geçti.

### B05 — Birleştirme işlemi güvenli tamamlanmıyor — P1

**Kanıt:** `MergeTowers` eski kuleleri yeni kule üretiminin başarılı olduğunu doğrulamadan siliyor. Maksimum tier sınırı yok. Metot kendi içinde iki kulenin tier eşitliğini kontrol etmiyor; bu kontrol yalnızca sürükleme tarafında var.

**Risk:** Son seviyede veya eksik prefab/veride yanlış seviyeli kule, geri düşme ya da birim kaybı oluşabilir. Başka bir çağırıcı farklı tier kuleleri birleştirebilir.

**Yapılacak:** Merkezi merge doğrulaması; üst seviye veri/prefab bulunmasını zorunlu kılmak; yeni birimi güvenli hazırlayıp ardından eski birimleri kaldırmak; başarısızlıkta slotları korumak. Merge sırasında upgrade ve kalan canın nasıl taşınacağı ürün kuralı olarak tanımlanmalı.

**Kabul ölçütü:** Tier 10+10, farklı tier, eksik asset ve geçersiz slot denemelerinde mevcut kuleler korunmalı.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `GameManager` içine merkezi `CanMergeTowers` / `TryValidateMerge` doğrulaması (`MaxMergeTier = 10`, tier eşitliği, geçerli/imha edilmemiş slot, canlılık ve Tier 1 fallback'siz sıkı üst-tier `TowerDataSO` + `Tower` prefab çözümlemesi) eklendi. `MergeTowers` önce yeni kuleyi üretip doğrulayan, hata halinde rollback yapıp eski kuleleri koruyan akışa çevrildi; `TowerMovementController.CanMergeWith` bu merkezi doğrulamaya bağlandı ve `Tower.HandleMerge` başarısız merge'de kaynak kuleyi başlangıç slotuna geri döndürüyor (`SnapBackToOriginalSlot`). Ürün kuralları: upgrade aktarımı `EconomySettings.CalculateMergedUpgradeLevel`, kalan can kuralı birleşen kulenin tam canla (`CurrentHealth = MaxHealth`) doğması olarak sabitlendi. Değişen dosyalar: `GameManager.cs`, `TowerMovementController.cs`, `Tower.cs`, `MergeShooterAcceptanceTests.cs`. Test durumu: Unity EditMode `MergeShooterAcceptanceTests` **40/40 geçti** (6 yeni B05 testi dahil).

### B06 — Savaş menzili ve hareket farklı birimlerle hesaplanıyor — P1, çalıştırma doğrulaması gerekli

**Kanıt:** Kule menzili veri değerini doğrudan dünya mesafesi/fizik sorgusunda kullanıyor. Düşman menzili `AttackRange * 50`, hareketi `MoveSpeed * 100` kullanıyor; RectTransform hareketi anchoredPosition üzerinden yapılıyor.

**Risk:** Canvas ölçeğine bağlı olarak kule ve düşmanın menzil/hız ilişkisi bozulabilir. Denge tablosundaki “metre” değerleri gerçek sahneyle örtüşmeyebilir.

**Yapılacak:** Ortak oyun koordinatı belirlemek. Görsel Canvas dönüşümü ile savaş mesafesini ayrı ele almak veya tüm hesapları tutarlı tek uzayda yapmak.

**Kabul ölçütü:** Farklı ekran oranlarında aynı kule/düşman eşleşmesinin ilk atış mesafesi ve karşılaşma süresi tutarlı olmalı.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `CombatCoordinateSpace` yardımcı sınıfı oluşturuldu; kule (`TowerCombatController`) ve düşman (`EnemyCombatController`, `EnemyMovementController`) mesafe/bağıl konum hesapları `Canvas.scaleFactor` ve ekran DPI'sından bağımsız ortak kök Canvas referans uzayına (`GetDistanceInCanvasUnits`, `GetRelativePositionInCanvasUnits`) sabitlendi. `GetRoadHeightScale` ile 9:16 (900 ref px), 9:19.5 ve 9:20 koridor yüksekliklerinde düşman karşılaşma süresi ve kule/düşman oransal ilk atış menzili eşitlendi. Değişen/eklenen dosyalar: `CombatCoordinateSpace.cs`, `EnemyMovementController.cs`, `EnemyCombatController.cs`, `TowerCombatController.cs`, `MergeShooterAcceptanceTests.cs`. Test durumu: `B06_CombatCoordinates_ConsistentEncounterTimeAndRangeRatio_Across9x16_9x195_9x20` dahil **43/43 kabul testi geçti**.

### B07 — Düşman hedef bulunca durma/yeniden hareket etme zinciri eksik — P1

**Kanıt:** Hareket kontrolcüsünün hedef alanına atama ve savaş hedef değişim olayına abone bulunamadı.

**Sonuç:** Saldırı hedefi bulunsa bile hareket kontrolcüsü kendi kendine durmuyor. Hedef öldüğünde yeniden ilerleme koordinasyonu da yok.

**Yapılacak:** Düşman merkez bileşeninde hedef değişimini hareketle eşlemek; hedef kaybı, hedef ölümü ve saldırı menzili davranışını tanımlamak.

**Kabul ölçütü:** Düşman hedefe yaklaşmalı, saldırırken durmalı, hedef yok olunca tekrar ilerlemeli.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `EnemyCombatController.OnTargetTowerChanged`, `EnemyMovementController.OnReachedTarget` ve koridor sonu durma/saldırı/yeniden hareket etme akışı bağlandı (`Adım 1`). Test durumu: `MergeShooterAcceptanceTests` içinde ilgili `Requirement2_*` ve `Requirement_Enemy_AttacksWhenInFiringRange_*` testleri geçti.

### B08 — Aktif alan kuralı prefablarla uyuşmuyor — P1

**Kanıt:** 10 kule prefabında aktif slot zorunluluğu kapalı. Düşman hedef seçiminde de kulelerin aktif savaş slotunda bulunması koşulu yok.

**Yapılacak:** Merge alanının güvenli hazırlık alanı olup olmadığı kesinleştirilmeli. Güvenli alan olacaksa iki tarafın hedefleme kuralları aynı slot türünü kullanmalı.

**Kabul ölçütü:** Hazırlık alanındaki kule ne ateş etmeli ne de düşman hedefi olmalı; aktif alana taşınınca savaş başlayabilmeli.

**Güncelleme (8 Aralık 2026 — Runtime Tamamlandı, Prefab YAML Eşitlemesi Açık):** `TowerCombatController.Awake()` içinde `onlyFireInActiveSlot = true` zorunlu hale getirildi ve düşmanlar yalnızca aktif slotlardaki kuleleri hedef alır/koridor ihlali uygular; ancak `Tower1..10_Prefab.prefab` YAML dosyalarında hâlâ `onlyFireInActiveSlot: 0` görünmektedir. Prefab YAML eşitlemesi `YOL_HARITASI_VE_BUYUME_PLANI.md` **Faz 2 — Adım 11** kapsamındadır.

### B09 — Mevcut spawn ayarı tam dalga senaryosu değil — P1

**Kanıt:** Son dosya kontrolünde `GameplayData.asset` içinde bir kule ve bir düşman şablonu, `towerCount: 1` ve `enemyCount: 0` bulunuyor. Sınıfın fallback kuralı nedeniyle sıfır düşman sayısı “hiç düşman yok” değil, listedeki bir düşmanın üretilmesi anlamına geliyor. Düşmanın konumu sıfır olmayan `(0, 0, 12)` değeri; bu yüzden sıralı üretimde lane fallback'i kullanılmıyor.

**Anlık durum notu:** İnceleme sırasında bu varlık dışarıdan değişti: ilk okumada iki kule/10 düşman şablonu ve 0/1 üretim sayıları vardı. Bu rapordaki mevcut ayar tespiti son okumaya göre güncellendi; varlık tarafımdan değiştirilmedi.

**Yapılacak:** Üretim miktarlarının anlamını netleştirmek; 2D spawn verilerini güncellemek; tanımlı dalga örnekleri oluşturmak; Inspector doğrulaması eklemek.

**Kabul ölçütü:** Seçilen bölüm, belgelenen sayıda birimi doğru hatlarda ve beklenen zamanlarda üretmeli.

Kaynak: [GameplayData.asset](Assets/Resources/ScriptableObjects/GameplayData.asset), [GameplayData.cs](Assets/Scripts/Game/Data/GameplayData.cs), `CreateEnemyAtIndex`.

**Güncelleme (6 Aralık 2026 — Tamamlandı):** `GameplayData.TowerCount` ve `EnemyCount` sıfır olduğunda sıfır dönecek şekilde düzeltildi; `WaveCount` ve 10 seviyelik `GameplayData_Level01..10.asset` dalga dosyaları oluşturuldu (`Adım 1`).

### B10 — Ödül ve ekonomi bağlantısı yok — P1

**Kanıt:** `EnemyVisualController.FinishDeath` ödülü yalnızca logluyor. `CurrentPlayerData.Currency` artırımı bulunamadı. Upgrade maliyeti sorgulanıyor ama harcama uygulanmıyor.

**Yapılacak:** Tek ekonomi servisi; bir kez ödül verme; yetersiz bakiye kontrolü; satın alma/upgrade başarısızlığında geri alma; bakiye değişimini HUD ve kayda yansıtma. Ödül verme görsel animasyonun bitmesine bağımlı olmamalı.

**Kabul ölçütü:** Bir düşman tek kez ödül vermeli; başarısız işlem para tüketmemeli; uygulama yeniden açılınca bakiye korunmalı.

**Güncelleme (7 Aralık 2026 — Tamamlandı):** `EconomySettingsSO` ve `CurrencyManager` ile çift katmanlı ekonomi (`RunGold` + kalıcı `MetaGold`/`Gems`), `ActionAreaController` sıkı bakiye/harcama/upgrade/geri dönüşüm akışı ve `SaveManager` senkronizasyonu tamamlandı (`Adım 1, Adım 7, Adım 8`).

### B11 — Gerçek mermi yolu hasar aktarımını tamamlamıyor — P1, koşullu

**Kanıt:** `SpawnProjectile` hasar ve isabet parametrelerini alıyor ancak mermiye aktarmıyor; yalnızca nesne ve hız oluşturuyor. Projeye ait ayrı çarpışma/hasar mermi kontrolcüsü bulunamadı. Örnek TowerData_01'de projectile prefab boş olduğundan doğrudan hasar yolu kullanılıyor.

**Yapılacak:** Gerçek mermi isteniyorsa hedef, hasar, isabet, çarpışma ve yaşam süresi sözleşmesi oluşturmak. Yalnızca görsel mermi akışı isteniyorsa doğrudan hasar davranışını açıkça belgelemek.

**Kabul ölçütü:** Mermi prefabı atandığında vuruş başına tek hasar uygulanmalı ve kaçan mermi temizlenmeli.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `Projectile.cs` havuzlama (`OnReturnToPool`), UI koridor çarpışma (`anchoredPosition` delta), hasar/knockback/stun/slow/alan hasarı/delme ve ömür sonu havuza iade mantığı tamamlandı (`Adım 1`). Test durumu: `Requirement3And4_Projectile_ObjectPooling_And_LifetimeReturnToPool` ve `Requirement_ProjectileMovement_*` testleri geçti.

### B12 — Factory listeleri yaşam döngüsünden kopuk — P2

**Kanıt:** Silme/temizleme metotları var; oyun kodunda bunları çağıran ölüm/merge bağlantısı bulunamadı. Ölüm çoğunlukla pasifleştirme yapıyor, merge Destroy çağırıyor; sayaçlar liste uzunluğunu döndürüyor.

**Risk:** Aktif birim sayısı ile kayıtlı toplam karışır; uzun oturumlarda pasif nesneler ve silinmiş referanslar birikir.

**Yapılacak:** Aktif/kayıtlı/ölü durumlarını ayırmak, yaşam döngüsünde listeleri güncellemek; havuzlama eklenirse yeniden başlatma sözleşmesini kurmak.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** Kule ölümü (`Tower.HandleDeath`), kule geri dönüşümü (`ActionAreaController.RecycleTower`), kule merge (`GameManager.MergeTowers`) ve düşman ölümü (`GameManager.HandleEnemyDeath`, `EnemyVisualController.FinishDeath`) akışları `GameFactory.RemoveTower` / `RemoveEnemy` ile bağlandı. `GameFactory.CleanupDestroyedObjects()` ölü ve pasif nesneleri de temizleyecek şekilde güncellendi; `RegisterTower` tekrar kayıt koruması eklendi ve `Tower.Initialize` olay aboneliği idempotent hale getirildi. Test durumu: `B12_FactoryLifecycle_RemovesUnitsOnTowerDeathRecycleAndEnemyDeath` geçti.

### B13 — Slot doluluk kuralları iki yerde farklı — P2

**Kanıt:** `GameManager.IsSlotEmpty`, Tower yoksa bile çocuk nesne bulunmasını dolu sayıyor. `GameFactory.IsSlotEmpty`, Tower olmayan dekoratif çocukları boş kabul ediyor.

**Yapılacak:** Tek bir slot bileşeni ve ortak doluluk kaynağı kullanmak. Slot kimliği, alan türü ve dolu birim referansı buradan yönetilmeli.

**Kabul ölçütü:** Seçim çerçevesi veya efekt eklenmesi boş slota kule üretimini engellememeli.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `GameFactory.GetOccupyingTower` ve `GameFactory.IsSlotEmptyShared` tek ortak kaynak olarak tanımlandı; hem `GameManager.IsSlotEmpty` hem `GameFactory.IsSlotEmpty` hem de `GameFactory.GetTowerAtSlot` bu kuralı kullanıyor. Dekoratif alt objeler (seçim çerçevesi, VFX, ikon) ve pasif/ölü kuleler slotu bloke etmiyor. Test durumu: `B13_SlotOccupancy_DecorativeChildrenAndDeadTowers_DoNotBlockSlot_InBothManagerAndFactory` geçti.

### B14 — Giriş başlatma ve UI işlem kilidi tutarlı değil — P2

**Kanıt:** Başlatılmakta olan servis için `InitializeAsync` tamamlanmayı beklemek yerine true dönebiliyor. Başarılı giriş işlenirken kayıt yüklenmeden önce buton kilidi kaldırılıyor. Servisin Firebase olay aboneliği için açık kapatma/Dispose akışı yok.

**Risk:** Paralel çağrılar başlatılmamış servise erişebilir; kayıt yüklenirken tekrar giriş başlatılabilir; yeniden kurulumlarda olay abonelikleri birikebilir.

**Yapılacak:** Paylaşılan tek initialization Task, iptal/ömür yönetimi, giriş+kayıt+sahne hazırlığı bitene kadar işlem kilidi.

**Güncelleme (6 Aralık 2026 — Tamamlandı, Kabul Testleri Geçti):** `IAuthenticationService` (`IDisposable` + `IsInitialized` + `CancellationToken` destekli `InitializeAsync`), `FirebaseAuthenticationService` (lock korumalı tek `_sharedInitTask`, hata/iptal sonrası yeniden deneme sıfırlaması, `Dispose()` ile `_auth.StateChanged` aboneliği temizliği), `AuthenticationManager` (paralel çağrılarda aynı `_sharedInitTask` paylaşımı, `Shutdown()`/`OnDestroy()` ömür temizliği, `SetAuthenticationService` DI desteği) ve `AuthenticationUIController` (`ProcessSignInFlowAsync` ile kayıt yükleme ve `TransitionToGame` bitene kadar `_isProcessing` + buton kilidi) güncellendi. Test durumu: `B14_AuthenticationManager_ConcurrentInitialize_SharesSingleTask_AndDisposesCleanly` ve `B14_AuthenticationUIController_KeepsButtonsLocked_UntilSaveLoadAndTransitionComplete` geçti.

### B15 — Şifreleme ve zaman koruması sınırlı — P2

**Kanıt:** AES anahtar/IV kaynağa sabit yazılmış, her kayıt için aynı IV kullanılıyor; ayrı bütünlük doğrulaması yok. Zaman servisi çevrimdışı durumda cihaz saatine dönüyor.

**Yapılacak:** Kayıt bütünlüğü ve hata raporlamasını güçlendirmek; ihtiyaç varsa güvenli anahtar saklama kullanmak; ödül/ekonomi otoritesini ayrıca tasarlamak. İnternet zamanı yardımcı sinyal olarak değerlendirilip “tam hile önleme” diye belgelenmemeli.

**Güncelleme (6 Aralık 2026 — Şifreleme Bütünlüğü ve Zaman Koruması Güçlendirildi):** `AesEncryptor` her kayıtta rastgele 16-byte IV ve ayrı türetilmiş anahtarlarla `V2:` AES-256-CBC + HMAC-SHA256 (Encrypt-then-MAC, sabit zamanlı MAC karşılaştırması) formatına yükseltildi; eski V1 sabit-IV kayıtlar geriye dönük uyumlu okunmaya devam ediyor. `WorldTimeApiProvider` için 3 sn `request.timeout` ve `DateTimeKind.Utc` invariant ayrıştırma eklendi; yardımcı sinyal olarak kullanılıyor. Not: Üretim aşamasında anahtar saklama/sunucu otoritesi ayrı yayın güvenliği adımı olarak korunur.

### B16 — Platform ve dağıtım hazırlığı eksik — P1, mobil hedefleniyorsa

**Kanıt:** Firebase derleme sembolü yalnızca Standalone için var; genel build sahne listesi boş. Projede build profile varlığına dair dosya bulunamadı.

**Yapılacak:** Hedef platformu kesinleştirmek, sahne listesini ve platform koşullarını ayarlamak, gerçek cihazda ilk açılış/giriş/kayıt testi yapmak. Harici servis güvenlik kuralları ve sağlayıcı yapılandırmaları ayrıca kontrol edilmeli.

**Sınır:** Canlı Firebase kurallarının güvenli veya güvensiz olduğu bu incelemeden çıkarılamaz; kuralların repo içindeki sürümlenmiş karşılığı bulunamadı.

**Güncelleme (4 Aralık 2026 — Kısmi / Doğrulama bekliyor):** `ProjectSettings/EditorBuildSettings.asset` sahne listesine `Assets/Scenes/Trail.unity` eklendi. Hedef mobil platform (`FIREBASE_ENABLED`) ve gerçek cihaz build doğrulaması açık (bkz. `YOL_HARITASI_VE_BUYUME_PLANI.md` Aşama 1 Madde 6).

**Güncelleme (6 Aralık 2026 — İlk Mobil Test Build'i Tamamlandı):** `ProjectSettings/ProjectSettings.asset` içinde `Android` ve `iPhone` hedeflerine `FIREBASE_ENABLED` derleme sembolü ile `com.sortaxz.game` (`google-services.json` / `GoogleService-Info.plist` ile uyumlu) paket kimliği tanımlandı. `BuildTools.BuildAndroidTest` ile Android Development test APK'sı (`Builds/Android/MergeShooter_Test.apk`, ~51 MB, 158.0 sn) hatasız üretildi; yayın mağaza imzalaması ve sosyal SDK'lar Aşama 5 Madde 18'de tamamlanacaktır.

## 6. Henüz tamamlanmamış ürün özellikleri

| Özellik | Mevcut temel | Eksik iş | Öncelik |
|---|---|---|---|
| Oyun durum yönetimi | Start ve spawn coroutine'leri | Hazırlık, oynuyor, duraklatıldı, kazandı, kaybetti, yeniden başlat durumları | P1 |
| Bölüm kazanma | Tüm düşmanların üretildiği olayı var | Üretim tamamlandı + yaşayan düşman kalmadı kontrolü | P1 |
| Kaybetme koşulu | Kule ölümü var | Üs canı/kaçan düşman/son kule kuralının seçilmesi ve sonucu | P1 |
| Dalga sistemi | Zamanlı birim üretimi var | Dalga kimliği, geçiş, zorluk eğrisi, boss turu, duraklama/devam | P1 |
| Ekonomi | Para alanı, maliyet ve ödül verileri var | Kazanma/harcama işlemleri ve kalıcı HUD | P1 |
| Kule satın alma | Üretim metotları var | Fiyat, bakiye, boş slot ve işlem sonucu yönetimi | P1 |
| Kayıttan oyun kurma | PlayerData.Towers var | Benzersiz birim kimliği, slot, tier, upgrade ve bölüm restore | P0 |
| Upgrade ekranı | Görsel pencere ve kontrolcü var | Seçili kule, önizleme, fiyat, satın alma bağlantısı | P1 |
| Mağaza | Görsel öğeler ve enum var | Ürün kataloğu, teslimat, işlem doğrulama; gerçek para varsa ayrı kapsam | P2 |
| Ayarlar | Veri alanları ve enum var | Müzik/ses/titreşim tercihlerini uygulayan sistem | P2 |
| Ses | Ayar modeli var | AudioManager, mixer, müzik ve olay sesleri; taramada ses dosyası bulunamadı | P2 |
| Öğretici | Sürükleme mekanikleri var | İlk kule, aktif alan, merge ve satın alma öğretimi | P2 |
| Sosyal giriş | Credential metotları var | Sağlayıcı SDK token akışı, cihaz ayarı, hata/iptal UX'i | P2 |
| Analitik | Firebase Analytics kütüphanesi var | Oyun olayları, ölçüm planı ve kod çağrıları | P2 |
| Hata izleme | Debug.Log kullanımı var | Yapılandırılmış hata kaydı ve cihaz hata raporu | P2 |
| Test/CI | Modüler sınıflar var | Kritik kural testleri, Play Mode akışları ve build doğrulaması | P1 |

**Tasarım kararı gerekenler:** Kuleler savaş sırasında birleştirilebilir mi? Birleştirme mevcut canı tam yeniler mi? Upgrade bonusları üst tier'a aktarılır mı? Bölüm tekrarında alan sıfırlanır mı? Hazırlık alanı tamamen güvenli mi? Oyuncu çevrimdışı ilk açılış yapabilir mi? Bu kararlar mevcut koddan kesin ürün kuralı olarak çıkarılamıyor.

## 7. Dokümantasyon ile uygulama arasındaki farklar

| Dokümantasyon anlatımı | Mevcut kodun gösterdiği | Gerekli düzeltme |
|---|---|---|
| Ölümde ödüller işleniyor | Yalnızca log yazılıyor | Ekonomi entegrasyonu yapılana kadar “ödül verisi/logu” denmeli |
| Atomik kayıt, eski verinin bozulması imkânsız | File.Copy ve sınırlı yedek kurtarma | Garanti ifadesi kaldırılmalı, test edilmiş koşullar yazılmalı |
| Buluttan güncel kayıt yükleniyor | Yerel varlık önkoşulu ve sürüm karşılaştırmasız overwrite | Kaynak seçimi ve çakışma davranışı açıklanmalı |
| Zaman hilesi koruması | Çevrimdışı cihaz saati fallback'i | Sınırlı zaman doğrulama olarak anlatılmalı |
| İki kuleyi merge etmek her zaman %5–15 DPS avantajı verir | Denge tablosundaki bazı üst seviyeler iki alt kulenin toplamının altında | Veri/formül/amaç birlikte yeniden dengelenmeli |
| Düşman menzile gelince duruyor | Hedef ataması/koordinasyonu eksik | Kontrolcü yeteneği ile bağlı oyun davranışı ayrılmalı |
| Yalnızca aktif alan kuleleri savaşır | Prefablarda seçenek kapalı | Ürün kararıyla prefablar aynı hale getirilmeli |

**Denge örneği:** Mevcut tablodaki yaklaşık değerlerle Tier 7→8 oranı `1177 / (2 × 620.3) ≈ 0.95`; Tier 9→10 oranı `4513.5 / (2 × 2296.8) ≈ 0.98`. Bu karşılaştırma, aynı tablonun “her seviyede %5–15 avantaj” iddiasını desteklemiyor. Ayrıca gerçek savaş süresi; ilk atış zamanı, zırh, blok, hareket ve menzil nedeniyle basit DPS tablosundan farklı olabilir.

Kaynaklar: [BALANCE_README](BALANCE_README.md), [GELISTIRMELER](GELISTIRMELER.md), [SaveSystem README](Assets/Scripts/SaveSystem/README.md).

## 8. Yapılabilecek geliştirmeler

Bu bölümdeki maddeler mevcut hataların onarımından sonra değerlendirilecek seçeneklerdir; tamamı ilk sürüm için gerekli değildir.

### 8.1 Oynanış derinliği

- Kule rollerini yalnızca DPS değil alan hasarı, yavaşlatma, zırh delme ve destek olarak ayırmak.
- `ApplySlow` altyapısını gerçek bir kule yeteneğine bağlamak.
- Düşman rollerine davranış eklemek: kalkan yönü, kısa hızlanma, iyileştiren destek veya boss fazları.
- Hat seçimi ve hedef önceliği seçenekleri: en yakın, en güçlü, savunma hattına en yakın.
- Dalga aralarında kısa hazırlık evresi; oyuncunun merge ve yerleşim kararına zaman tanımak.
- Başarısız bölüm sonrası anlaşılır geri bildirim: kaçan düşman, kalan üs canı, yapılan hasar.

### 8.2 Kullanılabilirlik ve görsel geri bildirim

- Geçerli slot, birleştirilebilir kule ve dolu alan vurgusu.
- Maksimum seviyede merge engeli için açık mesaj.
- Upgrade öncesi/sonrası stat ve fiyat karşılaştırması.
- Altın kazanımı, ıskalama, blok ve kritik olaylar için kısa görsel bildirim.
- Can/mermi/doldurma durumunun anlaşılır gösterimi.
- Güvenli ekran alanı, farklı oranlar ve küçük ekran okunabilirliği.
- Hareket/efekt yoğunluğu ve titreşim tercihleri.

### 8.3 Teknik sürdürülebilirlik

- `Slot` bileşeni ile isim tabanlı arama bağımlılığını azaltmak.
- Katalog verilerini spawn planından ayırmak: kule tanımı ayrı, bölümde ne zaman doğacağı ayrı olsun.
- Şablon kimliğini birim örneği kimliğinden ayırmak. Aynı `tower_01` değerinden üretilen kuleler kayıtta benzersiz kimlik taşımalı.
- `GameManager` içindeki slot, spawn ve merge sorumluluklarını ihtiyaç oldukça ayırmak.
- Factory ve manager'da yinelenen slot çözümleme kurallarını birleştirmek.
- `MemberwiseClone` ile paylaşılan iç referansların değişmez tutulması veya gerektiğinde derin kopyalanması. Özellikle upgrade konfigürasyonu referansları dikkate alınmalı.
- Sahne/prefab/veri doğrulayıcısı: eksik prefab, geçersiz tier, eksik script, hatalı slot ve eksik provider bağlantılarını editörde raporlamak.
- Bağımlılık sürümlerini yeniden üretilebilir biçimde sabitlemek; manifestte hareketli `#main` kullanan Unity MCP bağımlılığını değerlendirmek.

### 8.4 Performans

- Önce cihaz üzerinde ölçüm; sonra hedef bulma sıklığı ve fizik sorgularını düzenlemek.
- Her kare yeni dizi üreten overlap sorgularının yoğun dalgalarda etkisini ölçmek.
- Düşman, mermi ve ölüm efektleri için gerektiğinde nesne havuzu.
- UI can barı ve Canvas yenileme maliyetini ölçmek.
- Runtime materyal üretimi, uzun oturumda nesne sayısı ve bellek artışını izlemek.
- Geliştirme loglarını yayın sürümünde azaltmak.

### 8.5 Uzun vadeli ürün seçenekleri

Görevler, günlük ödüller, başarımlar, koleksiyon, kozmetik, çevrimdışı gelir ve liderlik tablosu eklenebilir. Bunlar mevcut kapsamın zorunlu eksikleri değildir. Temel döngü ve ekonomi ölçülmeden eklenmeleri kapsamı büyütür. Gerçek para satın alma veya reklam kararı verilirse teslimat doğrulama, tekrar deneme ve cihaz platform akışları ayrı iş paketi olmalı.

## 9. Önerilen uygulama sırası *(Güncel Yürütme Sırası İçin Bkz. `YOL_HARITASI_VE_BUYUME_PLANI.md`)*

### Aşama A — Güvenilir teknik temel

**İşler:** B01–B04 kayıt güvenilirliği; B05 güvenli merge; B06–B09 savaş/spawn/alan tutarlılığı; B16 hedef platform kurulumu.

**Bağımlılık:** Oyun koordinatı ve aktif alan kuralı önce karara bağlanmalı. Kayıt şemasına geçmeden birim/slot kimlikleri belirlenmeli.

**Çıkış ölçütü:** Bir kule ve bir düşmanla tekrar edilebilir karşılaşma; güvenli son seviye merge reddi; yeni cihazda bulut restore; çevrimdışı yerel kayıt; temiz hedef platform build'i.

### Aşama B — Tam oynanabilir bölüm

**İşler:** Oyun durum yönetimi, kazanma/kaybetme, dalga takibi, ekonomi, kule satın alma, upgrade UI, yeniden başlatma, sahne kayıt/restore.

**Bağımlılık:** Aşama A'daki sağlık/ölüm/kimlik kuralları ve kayıt işlemleri.

**Çıkış ölçütü:** Oyuncu giriş yapıp kule alabilir, yerleştirip birleştirebilir, bölüm kazanabilir/kaybedebilir; kapatıp açınca tanımlanan ilerleme korunur.

### Aşama C — Kullanıcı deneyimi ve içerik

**İşler:** Öğretici, sesler, ayarlar, hata geri bildirimi, farklı dalgalar, rol bazlı denge, ekran uyumluluğu.

**Çıkış ölçütü:** Oyunu ilk kez açan kişi dışarıdan açıklama olmadan ilk bölümü oynayabilmeli; farklı ekranlarda etkileşim ve okunabilirlik korunmalı.

### Aşama D — Yayına hazırlık

**İşler:** Gerekli sosyal girişler, analitik olayları, hata izleme, uzun oturum/performans testleri, veri çakışma testleri, servis erişim kuralları doğrulaması ve dağıtım süreci.

**Çıkış ölçütü:** Hedef cihaz test matrisi tamamlanmış, bilinen kritik hatalar kapatılmış, kayıt kurtarma doğrulanmış ve dağıtım çıktısı tekrar üretilebilir olmalı.

Süre tahmini verilmedi: Hedef platform, son ürün kuralları ve Play Mode bulguları netleşmeden takvim güvenilir olmaz.

## 10. Doğrulama ve kabul testleri

Bu testler **önerilen plan**dır; bu rapor kapsamında çalıştırılmadı.

| Test | Beklenen sonuç |
|---|---|
| İlk kurulum, kayıt yok | Hata vermeden tanımlı başlangıç verisi oluşturulur |
| Yeni cihaz, bulutta kayıt var | Yerel dosya önkoşulu olmadan doğru hesap verisi gelir |
| Çevrimdışı oynama ve yeniden bağlanma | Yerel ilerleme kaybolmaz; senkronizasyon sonucu görünür |
| A/B hesap değiştirme | Kule ve para verileri birbirine karışmaz |
| Bozuk ana kayıt, sağlam yedek | Yedek doğrulanarak kurtarılır |
| Yükleme sırasında pause/çıkış | Null hatası veya boş kayıtla üzerine yazma olmaz |
| Hızlı arka arkaya kayıt | Geçici dosya çakışması ve eski verinin sona yazılması olmaz |
| Aynı tier merge | Tek doğru üst seviye kule; bir slot boşalır |
| Maksimum tier merge | Kuleler korunur, açıklayıcı ret gösterilir |
| Eksik üst tier prefab | İşlem geri alınır, eski kuleler kalır |
| Farklı tier sürükleme | Tanımlı kurala göre swap; yanlış merge olmaz |
| Ekran dışına bırakma | Kule eski slotuna döner, raycast/collider durumu düzelir |
| Hazırlık/aktif alan geçişi | Ateş ve hedef olma kuralları tutarlı uygulanır |
| Düşmanın hedefe yaklaşması | Menzilde durur, saldırır; hedef ölünce devam eder |
| Son düşman öldürme | Üretim de bittiyse bölüm bir kez tamamlanır |
| Son düşman yalnızca üretildi | Bölüm erken kazanılmış sayılmaz |
| Aynı ölüm olayının tekrarı | Ödül tek kez verilir |
| Yetersiz bakiye upgrade | Stat ve para değişmez |
| Kayıt yükleyip kule restore | Tier, slot, upgrade ve ürün kararına göre can korunur |
| Fiziksel mermi atanması | Çarpışmada tek hasar, süresi bitince temizlenme |
| Farklı ekran oranları | Menzil, hız ve sürükleme hedefleri tutarlı |
| 15–30 dakikalık oturum | Pasif/silinmiş nesne birikimi ve sürekli bellek artışı izlenir |
| Hedef mobil build | Firebase, giriş, kayıt ve sahne başlangıcı gerçek cihazda çalışır |

Önce merge kuralları, ekonomi işlemleri ve kayıt kaynak seçimi için küçük odaklı testler; ardından gerçek sahnede Play Mode senaryoları önerilir. Sadece mevcut uygulamayı tekrar eden testler yerine veri kaybı ve işlem sınırlarını sınayan testler seçilmeli.

## 11. İnceleme sınırları ve açık kalan doğrulamalar

- Derleme sonucu ve mevcut Unity Console durumu incelenmedi; proje için “hatasız derleniyor” sonucu çıkarılmadı.
- Sahnede görünen son görsel düzen ekran görüntüsü üzerinden değerlendirilmedi.
- Prefab override'larının çalışma anındaki tüm etkileri test edilmedi.
- Firebase konsolunun provider ayarları, erişim kuralları ve mevcut bulut verileri okunmadı.
- Cihaz performansı, gerçek atış mesafesi ve dalga zorluğu ölçülmedi.
- Git çalışma alanında mevcut, commit edilmemiş değişiklikler var; rapor bunları da kapsayan anlık dosya durumunu anlatıyor.
- Önceki geliştirme günlüğündeki “tamamlandı”, “%100 uyumlu” gibi ifadeler test kanıtı olarak kabul edilmedi.

## 12. Sonraki iş için somut başlangıç paketi

İlk uygulama paketi şu beş sonuçla sınırlandırılabilir:

Bu liste hedef sonuçları tarif eder. Uygulama sırasında izlenecek sıra, iş takibi ve tamamlanma kuralları aşağıdaki 13. bölümde açıklanmıştır.

1. Bir ortak koordinat ve aktif slot kuralı seçilip tek kule/tek düşman karşılaşması doğrulansın.
2. Düşman hareketi ile hedef/saldırı durumu bağlansın.
3. Birleştirme işlemi maksimum tier ve üretim hatalarına karşı korunsun.
4. Yeni cihaz bulut yüklemesi ve kapanıştan bağımsız yerel kayıt düzelsin.
5. Para/ödül, benzersiz kule kimliği ve slot yerleşimi kayıt modeline bağlansın.

Bu paket tamamlandıktan sonra kazanma/kaybetme ve bölüm ilerlemesi üzerine kurulacak çalışmaların temeli daha güvenilir olacaktır.

## 13. Bu rapora göre nasıl ilerlenmeli?

Bu doküman bir defada uygulanacak toplu değişiklik listesi olarak kullanılmamalı. Her çalışma oturumunda sınırları belli bir iş seçilmeli, mevcut sorun yeniden doğrulanmalı, düzeltme uygulanmalı ve ilgili kabul ölçütü kontrol edilmelidir. Bir sonraki iş, öncekinin sonucu ve bağımlılıkları dikkate alınarak seçilmelidir.

Rapordaki bulgular inceleme tarihindeki dosyaları anlatır. Çalışmaya başlamadan önce ilgili kod ve prefab yeniden okunmalıdır. Sonradan düzeltilmiş bir sorun için tekrar değişiklik yapmak yerine, düzeltme doğrulanıp takip durumu güncellenmelidir.

### 13.1 İlk çalışma oturumu: başlangıç durumunu sabitleme

1. Mevcut Git değişikliklerini incele; kullanıcıya ait değişiklikleri koru. İnceleme öncesinden kalan değişikliklerle yeni çalışmanın kapsamını ayır.
2. Unity sürümünü ve hedef platformu kaydet. Hedef platform henüz belirlenmediyse platforma özel işleri bekleyen karar olarak işaretle; bağımsız oyun kuralları üzerinde çalışmaya devam et.
3. Projeyi açıp derleme hatalarını kontrol et. Derleme hatası varsa önce ilgili engeli gider; çalışmayan projede yeni özellik geliştirmeye geçme.
4. `Trail` sahnesindeki güncel `GameplayData`, prefab ayarları ve ekran bağlantılarını doğrula. Rapor hazırlanırken asset değişikliği görüldüğünden sayıları sabit varsayma.
5. Ayrı bir test senaryosunda bir kule ve bir düşman kullanarak başlangıç davranışını kaydet: üretim konumu, hareket, ilk hedef seçimi, hasar ve ölüm.
6. Test için değiştirilen sahne/veri ayarlarını belirle. Deneme ayarlarının ana oyun içeriğine yanlışlıkla taşınmasını önle.

**Oturum çıktısı:** Derleme durumu, kullanılan sahne/veri, gözlenen hatalar ve ilk seçilen iş. Bu aşama tamamlanmadan rapordaki hiçbir madde otomatik olarak “doğrulandı” sayılmaz.

### 13.2 Kodlamadan önce netleştirilecek oyun kuralları

Aşağıdaki kararları kısa bir karar kaydına yaz. Karar bekleyen özellik dışında bağımsız işler sürdürülebilir.

| Karar | Neyi etkiler? | Karar verilene kadar yapılabilecek iş |
|---|---|---|
| Hedef platform ve ekran yönü | Firebase, build, giriş ve ekran uyumu | Genel merge ve kayıt kaynak seçimi kontrolleri |
| Hazırlık alanı güvenli mi? | Kule ateşi, düşman hedefi ve slot türleri | Mevcut slotların kimliklendirilmesi |
| Ortak savaş koordinatı ne? | Menzil, hız, spawn ve görsel dönüşüm | Tek karşılaşmada mevcut mesafelerin ölçülmesi |
| Birleştirme can/upgrade değerlerini nasıl taşır? | Merge sonucu ve ekonomi dengesi | Maksimum tier ve eksik prefab koruması |
| Kaybetme koşulu ne? | Üs canı, kaçan düşman veya son kule ölümü | Genel oyun durumları ve olay akışı taslağı |
| Oyundan çıkınca hangi ilerleme korunur? | Kayıt şeması ve restore | Hesap ayrımı, güvenli yerel yazma ve hata durumları |

Karar kaydı şu bilgileri içermeli: **karar, gerekçe, etkilenen işler, tarih ve durum**. Önerilen bir davranış, ürün kararı verilmeden uygulanmış özellik gibi yazılmamalıdır.

### 13.3 Uygulama sırası ve iş paketleri

9. bölüm genel aşamaları gösterir. Aşağıdaki sıra bu aşamaları günlük geliştirme işlerine böler. Kayıt testlerinde gerçek oyuncu verisi yerine test hesabı ve ayrı test kayıtları kullanılmalıdır.

| Sıra / İş | Yapılacak çalışma | Bağımlılık | Tamamlanma kanıtı |
|---|---|---|---|
| İ00 — Başlangıç doğrulaması | Derleme, güncel sahne, tek karşılaşma ve platform durumunu kaydet | Yok | Tekrarlanabilir başlangıç senaryosu |
| İ01 — Kayıt kaybını önleme | B01–B04: bulut okuma önkoşulu, hesap ayrımı, yerel yazma, yedek kurtarma ve kayıt sıralaması | İ00 | Yeni cihaz, çevrimdışı kayıt, bozuk dosya ve hesap geçişi testleri |
| İ02 — Savaş ve slot kuralları | B06, B08, B09, B13: ortak koordinat, aktif alan, spawn ve tek doluluk kuralı | İ00 ve ilgili oyun kararları | İki ekran oranında aynı karşılaşma ve doğru slot davranışı |
| İ03 — Düşman ve birim yaşam döngüsü | B07, B12: hedefe yaklaşma/durma/devam, ölüm ve factory takibi | İ02 | Hedef ölümü sonrası hareket ve doğru aktif birim sayısı |
| İ04 — Güvenli birleştirme | B05: doğrulama, üst tier çözümü, başarısızlıkta mevcut kuleleri koruma | İ02; can/upgrade aktarım kararı | Normal, son tier ve eksik asset merge testleri |
| İ05 — Ekonomi işlemleri | B10: ödül, bakiye, satın alma ve upgrade işlemleri | İ03, İ04 | Tek ödül, yetersiz bakiye ve başarısız işlemde geri alma testleri |
| İ06 — Sahneyi kaydetme ve geri kurma | Birim kimliği, slot, tier, upgrade ve gerekli ilerlemeyi modele bağla | İ01–İ05 | Kapat/aç sonrasında beklenen alan ve bakiye |
| İ07 — Tam bölüm akışı | Hazırlık, savaş, kazanma/kaybetme, yeniden başlatma ve dalga geçişi | İ03, İ05, İ06 | Başından sonuna oynanan ve yeniden başlatılan bölüm |
| İ08 — Arayüz ve kullanım | Satın alma/upgrade ekranı, durum bildirimleri, öğretici, ses ve ayarlar | İ05–İ07 | İlk kez oynayan kişinin temel işlemleri tamamlaması |
| İ09 — Platform ve servis tamamlama | B14–B16, gerekli sosyal girişler, Firebase ve cihaz doğrulaması | Platform kararı; ilgili temel akışlar | Hedef cihazda giriş, oyun ve kayıt senaryosu |
| İ10 — Performans ve yayın doğrulaması | Uzun oturum, ölçüm, kritik testlerin tekrarı ve dağıtım doğrulaması | İ07–İ09 | Belgelenmiş test sonuçları ve tekrar üretilebilir build |

**Sıra uygulama notları:** İ01, veri kaybı riski nedeniyle ilk onarım paketidir; henüz sahnedeki tüm veriyi kayda bağlamayı kapsamaz. Bu bağlantı İ06'da yapılır. İ09'un platform ayarları ve ilk deneme build'i İ00 sırasında erkenden kontrol edilmelidir; bütün cihaz sorunları son aşamaya bırakılmamalıdır. B11'deki fiziksel mermi yolu yalnızca gerçek mermi kullanılacaksa İ03 sonrasında ayrı iş olarak açılmalıdır.

### 13.4 Her işte uygulanacak çalışma döngüsü

1. **İşi tanımla:** Tek bir sonuç seç. Örneğin “kayıt sistemini düzelt” yerine “yerel dosyası olmayan hesap buluttan yüklenebilsin” yaz.
2. **Sorunu doğrula:** İlgili B numarasındaki kodu ve güncel ayarları kontrol et. Hata yeniden üretilemiyorsa koşulları ve belirsizliği kaydet.
3. **Kabul ölçütünü belirle:** Değişiklikten önce beklenen davranışı yaz. Başarı yoluyla birlikte en az ilgili hata/sınır durumunu belirt.
4. **Kapsamı sınırla:** Değişecek dosyaları ve etkilenecek sistemleri belirle. Gerekmedikçe aynı işte geniş mimari dönüşüm veya yeni içerik ekleme.
5. **Uygula:** Kod ile prefab/veri ayarlarını birlikte ele al. Yeni davranışın mevcut sahnede gerçekten kullanılan yola bağlı olduğunu kontrol et.
6. **Doğrula:** Önce derleme, ardından işe uygun odaklı test veya Play Mode senaryosu. Cihaz/servis bağımlı davranışları uygun ortamda ayrıca doğrula.
7. **Yan etkileri kontrol et:** Yalnızca etkilenen komşu akışları dene. Örneğin merge değiştiyse drag, swap, slot sayısı ve kayıt kimliğini kontrol et.
8. **Belgele ve devret:** Sonucu, test ortamını, kalan sınırlamayı ve sonraki işi takip kaydına yaz. Doğrulanamayan kısmı açık bırak.

Bir test başarısız olursa sonraki özelliğe geçmeden sebebi ayır: uygulama hatası, test verisi, sahne bağlantısı veya harici servis. Engellenen işin bağımlıları bekletilmeli; bağımsız işler sürdürülebilir. Sırf kod yazılmış olduğu için iş tamamlandı sayılmamalıdır.

### 13.5 İş takibi nasıl tutulmalı?

Her B bulgusu ve İ iş paketi için şu durumlardan biri kullanılmalıdır:

| Durum | Kullanım |
|---|---|
| Açık | Henüz yeniden incelenmedi veya uygulanmadı |
| İnceleniyor | Güncel kod ve tekrar üretme koşulları kontrol ediliyor |
| Uygulanıyor | Kapsam belli, değişiklik yapılıyor |
| Doğrulama bekliyor | Değişiklik var; gerekli test/cihaz kontrolü tamamlanmadı |
| Engelli | Somut bir karar, erişim veya bağımlılık bekleniyor; sebep yazılmalı |
| Tamamlandı | Kabul ölçütleri geçti ve dokümantasyon güncellendi |
| Kapsam dışı | Ürün kararıyla uygulanmayacak; gerekçe yazılmalı |

**Başlangıç durumu:** Bu rehberin eklenmesi hiçbir uygulama işini tamamlamaz. Bu dokümanda ayrıca test kanıtıyla güncellenmemiş bütün işler açık kabul edilir.

Aşağıdaki şablon her yeni iş için kopyalanabilir:

```text
İş kimliği ve başlığı:
İlgili bulgular / iş paketi:
Durum:
Sorumlu:
Son güncelleme tarihi:
Amaç ve beklenen davranış:
Bağımlılıklar / bekleyen kararlar:
Değiştirilen dosyalar:
Kabul ölçütleri:
Yapılan doğrulama ve ortamı:
Sonuç / test kanıtı:
Kalan risk veya engel:
Sonraki somut adım:
İlgili commit veya değişiklik kaydı (varsa):
```

İlerlemeyi yalnızca dosya veya satır sayısıyla ölçme. Tamamlanan kabul ölçütlerini ve kapanan riskleri esas al. Test yapılmadıysa “başarılı” yerine “doğrulama bekliyor” yaz.

### 13.6 Bir iş ne zaman tamamlanmış sayılır?

- Beklenen davranış ilgili gerçek akışta çalışıyor.
- Kritik sınır ve başarısızlık senaryoları kontrol edilmiş.
- İlgili kod derleniyor; prefab/sahne bağlantıları doğrulanmış.
- Kayıt değiştiyse eski veriyle uyumluluk veya migration davranışı açıklanmış.
- Testin nerede yapıldığı belli: kod testi, Unity Play Mode, cihaz veya canlı/test servisi.
- Başka bir geliştiricinin işi tekrar doğrulayabileceği kısa adımlar kaydedilmiş.
- Yeni bir sistem veya büyük özellik oluşturulduysa sistem README'si ve `GENERAL_USAGE_README.md`, `.agents/rules/documentation_workflow.md` kuralına göre oluşturulmuş/güncellenmiş.
- İlgili değişiklik `GELISTIRMELER.md` içine gerçek sonuç ve sınırlamalarıyla işlenmiş.

Bu maddeler arasında uygulanamayan bir doğrulama varsa nedeni yazılmalı ve ilgili kapsam tamamlandı olarak kapatılmamalıdır. Örneğin editörde giriş çalışması, Android girişinin doğrulandığı anlamına gelmez.

### 13.7 Bu rapor geliştikçe nasıl güncellenmeli?

İlk inceleme bulguları tarihsel dayanak olarak korunmalı; düzelen bulgular sessizce silinmemelidir. İlgili B başlığının altına **durum, düzeltme tarihi, değişen dosyalar ve test sonucu** eklenmelidir. Önceki tespit yanlışsa neden yanlış olduğu açıkça düzeltilmelidir.

Yeni bir eksik tespit edilirse mevcut numaraları değiştirmeden B17 ve devamıyla ekle. Yeni işin hangi aşamayı etkilediğini belirt. Oyun kararı değiştiğinde yalnızca yeni not eklemekle yetinme; özellik tablosu, bağımlılık sırası ve kabul testlerini de aynı karara göre güncelle.

Her çalışma oturumunun sonunda kısa bir devir notu bırak: **ne tamamlandı, ne doğrulanamadı, hangi karar bekleniyor ve sıradaki tek somut iş ne?** Böylece sonraki oturum aynı incelemeyi baştan yapmak zorunda kalmadan devam edebilir.

**Önerilen ilk uygulama:** İ00 ile güncel başlangıç durumunu doğrula; ardından İ01 içindeki B01 yeni cihaz bulut yükleme sorununu tek başına ele al. Bu davranış testle doğrulandıktan sonra hesap ayrımı ve güvenli yerel kayıt işlerine geç.

### 13.8 Oturum Devir Notu (4 Aralık 2026)

- **Tamamlanan (Doğrulama bekliyor):** B01 (`DefaultSaveSystem.cs`), B03 (`SaveManager.cs`) ve B16 sahne listesi (`EditorBuildSettings.asset`) güncellendi; tüm teknik bulgular ve büyüme/gelir aşamaları tek sıralı planda [`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md) dosyasına eşleştirildi.
- **Doğrulanamayan:** Unity derlemesi, çalışma alanındaki ekonomi/upgrade değişikliklerinin Play Mode testi, `MergeShooterAcceptanceTests` (29/29) yeniden koşusu ve cihaz build'i henüz yapılmadı.
- **Bekleyen karar:** İlk yayın hedef platformu (Android / iOS) ve `FIREBASE_ENABLED` platform kapsamı.
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` Aşama 1 — Madde 1 (`İ00`): Unity'de derleme ve kabul testlerini çalıştırıp mevcut çalışma alanını doğrula ve commit'le.

### 13.9 Yeni Özellik Genişleme Kapsamı ve Plan Senkronizasyonu (4 Aralık 2026)

- **Eklenen Kapsam:** Oyunu basitlikten çıkarıp türdeki rakiplerden ayrıştırmak amacıyla önerilen 13 yeni özellik (Çift katmanlı ve yenilgide sıfırlanan Savaş Altını ekonomisi, Seviyeye entegre dinamik slot artma/azalma, Ücretli bot gönderme ve taktik slot yönetimi, Özel yetenek kartları, Seviye 10+ imza bot dalgaları, Rütbe sistemi ve rütbeye özel silahlar, Silah Atölyesi ve atölye silahıyla oyuna başlama, Hibrit Ordu/Asker sekmesi, Silah Skinleri ve Oto Yükseltme) detaylı uygunluk ve mimari analiziyle [`YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md`](YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md) dosyasına yazıldı.
- **Mevcut Planlarla Uyum:** Bu rapordaki tüm teknik bulgular (`B01–B16`, `İ00–İ10`) ve öncelik sırası korunmuştur; yeni özellikler mevcut Aşama 1–5 sırasını bozmadan [`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md) Bölüm 4 (Madde 20–29) altına ilgili faz etiketleriyle entegre edilmiştir.
- **Teknik Etki Notu:** Yeni çift katmanlı para sistemi (Madde 20), `B10` ve `İ05` ekonomi kapsamını genişletir (`RunGold` vs kalıcı `MetaGold`/`Gems`); Aşama 1 Madde 1 doğrulaması tamamlandıktan sonra uygulanacaktır.

### 13.10 Oturum Devir Notu (6 Aralık 2026 — Aşama 1 Madde 1 & 2)

- **Tamamlanan:**
  - **Aşama 1 — Madde 1 (`İ00`, `B01, B03, B07–B11`):** Çalışma alanı doğrulandı, 34/34 kabul testi geçti ve `cbdd078` commit'i alındı.
  - **Aşama 1 — Madde 2 (`İ01`, `B02, B04, B15`):** `PlayerData_{uid}.save` hesap ayrımı, `ISaveMetadata` + `SaveConflictResolver` (sahiplik/revizyon/UTC zaman damgası), başarısız bulut yükleme retry kuyruğu, `DiskSaveStorage` atomik `File.Replace` + `.bak` yedekten kurtarma + `quarantine/` karantina akışı, `AesEncryptor` V2 rastgele IV + HMAC-SHA256 (V1 geriye dönük uyumlu) ve `WorldTimeApiProvider` timeout/UTC düzeltmesi tamamlandı.
- **Doğrulanan Testler:** Unity batchmode EditMode üzerinde toplam **46/46 test geçti** (`MergeShooterAcceptanceTests` 34/34 + `SaveSystemResilienceTests` 12/12).
- **Doğrulanamayan:** Canlı Firebase Realtime Database + gerçek mobil cihaz (Android/iOS) testi (`FIREBASE_ENABLED`) Aşama 1 Madde 6 kapsamında yapılacaktır.
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Aşama 1 — Madde 3** (`İ04`, `B05` — Güvenli birleştirme korumaları, önerilen model: `Gemini 4 Neon (Medium)`).

### 13.11 Oturum Devir Notu (6 Aralık 2026 — Aşama 1 Madde 3)

- **Tamamlanan (`İ04`, `B05`):** `GameManager.MergeTowers` ve `CanMergeTowers` merkezi doğrulama + `MaxMergeTier = 10` + tier eşitliği + sıkı üst-tier asset kontrolü + create-before-destroy rollback garantisiyle yenilendi; `TowerMovementController.CanMergeWith` merkezileştirildi ve `Tower.HandleMerge` başarısız merge'de `SnapBackToOriginalSlot` ile kaynak kuleyi koruyacak şekilde güncellendi.
- **Doğrulanan Testler:** Unity Editor üzerinden `MergeShooterAcceptanceTests` **40/40 geçti** (6 yeni B05 kabul testi dahil: Tier 10+10, farklı tier, eksik `TowerDataSO`, eksik/geçersiz prefab, imha edilmiş/null slot, tam can + `GameFactory` temizliği).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Aşama 1 — Madde 4** (`İ02, İ03`, `B06, B12, B13` — Savaş koordinatı/ekran oranı tutarlılığı, tek slot doluluk kuralı ve Factory temizliği, önerilen model: `Gemini 4 Neon (Medium)`).

### 13.12 Oturum Devir Notu (6 Aralık 2026 — Aşama 1 Madde 4)

- **Tamamlanan (`İ02, İ03`, `B06, B12, B13`):**
  - `B06`: `CombatCoordinateSpace` ile kule/düşman menzil, mesafe ve hareket hızları ortak kök Canvas referans uzayına ve koridor yükseklik ölçeğine sabitlendi (9:16, 9:19.5, 9:20 tutarlılığı).
  - `B13`: `GameFactory.IsSlotEmptyShared` / `GetOccupyingTower` tek ortak slot doluluk kaynağı olarak `GameManager.IsSlotEmpty` ve `GameFactory.IsSlotEmpty` içinde birleştirildi.
  - `B12`: Kule ölümü, geri dönüşümü, merge ve düşman ölümü `GameFactory.RemoveTower` / `RemoveEnemy` temizliğine bağlandı; `CleanupDestroyedObjects()` pasif/ölü birimleri de temizliyor.
- **Doğrulanan Testler:** Unity Editor üzerinden `MergeShooterAcceptanceTests` **43/43 geçti** (3 yeni B06/B12/B13 kabul testi dahil).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Aşama 1 — Madde 5** (`İ06` — İlerleme ve sahne durumunu `PlayerData` ile kaydetme ve geri kurma, önerilen model: `Gemini 4 Neon (Medium)`).

### 13.13 Oturum Devir Notu (6 Aralık 2026 — Aşama 1 Madde 5)

- **Tamamlanan (`İ06`):**
  - `PlayerData` (`DataModels.cs`): `HighestUnlockedLevel`, `CurrentLevelNumber`, `LevelStars`, `PermanentUpgrades`, `BoardTowers` (`SavedBoardTowerData`) ve `RecordLevelCompletion` / `GetLevelStars` / `GetTotalStars` / `SetPermanentUpgradeLevel` metotları geriye dönük uyumlu olarak eklendi.
  - `SaveManager.cs`: `OnPlayerDataLoaded` / `OnAnyPlayerDataLoaded` olayları, `RecordLevelVictory` ve `SetPermanentUpgradeLevel` / `GetPermanentUpgradeLevel` eklendi.
  - `CurrencyManager.cs`: `SaveManager.OnAnyPlayerDataLoaded` aboneliği ve `ApplyFromPlayerData` ile açılışta/hesap değişiminde bakiye + HUD otomatik geri kurulumu bağlandı.
  - `GameManager.cs`: `CaptureBoardToPlayerData`, `RestoreBoardFromPlayerData`, `SaveBoardSnapshotToSaveManager`, `HandlePlayerDataLoaded` ve `TriggerVictory` üzerinden bölüm yıldızları, en yüksek açık seviye ve tahta kulelerinin (slot, tier, upgrade, kalkan, can) kaydı/geri kurulumu bağlandı.
- **Doğrulanan Testler:** Unity Editor üzerinden `MergeShooterAcceptanceTests` **45/45 geçti** (2 yeni `İ06` kabul testi dahil).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Aşama 1 — Madde 6** (`İ09`, `B14, B16` — Giriş kilidi ve ilk hedef platform build'i, önerilen model: `Gemini 4 Hydrogen (High)`).

### 13.14 Oturum Devir Notu (6 Aralık 2026 — Aşama 1 Madde 6 & Aşama 1 Tamamlandı)

- **Tamamlanan (`İ09`, `B14, B16`):**
  - `B14`: `IAuthenticationService`, `FirebaseAuthenticationService`, `AuthenticationManager` ve `AuthenticationUIController` tek paylaşılan `InitializeAsync` Task'ı, `IDisposable`/`Shutdown()` ömür yönetimi ve kayıt yükleme + sahne hazırlığı bitene kadar UI işlem kilidiyle güncellendi.
  - `B16`: `ProjectSettings.asset` içinde `Android` ve `iPhone` için `FIREBASE_ENABLED` ile `com.sortaxz.game` kimliği tanımlandı; `BuildTools.BuildAndroidTest` (`Builds/Android/MergeShooter_Test.apk`) başarıyla derlendi (158.0 sn).
- **Doğrulanan Testler:** Unity batchmode `EditMode` üzerinde toplam **59/59 test geçti** (`MergeShooterAcceptanceTests` 47/47 + `SaveSystemResilienceTests` 12/12). **Aşama 1 (Madde 1–6) tamamen tamamlandı.**
- **Sıradaki tek somut iş (Zorunlu Geçiş):** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Bölüm 4 — Madde 20 (`[Aşama 1.5]` Çift Katmanlı Yeni Para Sistemi)** — önerilen model: `Gemini 4 Neon (Medium)`.

### 13.15 Oturum Devir Notu (8 Aralık 2026 — Planların Birleştirilmesi & Son Durum Eşitlemesi)

- **Tamamlanan İşler (Faz 0 & Faz 1 — Adım 1–8):**
  - `Adım 7` (Çift Katmanlı Ekonomi: `RunGold` yenilgide sıfırlanır + kalıcı `MetaGold`/`Gems`) ve `Adım 8` (Upgrade Toast kapanması, sıkı altın kontrolü, görünür aktif slot drop doğrulaması, singleton koruması, kayıtlı oturum otomatik yönlendirme, Pause Menüsü + Tam Hesap Silme) kod tabanında tamamlandı.
  - Projedeki tüm planlar (`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`, `YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md`, `Docs/Merge_Shooter_Barikat_Plani.md`, `Docs/Merge_Shooter_Oyun_Tasarimi.md`, `Docs/Yayin-Plani/*`, `Docs/GameDiscovery-2026-11-05/*`, `LEVELS_100_DESIGN_PLAN.md`) [`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md) altında kesintisiz **Adım 1–32** sırasıyla birleştirildi.
- **Test Envanteri (Güncel Dosya Tespiti):** `MergeShooterAcceptanceTests.cs` içinde **54**, `SaveSystemResilienceTests.cs` içinde **13** test metodu mevcuttur (`AcceptanceTestResults.txt` 52/52 geçer sonuç kaydını içerir).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Faz 2 — Adım 9** (`Sürtünmesiz İlk Açılış (Zero-Friction First Open)` ve hazırlık akışı kararı — önerilen model: `Gemini 4 Hydrogen (Medium)`).

### 13.16 Oturum Devir Notu (11 Aralık 2026 — Faz 2 Adım 9 Tamamlandı)

- **Tamamlanan (`Faz 2 — Adım 9`):**
  - `AuthenticationManager.cs`: İlk açılışta Login duvarı olmadan otomatik Misafir oturumu (`TryRestorePreviousSessionAsync`) + ağ/Firebase yokken yerel misafir fallback (`ActivateOfflineGuestFallback`), açık çıkış/hesap silme sonrası `Auth_RequireExplicitSignIn` bayrağı ve ilk sosyal hesap bağlamada tek seferlik **+50 Elmas** ödülü (`TryGrantAccountLinkReward`) eklendi.
  - `AuthenticationUIController.cs`: Açılışta `ExplicitSignInRequired` false ise doğrudan `GamePlay` açılır; `OpenForAccountLinking()` ile Pause üzerinden sosyal hesap bağlama modu desteklenir.
  - `PauseMenuController.cs`: Misafir oturumlarında `OpenAccountLinkingFromPause` (Seviye 3+ vurgulu +50 Elmas) seçeneği eklendi.
  - `GameManager.cs`: Hazırlık evresinden savaşı anında başlatan `BeginCombatNow()` (`K01`) eklendi.
- **Doğrulanan Testler:** Unity EditMode (`unityMCP` `run_tests`) üzerinde **67/67 test geçti** (`AuthFlow_StartupRoute_ZeroFrictionGuestOnFirstOpen_AndOpensSignInAfterExplicitSignOut` ve `AuthFlow_AccountLinkReward_GrantsOneTime50Gems_AndPreventsDuplicateClaim` dahil).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Faz 2 — Adım 10** (`Etkileşimli Mikro-Öğretici (Seviye 1 & 2) ve Merge Önizleme Rehberi` — önerilen model: `Gemini 4 Hydrogen (High)`).

### 13.17 Oturum Devir Notu (11 Aralık 2026 — Faz 2 Adım 10 Tamamlandı)

- **Tamamlanan (`Faz 2 — Adım 10`, `NEW-FEATURE-003`):**
  - `GameManager.cs` & `TowerMovementController.cs`: `MergePreviewInfo`, `TryGetMergePreview`, `TryFindMergeablePair`, `TryFindFirstGridTowerAndEmptyActiveSlot`, `OnTowersMerged` ve `OnDragPreviewUpdated`/`OnDragPreviewCleared` olayları eklendi.
  - `MergePreviewController.cs`: Sürükleme sırasında üst tier + hasar artışı, Tier 10 `MAX TIER` uyarısı ve aktif koridordan çekilen kuleler için `HAT X BOŞALIR!` uyarısı bağlandı.
  - `MicroTutorialController.cs` & `DataModels.cs`: `PlayerData.TutorialCompleted`/`TutorialStep` kalıcılığıyla Seviye 1–2 el/ok animasyonlu ve atlanabilir (`Skip`) mikro-öğretici eklendi; `SetupLevelFlowUIEditor` ile `Trail.unity` sahnesine `MicroTutorialSystem` ve `MergePreviewSystem` kaydedildi.
- **Doğrulanan Testler:** Unity EditMode (`unityMCP` `run_tests`) üzerinde **70/70 test geçti** (`0` başarısız, `0` atlanan, `1.59 sn`).
- **Sıradaki tek somut iş:** `YOL_HARITASI_VE_BUYUME_PLANI.md` **Faz 2 — Adım 11** (`Görsel/İşitsel Tatmin (Game Feel, SFX/VFX, Vuruş FloatingText), Ayarlar ve Prefab Eşitleme (B08, İ08)` — önerilen model: `Gemini 4 Hydrogen (Medium)`).

### 13.18 Oturum Devir Notu (11 Aralık 2026 — Tutorial Asset Analizi ve Adım 10A Planı)

- **Tamamlanan çalışma:** `Tutorial_Assets.zip` yerel kopyasının CRC/yol, görsel, PNG, Spine JSON/atlas ve lisans kaynağı incelemesi yapıldı. Paket mevcut tutoriala görsel sunum olarak uygun bulundu. Ayrıntılı envanter, sınıf/dosya sorumlulukları, sıralı uygulama ve QA kapıları [tutorial entegrasyon planına](Docs/Tutorial_Asset_Analizi_ve_Entegrasyon_Plani.md) kaydedildi.
- **Teknik karar:** İlk teslim Type 2 el/ok/halka PNG parçaları + mevcut uGUI/TMP altyapısıdır; `MicroTutorialController` tek ilerleme otoritesi kalır. Tamamlanmış Adım 9–10 korunur; **10A → 11 → … → 32** sırası uygulanır.
- **Tamamlanan (`Faz 2 — Adım 10A` — 11 Aralık 2026):**
  - `Assets/Art/UI/Tutorial/CraftPix/`: Seçili 4 Type 2 PNG (`Hand1`, `Hand2`, `Arrow`, `Circle`) import edildi ve lisans/kaynak kaydı (`SOURCE_AND_LICENSE.md`) eklendi.
  - `TutorialPointerPresenter.cs` & `MicroTutorialOverlay.prefab`: Ortak parmak ucu pivotlu el/ok/halka sunumu, `raycastTarget = false` / `blocksRaycasts = false` katmanı ve `SkipTutorialBtn` tıklanabilirliği kuruldu.
  - `MicroTutorialController.cs` & `SetupLevelFlowUIEditor.cs` & `Trail.unity`: Sürükleme/pause sırasında yalnız işaretçi gizleme, fallback uyumu ve `Trail.unity` sahne bağlantısı tamamlandı; [`Assets/Scripts/UI/Tutorial/README.md`](Assets/Scripts/UI/Tutorial/README.md) oluşturuldu.
- **Doğrulanan Testler:** Unity EditMode (`unityMCP` `run_tests`) üzerinde **71/71 test geçti** (`Step10A_TutorialVisualPresenter_NonBlocking_DragAndPauseHiding_And_Fallback` dahil).
- **Sıradaki tek somut iş:** Ana plandaki **Faz 2 — Adım 11** (`Görsel/İşitsel Tatmin (Game Feel, SFX/VFX, Vuruş FloatingText), Ayarlar ve Prefab Eşitleme (B08, İ08)` — önerilen model: `Gemini 4 Hydrogen (Medium)`).

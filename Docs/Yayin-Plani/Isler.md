# Üretim iş listesi ve yol haritası karşılığı

[5 Kasım yol haritası](../GameDiscovery-2026-11-05/08_DEVELOPMENT_ROADMAP.md) sırası solda korunur. P0 temel güvenilirlik, P1 yayın işlevi, P2 sonraki içerik. Süreler yeni kapsam için kişi-gün hipotezi; eski 102–158 gün bütün 12 özellik içindi. Kod başlangıcı belge tesliminden sonraki aşamadır.

## İlk üç iş

### 1. Sahne ve savaş referansı — P0, 2–4 gün

**Bağımlılık:** Yok. **Oyuncu etkisi:** cihazdan doğru arena açılır ve kule/mermi davranışı ölçülebilir. **Dosyalar:** ProjectSettings/EditorBuildSettings.asset, Trail.unity, MergeShooterAcceptanceTests.cs; gerekirse EnemyCombatController, EnemyProjectile ve TowerMovementController. 

1. Mevcut dört değişikliğin diff’ini koru ve derleme/kabul sonuçlarını bu çalışma kopyası kimliğiyle kaydet. Editör 6000.4.7f1. Aktif Android build profili sahne listesini ayrıca kontrol et, Trail’i giriş olarak ekle, sahne bağımlılıklarını build log’dan doğrula. İmzalı üretim yerine cihaz test paketi yeterli.
2. Trail’de altı slot ve yolun görsel soldan sağa sırasını, transform referanslarını, 12 grid hücresini ve viewport bounds'u ölç. 16:9 ve 20:9 ekranlarda 1–6 için slot/düşman yolları ekran koordinatı eşleşmesini kanıt tablosuna yaz. Sahnedeki editör önizleme kule klonunun çalışma zamanında fazladan kule üretip üretmediğini ölç.
3. 10 varlık için kimlik, kule/düşman sayısı, gerçek üretilen prefab ve spawn zamanlarını çıkar. L01’de 2 kule, 4 düşman ve hedef zaman 1/2,5/2,5/2,5 farkını kaydet. Zamanı bu işte değiştirme. Zafer UI yokken referans manuel kazanma koşulu canlı düşman sıfır ve açık hat ≥1.
4. Mevcut 14 kabul testini ve gerçek Play Mode savaşını çalıştır. Hareket halindeki hedefe isabet, hedef yokken atış yok, boş hat ihlali, havuzdan dönen mermi temizliği, drag sonrası ateş, altıncı hat yenilgisi. 10 cihaz turunda mermi başına en fazla bir hasar, kapanan hatta görünmez hasar yok, hedef öldüğünde yeniden hedef alma. Statik inceleme bulgusunu gözlemden ayrı yaz.
5. İlk 10 kayıt için en az bir referans koşu kaydet; tamamlanamayanları spawn/menzil/sonuç gibi nedene bağla. Ölçülmüş mermi veya hizalama engeli varsa bu işte en küçük düzeltmeyi yap ve aynı testi tekrar koş. Boş build listesi doğrulanmış engeldir; launch smoke testi çıkış kapısıdır.

**Kabul:** kurulabilen build, ilk açılışta Trail, altı sıralı hat, sonuçları ve bilinen başarısızlıkları içeren log/cihaz/build tablosu. Kritik derleme, temel ateş veya giriş hatası açıkken iş 2’nin uçtan uca testi kapanmaz.

### 2. Profil, tur ve tek sonuç — P0, 7–11 gün

**Bağımlılık:** 1'in giriş ve savaş koşusu. **Oyuncu etkisi:** zafer görünür, ilerleme kaybolmaz, tekrar temiz. **Dosyalar:** GameManager, LevelManager, GameFactory, SaveSystem/Manager/SaveManager.cs, SaveSystem/Storage/DiskSaveStorage.cs, SaveSystem/Models/DataModels.cs, UIManager ve Trail.

1. SaveManager hazır olma sonucunu loading/ready/recoverable-error olarak aç. Misafir çevrimdışı profil, schemaVersion/revision/profileId, stable levelId kayıtları ve eski dosya kopyası. Dosyaya aynı dizinde geçici yaz, doğrula, atomik replace ve önceki sağlam yedek. Başarı yerel commit tamamlandığında; ağ işini bekleme. Yedek de bozuksa dondur, veri koru, yeniden dene veya açık yeni profil seçimi ver.
2. GameManager otomatik Start ile savaş başlatmasın. Ready profilden açık levelId al; Idle→Preparing→Combat→Resolved ve ayrı pause bayrağı. Başlat/tekrar/ileri ortak kurulum, önce coroutine, event aboneliği, drag/snap, mermi ve factory sahipliğini temizle, slotu sıfırla. Yeni runId üret, eski callback’leri reddet.
3. Üretim tamam ve canlı sıfır ve açık hat varsa Z; tümü kapalı veya süre bittiyse N. Son karede N önceliği; aynı tur id için yalnız bir terminal commit. Sonuç ekranı yazılıyor/yazım hatası/başarı durumlarını gösterir. Retry yeni tur, sonraki bölüm yalnız profil commit ile; tekrarda ilk ödül tekrar yok. Art arda iki komut işlemde kilitlenir.
4. Profil içinde ilk ödül + bakiye + açılma + completed run aynı atomik işlem. Abort/tur sırasında süreç ölümü önceki profile döner, tekrar seçeneği verir. Uygulama arka planda yaşıyorsa pause/resume ile kalan saat, reload ve pointer durumu korunur. Sürükleme işlemi güvenli iptal. Bulut sürüm bayrağı kapalı; eski bulut verisine dokunulmaz.
5. Test fixture'a sahte saat, depolama ve fabrika ile aynı kare son ölüm/hat yıkımı, aynı callback tekrar, yazım bitmeden process kesilmesi, bozuk birincil, legacy ve daha yeni profil, 20 retry, misafir çevrimdışı ve uygulama arka planı ekle.

**Kabul:** 20 temiz retry, her tur 1 sonuç, ilk ödül yeniden açınca çoğalmıyor, başarısız kayıtta hem veri hem yeniden deneme mevcut. Cihazda L01→L02→retry ve işlem ortası zorla kapanış kayıtları saklanır.

### 3. Tek çizelge ve tehdit eşleme — P1, 4–6 gün

**Bağımlılık:** 1’in hat eşlemesi ve 2’nin zaman/sonuç sözleşmesi. **Oyuncu etkisi:** savunma kararını önceden planlar. **Dosyalar:** GameManager, GameplayData.cs, EnemySpawnData.cs, LevelDataImporter.cs, LevelDatabaseSO.cs, Trail, yeni tehdit presenter'ı ve içerik varlıkları.

1. Release çizelgesinde explicit atSeconds, laneId, segmentId, entryId ve enemyRoleId; 1–6 harita için açık referanslar. Eski kaynak verilerini ayrı etiketle, legacy index mod davranışını test fixture’da tut. Import’tan önce öneri dosyasında geçerli 10 ID, 130 giriş kontrolü. Yanlış prefab veya süre taşması editor hata raporu üretir.
2. Sırayı savaş saatine ve değişmez entryId tie-break’e bağla. İlk görünüm ve spawner aynı plan snapshot’ından beslenir. Kapalı hat yönelmesinde yeni hedefi ikisine tek olayla duyur; uyarı için en az 2 sn, gerekiyorsa spawnı geciktir ve kalan limit kontrolünü aynı snapshot’a yaz.
3. Tehdit şeridinde tür, lane numarası/ikon ve zaman; görsel/işitsel iki işaret, renge tek başına dayanma. L01 yerleştirme ve hazır kontrolüyle ilk izciyi göster. Pause saati donunca önizleme ve spawn da donar.
4. 10 bölüm×10 sabit tekrar; üretilen sıra ve arayüz eventlerini entryId/lane/zaman üzerinden karşılaştır. 30 fps’te planlanan zamana tolerans en çok iki kare. Aynı saniyede iki düşman, kapalı lane, arka plan ve son giriş koşularını ekle.

**Kabul:** 100 koşuda kayıt farkı ve kayıp olay 0; L01 cihaz videosunda oyuncunun gösterilen hatta kuleyi koyup kazanabildiği gözlenir. Bölümler 4–10 dengesi yayın içerik işinde kapanır.

## Önceki sıradan yeni işlere

| Eski sıra / iş | Yeni öncelik ve sıra | Bağımlılık, dosya ve uygulama | Oyuncu etkisi / kabul ve test |
|---|---|---|---|
| P1-A 001 baseline | P0 #1 | Üstte | Üstte |
| P1-B 001 profil ve yaşam döngüsü | P0 #2 | Üstte | Üstte |
| P1-C 002 çizelge ve istihbarat | P1 #3 | Üstte | Üstte |
| P1-D 003 merge güvenliği/rehber | P0 #4 | #2, GameManager/TowerMovementController/GameFactory; eş tier, boş hedef ve prefab doğrula, önce geçici kule, sonra iki→bir commit; hata rollback | Hatalı drop kayıpsız; 50 başarısız deneme, iki gesture, üst tier, başarıda yalnız bir kule. |
| P2-A 004 ikmal ve ücretli upgrade | P1 #5 | #2/#4, SaveManager/Upgrade/UI; altınla iki kalıcı kit ve tur başı seçimi; stat upgrade ayrı katalog tasarımı olarak ertelenir | Fiyat açık, tek tahsil ve kit; tam dolu grid, çift dokunma, yetersiz bakiye, onarım flag’i. |
| P2-B 005 ateş disiplini | P1 #6 | #2/#3, TowerCombatController/HUD; Sürekli/Seçici, aynı ammo ve reload saati | 2 anlamlı mod; spamle ek atış yok, kit olmadan iki referans çözüm. |
| P3-A 006 eskort/modifier | P2 #11 | #3/#6, EnemyCombatController/veri; açık aura kaynağı, bitince sil ve hedef önceliğini göster | Başka türlerde taktik yeni karar; kaynak ölümünde etki sızıntısı 0, karşı hamle kaydı. |
| P3-B 007 dalga arası doktrin | P2 #12 | #2/#3/#5, GameManager ve mod veri/HUD; Intermission ve iki sidegrade uygula | Tek son sonuç; ara dalgada zafer 0 ve doktrinler birbirini kesin geçmez. |
| P4-A 008 enkaz rölesi | P1 #5 / P2 #13 | #4/#5; onarım kiti ilk dilim, enkaz düşürme ve röle GameFactory/Save ayrı sonrakinde | İlk dilim bir kez hat kurtarır; #13 50 tekrar ile bedel ve enkaz çoğaltma yok. |
| P4-B 009 boss patterni | P1 #7 | #3/#6, EnemyCombatController ve boss veri/presenter; tek mini ve büyük desen, azaltılmış kapsam ile 006 bağımlılığı kalkar | Fazlar okunur, uyarı ve hedef eşleşir; boss penceresi sınır testi ve iki çözüm. |
| P4-C 010 arşiv/ustalık/kozmetik | P1 #8 | #2/#5/#7, sonuç/UI/Save; 3 kart, 3 sabit varyant, 3 ücretsiz renk, tek satış prototipi | Ödül tekrarı 0, 6 hedefe referans; ödeme ayrı #9 ile açılır. |
| P5-A 011 sefer/deterministik RNG | P2 #14 | #3/#7/#8/#12, LevelDatabase/Save; üç durak seed/version ve checkpoint | Aynı kodda aynı schedule, üç noktada kesinti; 100 seed. |
| P5-B 012 kondansatör | P2 #15 | #4/#6/#12, TowerCombat/hasar kaynağı; bayraklı tek echo, #14 bitmeden prototip kurulabilir | Ek tetik zinciri yok; açıklamayı anlayan testçiler ve 100 RNG koşusu. |
| P6-1 hedef cihaz/ekran/build | #1 ve #10 | BuildSettings/Trail; #1 cihaz test engelini çözer, #10 üretim bütçesi | Açılış ve hedef oranlar. |
| P6-2 profil ve optimizasyon | #10 | #7/#8, ölçümden sonra UI/beam/list tahsisi düzelt | Cihaz p95 kare bütçesi, 20 retry ve bellek. |
| P6-3 hash, migration, seed ve regresyon | #2/#3/#10 ve #14 | Save, içerik manifesti, QA matrisi | Legacy/kesinti, 100 sabit çizelge; seed #14’te. |
| P6-4 son denge ve iki çözüm | #7/#10 | #3/#6, boss/veri; kazanma örnekleri ve sadeleştirme | On bölüm + üç varyant, ücretsiz çözümler. |
| P6-5 README, QA ve açık hata kapısı | #10 | Tüm yayın iş paketleri, Docs ve test raporu | P0/P1 0, kullanıcı metni gerçek build ile eşleşir. |
| Ek #9 satın alma ve ölçüm | P1, #2/#8; satış bayraklı | Shop, Billing ve olay sözleşmesi; sahiplik ledger, restore ve test kanalı | Kalıcı içerik ve iptal güvenli; 20 tekrar callback, satın alma/geri yükleme cihaz kaydı. |
| Ek #10 yayın kabulü | P0, #7/#8, satış açıksa #9 | Android build profili, ses, yerelleştirme, mağaza, destek; [QA](Test.md) | 13 içerik satırı, cihaz ve mağaza onayı, staged ramp. |

[Eski durum raporu](../../PROJE_DURUM_VE_GELISTIRME_RAPORU.md) B01–B04 → #2 yerel/#10 veya sonraki bulut kapısı, B05/B13 → #4, B06–08/B11/B12 → #1/#2 cihaz regresyonu, B09 → #3, B10 → #2/#5, B14 → #2/#10, B15 → #2 (#9 sahiplik doğrulaması ayrı), B16 → #1/#10. #7 10 kampanya satırını silah dengesiyle tamamlar, #8 üç tekrar satırını ekler. #7–#10 için 24–40 kişi-gün başlangıç rezervi, lisans ve cihaz sonuçları sonrası yeniden tahmin.

| Eski durum raporundaki sıra | Yeni karşılık ve kapsam |
|---|---|
| İ00 Başlangıç | #1; İ09’un küçük cihaz build’i daha erken gelir. |
| İ01 Kayıt kaybı | #2 yerel yazım, bulut/hesap revizyonu servis açma kapısına kalır. |
| İ02 Savaş ve slot | #1 ölçüm, #3 açık lane, #4 tek doluluk. |
| İ03 Düşman yaşam döngüsü | #1 fiziksel mermi ve hareket, #2 callback/factory temizliği. |
| İ04 Merge | #4. |
| İ05 Ekonomi | #2 sonuç, #5 kit; CurrencyManager’ı hazır profil ve tek işlemle bağla, PlayerPrefs fallback’ini profil yetkisi yapma. |
| İ06 Sahne geri kurma | #2 yaşayan süreçte devam ve süreç kaybında temiz retry. Tam tahta/dalga checkpoint’i #14 sefer işinde. |
| İ07 Tam bölüm | #2 tek sonuç ve retry, #3 dalga, #7 boss. İ05/İ06’dan önce sonuç sözleşmesi çıkarak ödül ve tur testini açar. |
| İ08 Arayüz ve kullanım | #3/#4 öğretim, #5/#8 koleksiyon, #9 mağaza, #10 ses/ayar. |
| İ09 Platform/servis | #1/#10 cihaz; Firebase sosyal giriş ve bulut servis etkinleştiğinde ayrı kimlik ve hesap testleri. |
| İ10 Performans/yayın | #10. |


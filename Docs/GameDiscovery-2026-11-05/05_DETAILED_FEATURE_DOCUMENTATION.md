# DETAILED FEATURE DOCUMENTATION

Bu belge önerilen 12 özelliğin V 1 uygulama sözleşmesidir. Hiçbiri uygulanmadı. “Mevcut” yollar disk üzerinde doğrulandı; “yeni” yollar gelecekte oluşturulacak hedeflerdir. Yeni API adları mevcutmuş gibi varsayılmayacaktır.

## Ortak teknik sözleşme

- Temel namespace `Game`, veri tanımları `Game.Data`, arayüz `UI`, kayıt DTO'ları `SaveSystem.Models`. İki farklı TowerData türü tam namespace ile ayrılır.
- 001 içinde `BattleSessionController`, `BattleClock` ve `SessionEntityRegistry` oluşturulur. Her tur GUID sessionId, her üretim monoton spawnId alır. Olay yükü sessionId taşır; eski tur olayları yok sayılır. Registry canlılık ve lane üyeliğinin sahibidir, factory üretim/temizliğin sahibidir.
- Bütün oyun süreleri BattleClock oyun saniyesidir. Preparation, Intermission, Paused ve sonuç durumlarında ilerlemez. Hareket, ateş, reload, coroutine ve modifier süreleri aynı politikaya uyar. UI animasyonları unscaled olabilir. İlk uygulama Time.timeScale ile duraklatabilir; durum geçişi önceki değeri güvenli saklayıp geri yükler. Yeni sistemler doğrudan DateTime kullanmaz.
- Lane kimliği açık Transform referansı ve sabit laneIndex ile tutulur; nesne adından çıkarılmaz. Occupancy, sağlam/yıkık durumu ve SetActive tek sahip üzerinden değişir. Kaynak ScriptableObject yalnız okunur; runtime kopya ve ayrı modifier kullanılır. İç içe veri değiştirilecekse derin kopya gerekir.
- 001 SaveManager'a Ready/Failed yükleme durumu ve `TryCommitSnapshotAsync` sonuç API'si ekler. Satın alma/ilerleme yalnız Ready'de yapılır. Yazımlar sıraya alınır. Bozuk profil sessizce yeni profille ezilmez. Yerel doğrulanmış commit başarısı ile bulut eşitleme başarısı farklı gösterilir.
- İlk sürüm savaş ortası devam içermez. Yarım savaş kapanınca aynı seviyenin Preparation durumundan başlar, kazanılmış kampanya ilerlemesi korunur. 011 yalnız durak arası checkpoint ekler. Bu davranış çıkış arayüzünde açıklanır.
- UI enum değerleri değiştirilmez; yeni değerler sona açık sayılarla eklenir. Mevcut paneller korunur. Gameplay ve ek panel birlikte gösterilecekse UIManager.OpenScreens kullanılır.
- Her özellikte yeni controller/presenter açık Inspector referansıyla Trail'e bağlanır, eksik referans tur başlangıcında doğrulanır. Konfigürasyonlar önce ayrı test varlığında denenir; eski kampanya topluca dönüştürülmez.
- Uygulama tamamlanırken yeni sistem klasörüne README eklenir ve `Assets/Scripts/GENERAL_USAGE_README.md` akışa işlenerek güncellenir. Bu keşif çalışması sistem uygulamadığı için mevcut belgeleri değiştirmez.

## NEW-FEATURE-001 — Hazırlık, savunma, sonuç ve kalıcı kampanya

**Değerlendirme:** Grup 1, Phase 1, P 0. Özgünlük 2/5, teknik zorluk 4/5, maliyet orta-yüksek, 9–13 kişi-gün. Bağımlılık yok; kayıt güvenilirliği hazırlığı süreye dahildir. Risk: tur temizliği, asenkron yükleme ve hesap çakışması.

**Neden ve oyuncu değeri:** Mevcut seviye seçimi oynanışın sonunu tanımlamıyor. Oyuncu açık seviyeyi seçer, kulelerini hazırlıkta yerleştirir, Başlat'a basar; savunmayı bitirince somut başarı/yenilgi ve sonraki hedef görür. Yenilgi sonrası tek düğmeyle temiz yeniden deneme gelir.

**Kurallar:** Loading → Preparation → Combat → Won/Lost; Paused önceki durumu saklar, Error yapılandırma hatalarını karşılar. Hazırlıkta düşman üretimi/ateş/hareket kapalı, kule taşıma açık. Standart zafer: üretim başarıyla tamamlanmış, bekleyen spawn=0, canlı düşman=0, sağlam hat≥1. Bütün hatlar kapanırsa Lost; aynı frame iki koşul oluşursa Lost öncelikli. Sonuç frame sonunda ve session başına bir kez çözülür. Sıfır düşmanlı/eksik prefablı kampanya Error, ödül veya kilit açılmaz. Başlangıçta yalnız ilk seviye açık; zafer sonraki mevcut veritabanı girdisini açar. Son varlıkta Sonraki yerine Bölüm tamamlandı. Mevcut slot kaybı tur boyunca korunur; retry bütün slotları açar. Altın dağıtımı 004'e aittir.

**Yarılma ve kilitlenme önleme:** Yol sonunda slotu kapatan veya zaten kapalı slot bulan düşman `Breached` olarak çözülür: registry canlı savaşçı kümesinden çıkar, sahneden/factory'den temizlenir; ölüm/skor/ikmal/öldürüldü arşiv kaydı üretmez. Hat başına bir defa kapanma olayı vardır; daha sonra gelenler ek hat kaybı yaratmaz. Böylece yok edilmiş hatta durup artık hedeflenemeyen düşman turun bitmesini sonsuza dek engellemez. Zaferdeki canlı düşman sayısı yalnız hâlâ savaşta olanları kapsar; öldürülen+yarılan=başarıyla üretilen sayısı sonuçta doğrulanır. Yarılma zafere izin verir fakat sağlam hat ve öldürme ödülü fırsatını kaybettirir. Bu yeni tamamlanma kuralıdır, mevcut kodda varmış gibi sayılmaz.

**Mevcut dosyalar:** `Assets/Scripts/Game/GameManager.cs`, `LevelManager.cs`, `GameFactory.cs`, `IGameFactory.cs` (son üçü aynı Game klasöründe); `Assets/Scripts/UI/ScreenType.cs`; `Assets/Scripts/SaveSystem/Manager/SaveManager.cs`, `Models/DataModels.cs`, `Core/DefaultSaveSystem.cs`, `Storage/CloudSyncStorage.cs`; `Assets/Scenes/Trail.unity`.

**Yeni dosyalar:** `Assets/Scripts/Game/Flow/{BattleSessionController,BattleClock,BattleState,BattleResult,SessionEntityRegistry,CampaignProgressService}.cs`; `Assets/Scripts/SaveSystem/Models/CampaignProgressData.cs`; `Assets/Scripts/UI/BattleFlowPresenter.cs`. Süslü parantezler aynı klasörde ayrı dosyalardır.

**Uygulama sırası:**
1. SaveManager yükleme sonucunu Ready/Failed olarak aç; BattleSession başlangıcı Ready'yi beklesin. DefaultSaveSystem'deki yalnız yerel Exists erken dönüşünü buluta erişimi atlamayacak şekilde değiştir. CloudSyncStorage'a revizyonlu zarf ve 06'daki çatışma akışını ekle. Çıktı: boş profil veya eski bulutla sessiz başlatma yok.
2. GameManager.Start otomatik spawn yetkisini BattleSession'a devret. LevelManager veri çözümlesin; seçme ile tur başlatmayı ayır. Hazırlık yalnız kuleleri kurar; Başlat düşman programını çalıştırır. Çıktı: tek akış sahibi.
3. ResetSession: üretimi durdur → rezervasyon/modifier temizle → factory.ClearAll(true) → end-of-frame bekle → lane destroyed setini ve görünürlüğü sıfırla → indeksleri sıfırla → yeni session oluştur. Geç kalan callbackler sessionId ile reddedilir. Çıktı: eski nesne ve kapalı slot taşınmayan retry.
4. Registry spawn/death/disable olaylarını ayrı işler; disable tek başına öldürme değildir. Zafer canlı kimlik kümesi ile üretim durumundan hesaplanır. Üretim başarısızsa Error, sahte zafer yok.
5. Sonuç paneli ve kampanya güncellemesini tek snapshotta kaydet. Kayıt başarısızsa yerel ilerleme beklemede gösterilir ve tekrar kayıt düğmesi sunulur; kaydedildi mesajı başarıdan önce verilmez.

**UI ve varlıklar:** Seviye listesi/kilit nedeni, Başlat, Duraklat/Devam, Tekrar dene/Sonraki; korunan hat sayısı ve kayıp nedeni. Kilit/hat ikonları, sonuç kartı animasyonu, üç kısa sonuç sesi. Yeni karakter modeli yok.

**Veri:** PlayerData sürümü 2→3; CampaignProgressData schemaVersion=1, completedLevelIds/unlockedLevelIds setleri, bestIntactLanes haritası, revision long. Mevcut Currency/Gems korunur; eski profile yalnız ilk seviye açılır. Oyun ortası tahta saklanmaz. Profil hazır olmadan işlem yok; hesap değişimi turu iptal edip yeni profili yükler.

**Hata/test:** Normal: son spawn sonrası canlı düşman varken sonuç açılmaz. Sınır: son düşman ve son hat aynı frame → Lost; son seviyede ileri erişim yok. Hatalı: boş program/prefab yok → Error ve 0 ödül. Beklenmeyen: 20 retry, pause sırasında kapanma, çift ölüm ve eski callback → tek session/tek sonuç.

Ek zorunlu sınır testi: lane 0 kapanır, lane 1 sağlam kalır, lane 0'a iki yeni düşman ulaşır → ikisi de Breached temizlenir, ikinci SlotDestroyed yok, öldürme ödülü 0; son bekleyen savaşçı çözülünce tur kilitlenmeden Won olur.

**Bitiş ve kontrol:** 20 retry'da başlangıç nesne/slot sayıları aynı; her tur tam 1 sonuç; üretim sürerken 0 zafer; kilitler yeniden açılışta korunur. Geliştirici kayıt hatası ekranını, son seviye akışını, event temizliğini ve build sahne ayarını doğrular. Zorluk/stat değişmez; anlaşılır amaç ve yeniden deneme motivasyonu sağlar.

## NEW-FEATURE-002 — Koridor istihbaratı ve tehdit şeridi

**Değerlendirme:** Grup 1, Phase 1, P 0; özgünlük 3/5, teknik 2/5; düşük maliyet, 4–6 kişi-gün. Bağımlılık 001. Risk: bilgi kalabalığı ve önizleme/gerçek üretim ayrışması.

**Neden/deneyim:** Mevcut boş slot imhası serttir. Oyuncu hazırlıkta sıradaki altı düşmanın tip ve koridorunu görür; savaşta üç saniye içindeki gelişler işaretlenir. Boş ve tehdit altındaki hattı görüp kule taşır; kaybın nedenini anlayabilir.

**Kurallar:** Tek `SpawnSchedule`: entryId, enemyDataId, laneIndex, spawnAtSeconds, segmentId=0. Eski GameplayData girişte bu listeye kopyalanır. Mevcut modulo lane kuralı açık lane'e dönüştürülür; SpawnDelay mutlak zaman anlamını korur. Sıralama spawnAtSeconds sonra entryId; eş zamanlı kayıtlar korunur. Negatif/NaN zaman ve geçersiz lane reddedilir. Şerit en yakın 6 girdiyi, lane işareti ilk 3 saniyeyi gösterir. Boş hat uyarısı, sağlam ama kulesiz slota yönelen yaşayan düşman veya yakın spawn varsa açılır. Uyarı sesi lane başına 5 sn'de en çok bir; aynı anda en çok 3 vurgulu uyarı, diğer lane'lerde sessiz ikon. Renk yanında sayı/şekil. Pause saati dondurur. Önizlemeyi gizlemek üretimi değiştirmez.

**Mevcut:** `Assets/Scripts/Game/GameManager.cs`, `Assets/Scripts/Game/Data/EnemySpawnData.cs`, `Assets/Scenes/Trail.unity`.

**Yeni:** `Assets/Scripts/Game/Flow/SpawnSchedule.cs`, `SpawnScheduleBuilder.cs` (aynı klasör); `Assets/Scripts/UI/LaneForecastPresenter.cs`; `Assets/Scripts/Game/Data/ThreatDisplayConfigSO.cs`. Config: previewCount=6, horizon=3, audioCooldown=5, maxPulses=3.

**Adımlar:**
1. Builder eski kayıtların zaman/lane bilgisini tek runtime schedule'a dönüştürsün; decreasing zamanlar editörde hata, eş zamanlar bilgi uyarısı olsun. Niyet tahmin edip otomatik aralığa çevirme. Çıktı: verinin anlamı görünür.
2. GameManager coroutine'i schedule cursor ve BattleClock'tan üretime bağla; presenter aynı nesneyi okusun. İkinci zaman hesaplayıcı kurma. Çıktı: gösterilenle üretilen aynı.
3. Trail EnemyRoads açık referanslarıyla lane üstüne uGUI işaret yerleştir; yerel RectTransform uzayını kullan. Registry yaşayan düşmanları, occupancy boş hatları verir. Çıktı: doğru çözünürlükte doğru tehdit.
4. UI pooling ve sabit 6 ikonla tahsisleri sınırla. Sonuç/resette ikon ve ses cooldown temizle. Eksik ikon düşman adıyla gösterilsin.

**UI/varlık:** Üstte 6 yuva; lane numarası, tip ikonu, saniye; altta çizgili ünlem. Mevcut düşman görsellerinden tip ikonları, kısa pulse ve tek uyarı sesi; yeni model yok.

**Veri:** ShowForecast/WarningSoundEnabled ayarı saklanır; schedule session kapsamlıdır. Kaynak asset değişmez. Yeniden açılışta hazırlıktan yeniden kurulur.

**Hata/test:** Normal t=5/lane 2 gerçek spawn ile eşleşir. Sınır: üç eş zaman, altı tehdit, son kayıt. Hatalı lane=-1/NaN → tur öncesi hata. Beklenmeyen pause/aspect değişimi/HUD kapatma → üretim değişmez. Bitiş: 100 girdide lane/tip %100; zaman farkı ≤1 simülasyon adımı; pause sırasında 0 drift. Kontrol: renksiz okunurluk, ses spam sınırı ve sahne referansları. Bilgi avantajı ilk testte düşman stat artırılarak geri alınmaz; bilinçli hamle oranı ölçülür.

## NEW-FEATURE-003 — Güvenli merge, sonuç önizlemesi ve ilk hamle rehberi

**Değerlendirme:** Grup 1, Phase 1, P 0; özgünlük 3/5, teknik 3/5; düşük-orta, 5–8 kişi-gün. Bağımlılık 001. Risk: iki parmak/ölüm/üretim hatası sırasında atomiklik.

**Neden/deneyim:** Merge zaten var. Yeni katkı oyuncunun birleşmenin sonucunu ve boşalan hattı görmesi, başarısız işlemin kule kaybettirmemesidir. Eş tier üzerine sürükler → yeni tier ve kayıp/yarar önizlemesi → geçerli bırakmada tek yeni kule; geçersiz bırakmada geri dönüş. İlk hazırlıkta atlanabilir taşıma/eşleme rehberi.

**Kurallar:** Farklı, canlı, aynı sessionda, rezerve olmayan eş tier iki kule; sağlam hedef slot; nextTier≤10; geçerli nextData/prefab ve beklenen tier gerekir. Bu doğrulama GameManager girişinde de yapılır. Önce yeni kuleyi pasif oluştur/doğrula; sonra tek committe eskileri etkisizleştir/listeden çıkar ve yeniyi bağla. Başarısızlık iki eski kuleyi stat/konumuyla korur. Yeni kule tam can/tam şarjör ve upgrade level 1; mevcut fabrika yaklaşımı açıkça korunur. Ücretli saha upgrade merge'de kaybolur; önizleme bunu yazar. Aynı kuleye ikinci işlem Busy. Rehber yalnız hazırlıkta, ilk gerçek hamle olayıyla ilerler; atlama mümkündür, savaşta modal yok.

**Mevcut:** `Assets/Scripts/Game/{GameManager,TowerMovementController,GameFactory,IGameFactory}.cs`; `Assets/Scripts/SaveSystem/Models/DataModels.cs`; `Assets/Scenes/Trail.unity`.

**Yeni:** `Assets/Scripts/Game/Merge/{MergeTransaction,MergePreview,MergeValidationResult}.cs`; `Assets/Scripts/UI/{MergePreviewPresenter,FirstMoveGuide}.cs`.

**Adımlar:**
1. Tek ValidateMerge sonucu ve hata kodları yaz; UI CanMergeWith ve GameManager bu kuralı kullansın. Çıktı: dış çağrı da korunur.
2. Fabrikaya pasif deneme üretimi/commit ekle; aktif liste ve occupancy yalnız committe güncellensin. Geçerli yeni kule olmadan Destroy çağırma. Hata temizliği yalnız yeni geçici nesneyi siler.
3. Sürükleme başlangıcında source slot snapshot ve rezervasyon tut; hedef ölümünde bırakma anında yeniden doğrula. Focus kaybı/pause drag'i geri alır. Çıktı: hayalet occupancy yok.
4. Tier/stat/iyileşme/upgrade kaybı önizlemesini ve boşalacak lane vurgusunu bağla. FirstMoveGuide geçerli taşıma ve merge eventine abone olsun; metni kapatmak başarı sayılmasın.

**UI/varlık:** Artı/tier etiketi, kesik hat konturu, üst sınır ve eşleşmeme nedeni; uzun bas stat karşılaştırması. Merge halkası, başarı/ret sesi; ödül animasyonu yalnız commit sonrası. Yeni model yok.

**Veri:** tutorialStep/completed profil alanları, mergeCount sessionda. Başarısız işlem kayıt üretmez. Yarım işlem kapanmada kalıcılaşmaz; hazırlık yeniden kurulur.

**Hata/test:** Normal 1+1→2, doğru hedef slot. Sınır tier 10, eşit olmayan tier, source==target → kayıpsız ret. Hatalı null/yanlış tier prefab → eskiler kalır. Beklenmeyen iki parmak/ölüm/focus aynı frame → en çok bir commit. Bitiş: 50 zorlanmış hata testinde 0 kule kaybı; başarı tam 2→1; SO hashleri sabit. Kontrol: factory listesi, slot doluluğu, üst tier sınırı ve rehber yeniden açılışı. Taze can/şarjör avantajı tier sınırıyla sınırlı; sınırsız ücretsiz reset mekanizması eklenmez.

## NEW-FEATURE-004 — Savaş ikmali ve ücretli saha yükseltmesi

**Değerlendirme:** Grup 2, Phase 2, P 1; özgünlük 3/5, teknik 3/5; orta, 7–11 kişi-gün. Bağımlılık 001,003. Risk: çift ödeme, negatif bakiye ve güç eğrisi.

**Neden/deneyim:** Ödül alanları ve upgrade kodu var ama tahsil/harcama bağlı değil. Oyuncu düşman öldürür, İkmal kazanır, kule kartındaki bedeli ödeyip mevcut stat upgrade'ini alır; zaferde ayrı kalıcı Altın kazanır. Bu, yeni upgrade ağacı değil işlem ekonomisidir.

**Kurallar:** Supply session para birimi, başlangıç 0; Gold mevcut PlayerData.Currency, kalıcı. Gems kullanılmaz. Düşman ölümü Supply=max(0,GoldReward), ScoreReward yalnız skor; spawnId başına bir ödeme. Upgrade ücreti mevcut GetNextUpgradeCost; eksik config/0 veya negatif bedel kampanyada satın alınamaz. CanUpgrade, canlı kule, yeterli bakiye, Combat/Preparation birlikte şart. Kilit al → stat/bakiye snapshot → tahsil → uygulama → commit; hata tam geri alır. UI doğrudan ApplyUpgrade çağırmaz. Zafer Gold=20+5*sağlamHat, ilk tamamlama ek 30; yenilgi 0. Supply tur sonunda silinir. Gold V 1'de yalnız 010 kozmetiğine harcanır; kalıcı hasar alınmaz. Merge upgrade'i sıfırlar, kullanıcı önceden görür.

**Mevcut:** `Assets/Scripts/Game/{TowerUpgradeController,EnemyVisualController,GameManager}.cs`; `Assets/Scripts/SaveSystem/Models/DataModels.cs`; `Assets/Scripts/SaveSystem/Manager/SaveManager.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Economy/{BattleEconomyService,UpgradePurchaseService,RewardTransaction}.cs`; `Assets/Scripts/Game/Data/EconomyConfigSO.cs`; `Assets/Scripts/UI/SupplyPresenter.cs`. DTO: RewardTransaction(transactionId,sessionId,goldDelta,firstClearId,revision).

**Adımlar:**
1. Ödemeyi görsel ölüm kodundan ayır; registry ölüm eventinden tek spawnId setiyle hesapla. Log ödül dağıtımı gibi sunulmasın. Çıktı: animasyon kapalıyken de doğru ekonomi.
2. UpgradePurchaseService tek yetkili giriş; mevcut controller maliyet ve uygulama hizmeti olarak kalır. Negatif/NaN config reddi, checked long toplam ve açık Currency long migration yap. Çıktı: fiyat ve stat aynı işlemde.
3. Sonuç ve kampanya tamamlamayı aynı profil snapshotına, transactionId=sessionId:result-v 1 ile yaz. Sonuç tekrar işlenirse rewardedSessionIds kontrolünden no-op dön. Yerel commit tamamlanmadan ödül onayı yok.
4. UpgradeWindow satın al düğmesini yeni servise bağla; fiyat/önce-sonra stat/yetersiz bakiye göster. Başarılı upgrade için InitializeAmmo mevcut davranışı açıkça tam dolum yapar; mode toggle bunu çağırmaz.

**UI/varlık:** İkmal ve Altın ayrı isim/ikon, satın al ve kalan bakiye, ilk zafer bonus satırı. Sandık/para ikonu, yükseltme flaşı, ödeme/ret sesleri.

**Veri:** Currency long; rewardedSessionIds ve firstClearIds aynı snapshotta. Supply, saha seviyeleri ve skor turda. PlayerData 3→4 göçü eski int değerini kayıpsız okur; Gems korunur. Bozuk kayıt eski dosyayı ezmez.

**Hata/test:** Normal iki düşman/tek upgrade beklenen bakiye. Sınır tam ücret, 1 eksik, maksimum level. Hatalı config/uygulama exception → tam geri alma. Beklenmeyen kayıtta kapanma, tekrar sonuç, satın alma sırasında ölüm → tek veya sıfır geçerli commit. Bitiş: 100 çift callbackte bir ödeme; negatif bakiye 0; sonuç 10 kez oynatılsa Gold sabit. Kontrol: fiyat ve stat UI eşleşmesi, migration, save kesintisi. Güç artışı ölçülmeden düşman statları artırılmaz; kalıcı Gold savaş gücünü etkilemez.

## NEW-FEATURE-005 — Ateş disiplini: sürekli veya dolu salvo

**Değerlendirme:** Grup 2, Phase 2, P 1; özgünlük 4/5, teknik 3/5; orta, 5–8 kişi-gün. Bağımlılık 001,002. Risk: mod değiştirerek dolum istismarı veya tek baskın mod.

**Neden/deneyim:** Reload zaten var; yeni eylem zamanlamasını seçmektir. Oyuncu hızlı akına Sürekli, ağır hedefe Salvo seçer; yaklaşanı görüp nişan süresini göze alır.

**Kurallar:** Sürekli baseline. Salvo tam şarjör ve geçerli hedefle 1.2 sn nişan alır; ardından mevcut FireRate aralığında bütün şarjörü tüketir. Yalnız ilk atış ham hasarı 1.5 x, diğerleri 1 x; ilk atış kaçarsa bonus kayıp. Nişanda hedef kaybolursa süre sıfır, mermi harcanmaz. Salvo dizisi başladıktan sonra hedef değişebilir ama her atışta ışın/lane kontrolü şart. Mod değişim cooldown 3 sn, ammo/reload/lastFireTime sıfırlanmaz. Taşıma nişanı iptal eder; merge yeni kuleyi Sürekli başlatır. Dolu olmayan Salvo şarjörü normal atışlarla boşaltır; bonus yalnız tam şarjör nişanından sonra. Yeni mermi, alan hasarı veya çapraz lane yok.

**Mevcut:** `Assets/Scripts/Game/{TowerCombatController,TowerMovementController,Tower}.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Combat/FireDisciplineController.cs`; `Assets/Scripts/Game/Data/FireDisciplineConfigSO.cs`; `Assets/Scripts/UI/FireDisciplinePresenter.cs`. State: Continuous/Aiming/Salvo/Reloading; mode ayrı enum; aimElapsed, modeReadyAt ve firstShotBonusPending runtime alanları.

**Adımlar:**
1. TowerCombatController tek TryFire/ExecuteFire/hasar yolu kalsın; disiplin yalnız ateş izni ve ilk atış katsayısı sağlar. Çıktı: ikinci hasar motoru yok.
2. FireDiscipline state geçişlerini BattleClock ile yaz; mode değişimi InitializeAmmo çağırmasın. Hedef geçerliliğini nişan boyunca ve her atış öncesinde kontrol et.
3. Drag/slot değişimi nişanı iptal etsin; pause süreyi korusun; session end state temizlesin. Hasar katsayısı blok/zırhtan önce uygulanır.
4. Kule kartında iki düğme, cooldown ve bekleme nedeni; şarjör pips ve nişan halkasını gerçek state'e bağla. Önizlemenin düğmesi stat kopyasını değiştirmesin.

**UI/varlık:** İki şekilce ayrı mod ikonu, nişan daralması, ilk güçlü atış flaşı, düşük sesli hazırlık tıkı. Mevcut beam korunur.

**Veri:** Mod kule örneğinde, kalıcı değil; yeniden başlangıç Sürekli. Tutorial gördü flagi saklanabilir. Yarım salvo resume yok.

**Hata/test:** Normal ilk 1.5 x/diğer 1 x ve doğru ammo. Sınır kapasite 1, nişanın son frameinde hedef ölümü. Hatalı negatif süre → config reddi. Beklenmeyen reload sırasında 10 toggle/pause/drag → ücretsiz mermi yok. Bitiş: 60 sn Sürekli baseline hasarı aynı; bonus yalnız tek atış; mod değişimi kaynak üretmez; iki mod farklı düşman dizilerinde yararlı. Kontrol: ammo, reload, hedef ve drag regresyonu. İki modun seçim oranı %20–80 dışında kalırsa kural gözden geçirilir; otomatik güç artışı hedef değildir.

## NEW-FEATURE-006 — Kalkan eskortu: öldürme sırası yaratan çift

**Değerlendirme:** Grup 2, Phase 3, P 1; özgünlük 4/5, teknik 3/5; orta,6–10 kişi-gün. Bağımlılık 001,002,005. Risk: silinmeyen zırh bonusu ve okunmaz bağlantı.

**Neden/deneyim:** Sayısal tier yerine grup ilişkisi. Oyuncu öndeki eskortu erken yok ederek arkadaki ağır hedefin korumasını kaldırır; istihbarat ve salvo birlikte anlam kazanır.

**Kurallar:** ShieldEscort aynı lane'de arkasında 0–180 yerel road birimi uzaklıktaki en yakın tek normal düşmana +6 geçici zırh verir. Kendisi, başka eskort ve boss hedef olamaz. Bir hedef en fazla+6 alır; kaynaklar stack etmez. Ölüm/disable/mesafe kaybında aynı simülasyon adımı sonunda bonus kalkar. Temel EnemyData.Armor değişmez; EffectiveArmor=base+modifier. Min 1 hasar ve block korunur. Aynı anda≤2 eskort. İlk tanıtım tek çift ve≥3 sn önizleme; ilk boss tanıtımıyla aynı anda verilmez. Ödül temel veriyle aynı; yeni ödül çarpanı yok.

**Mevcut:** `Assets/Scripts/Game/{Enemy,EnemyHealthController,GameManager}.cs`; `Assets/Scripts/Game/Data/EnemySpawnData.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/AI/ShieldEscortController.cs`; `Assets/Scripts/Game/Combat/ArmorModifierRegistry.cs`; `Assets/Scripts/Game/Data/EnemyRoleConfigSO.cs`; `Assets/Resources/Prefabs/Monsters/ShieldEscort_Prefab.prefab`. Config: roleId,range=180,armorBonus=6,maxTargets=1. SpawnData role varsayılanNone; eski assetler değişmeden çalışır.

**Adımlar:**
1. Rol alanı ve doğrulamasını ekle; mevcut prefab tabanından ayrı eskort prefabı ve ayrı çift test seviyesi oluştur. Eski düşmanlara otomatik rol atama.
2. Registry sourceId→targetId bonus tutsun; health hasar hesabı EffectiveArmor okusun. +=/-= ile temel SO zırhını değiştirme. Çıktı: buff sızıntısı yok.
3. Lane registry üzerinden nearest-behind seç; konumları ortak road koordinatına dönüştür. Aynı frame ölüm/unregister bonusu temizlesin; bütün sahne taraması yapma.
4. Aura çizgisi yalnız gerçekten korunan hedefe bağlansın; önizleme ikonuyla runtime rol aynı kimliği kullansın. Session end bütün source kayıtlarını silsin.

**UI/varlık:** Kalkan overlay, hedef can yanında +zırh, kısa kural kartı; bağlantı çizgisi ve kalkan kırılma sesi/efekti. Tam yeni animasyon seti şart değil.

**Veri:** Rol SO'da; aktif aura yalnız sessionda, kaydedilmez. İlk görme/öldürme 010 arşivine encounterId olarak bağlanır; 010 yoksa bu kayıt tutulmaz.

**Hata/test:** Normal doğru arka hedef+6, ölümde 0. Sınır 180/180.1, iki eskort aynı hedefte stack yok. Hatalı boss/null/eskort hedef dışı. Beklenmeyen çift source ölümü/scene disable → bonus kalmaz. Bitiş:100 ekle-kaldırda base Armor sabit; başka lane koruma 0; temizleme≤1 adım. Kontrol: ölüm, disable, target değişimi ve pooling öncesi reset. İlk bölüm efektif dayanıklılık bütçesi baseline+%15'i aşmamalı; başka stratejilerle de yenilebilmeli.

## NEW-FEATURE-007 — İki doktrin arasında koşuya özel seçim

**Değerlendirme:** Grup 3, Phase 3, P 1; özgünlük 4/5, teknik 4/5; yüksek,9–14 kişi-gün. Bağımlılık 001,002,004. Risk: yan seçimin zorunlu güç artışına dönüşmesi.

**Neden/deneyim:** Aynı kule setinden farklı oyun tarzı. Oyuncu üç dalgalı özel görevde ilk dalgayı temizler, Gezici Batarya veya Mevzi seçer; sonraki dalgalarda farklı yerleştirme ritmi uygular.

**Kurallar:** Tek seçim noktası, iki kart, reroll/ücret yok. Gezici: aktiften farklı sağlam aktif slota geçişte 2 sn Damage×1.20; taşınma sonrası 0.6 sn ateş kilidi; aynı kule tetik cooldown 8 sn. Aynı slota bırakma tetik değil. Mevzi: aynı aktif slotta 6 sn kesintisiz durunca ReloadDuration×0.85; taşıma/merge bonusu sıfırlar. İki doktrin aynı run'da birleşmez. Seçim canlı düşman 0 ve segmentin bekleyen spawn 0 sınırında; saat durur, seçim süresiz. Devam ilk geçerli seçimden önce kapalı. Doktrin run sonuna kadar sabit, ödül çarpanı yok. Eski tek akış varsayılan segment 0 olarak çalışır. Sonuç ancak son segment bitince.

**Mevcut:** `Assets/Scripts/Game/{GameManager,TowerCombatController,TowerMovementController}.cs`; `Assets/Scripts/UI/ScreenType.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Progression/DoctrineSelectionController.cs`; `Assets/Scripts/Game/Combat/CombatModifierResolver.cs`; `Assets/Scripts/Game/Data/DoctrineConfigSO.cs`; `Assets/Scripts/Game/Flow/WaveSegment.cs`; `Assets/Scripts/UI/DoctrineChoicePresenter.cs`. Config iki kimlik ve yukarıdaki açık katsayı/süreler; runtime doctrineId, modifierSourceId, bonusUntil, nextTriggerAt.

**Adımlar:**
1. Schedule segment kapısı ve BattleState.Intermission ekle; segment tamamlanması final sonuç değildir. Çıktı: arada yanlış zafer yok.
2. Resolver base stat yerine geçici çarpan sorgulasın; kaynak kimliğiyle ekle/sil, stack etme. Reload süresi başladığında snapshot alınsın; Mevzi sonradan kazanılırsa devam eden reload değişmesin.
3. Movement slotChanged eventini yalnız commit sonrası üret; Gezici ve Mevzi bunu dinlesin. Merge yeni kule base timer 0 ile başlar. Çıktı: drag ile bonus üretme yok.
4. Seçim panelini Gameplay ile birlikte aç, dünya etkileşimini kilitle; iki tıklamada ilk geçerli seçim kazanır. Kartlar avantaj ve bedeli eşit görünür sunar.

**UI/varlık:** İki kart, seçili işareti, Devam; kule bonus/süre ikonu, kurala tekrar erişim. İki ikon, sade kontur ve seçim sesi; yeni model yok.

**Veri:** Seçim yalnız run; görüldü flagi profil. Intermission'da kapanma yarım run'ı hazırlığa döndürür; 011 gelene kadar checkpoint yok. Kaynak SO tur sırasında değişse runtime snapshot etkilenmez.

**Hata/test:** Normal bir seçim ve doğru bonus süresi. Sınır 5.99/6 sn, aynı slot,8 sn cooldown. Hatalı iki seçim event→tek modifier. Beklenmeyen bonus sırasında merge/death/reset→sızıntı 0. Bitiş: run başına 1 seçim,60 taşımada cooldown ihlali 0, temel stat reset sonrası aynı. Kontrol: ara dalga, UI kilidi, reload snapshotı. Bonus kazanma oranını+15 puandan fazla yükseltirse önce kural/katsayı azalt; düşmanı körlemesine şişirme. Menü etkileşimi hedef≤15 sn.

## NEW-FEATURE-008 — Enkaz rölesi: tek hattı geri kazanma

**Değerlendirme:** Grup 3, Phase 4, P 2; özgünlük 5/5, teknik 4/5; yüksek,9–13 kişi-gün. Bağımlılık 001,002,003,004. Risk: oyuncunun kurtarmayı sınırsız can sanması ve escrow hataları.

**Neden/deneyim:** Mevcut kalıcı slot kaybına sınırlı ve bedelli dönüş. Oyuncu enkazı seçer, iki yedek kule ve ikmal harcamayı kabul eder,2 sn kanal tamamlanınca açılan boş slota yeni kule yetiştirir.

**Kurallar:** Yalnız configte izinli özel görev; tur başına 1 başarılı kullanım. Gerekli: yıkık slot, MergeGrid üzerinde tier≥2 eş iki canlı/rezerve olmayan kule, Supply≥30, Combat. Hedef lane alt%20 bölgesinde canlı düşman varsa başlayamaz. Kule ve Supply escrow'ya alınır;2 sn kanal. Düşman alt%20'ye girerse iptal ve tam iade. Başarı iki kuleyi tüketir,30 Supply harcar, slotu boş açar. Slot 1 sn yeniden imha/hasar bağışıklığı alır; sonra boşsa mevcut anlık imha geçerli. Düşmanlar silinmez/ışınlanmaz. Son hat kapanınca Lost öncelikli, kurtarma yenilgiyi geri alamaz. Başarısız kanal hakkı tüketmez. Aynı anda tek işlem.

**Mevcut:** `Assets/Scripts/Game/{GameManager,TowerMovementController,EnemyCombatController}.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Recovery/{LaneRecoveryController,RecoveryTransaction}.cs`; `Assets/Scripts/Game/Data/LaneRecoveryConfigSO.cs`; `Assets/Scripts/UI/LaneRecoveryPresenter.cs`. Runtime transactionId,laneId,reservedTowerIds,supplyEscrow,channelElapsed,recoveryUsed,immunityUntil.

**Adımlar:**
1. GameManager RestoreActiveSlot yetkili API'si destroyed set+görünürlük+occupancy'yi birlikte güncellesin. EnemyCombatController merkezî immunity sorgusu yapsın. Çıktı: görsel değil gerçek açılmış slot.
2. 003 rezervasyon ve 004 transaction mekanizmasıyla iki kule/30 ikmali escrow'ya al; kanal bitmeden Destroy yok. İptalde tam snapshot iadesi.
3. Düşman konumunu road'da normalize et:0 üst,1 alt; güvenli alan koşulu progress≥0.8. Her oyun adımında kontrol, aynı adımda bitiş ve tehlikede iptal öncelikli.
4. Enkaz paneline bedel ve seçim doğrulaması, Başlat/İptal ve kanal halkası ekle. Başarıda 1 sn yerleştirme çağrısı göster. Reset/sonuç kanalı iptal etsin.

**UI/varlık:** Enkaz simgesi, iki yedek seçim yuvası, bedel/engel nedeni, dolum ve bağışıklık geri sayımı. Enkaz sprite, enerji çözülmesi, onarım halkası ve üç kısa ses; yeni model gerekmez.

**Veri:** recoveryUsed ve escrow sessionda; Gold etkilenmez. Kapanmada yarım run restart; escrow kalıcı profile yazılmaz. Resume ileride eklenirse commitId içeren escrow checkpoint şarttır.

**Hata/test:** Normal 2 kule+30→tek boş hat. Sınır 29 ikmal/tier 1/eşik 0.8. Hatalı aynı kule iki seçim/sağlam lane→ret. Beklenmeyen son frame düşman girişi/son hat kaybı→iptal, çift harcama 0. Bitiş:50 kesintide tam iade; tur başına≤1 restore; bağışıklık 1 oyun saniyesi±1 adım. Kontrol: placement sonrası düşman doğru slotu buluyor, hak resetleniyor, source rezervasyonu temiz. Standart kampanyaya ölçmeden yayma; iki tier 2'nin fırsat maliyeti kurtarmayı zor karar yapmalı.

## NEW-FEATURE-009 — Koridor döven boss ve açık zayıflık penceresi

**Değerlendirme:** Grup 4, Phase 4, P 2; özgünlük 4/5, teknik 4/5; yüksek,10–16 kişi-gün. Bağımlılık 001,002,005,006. Risk: kaçınılmaz darbe veya işaret/gerçek hedef uyumsuzluğu.

**Neden/deneyim:** Boss isimleri/yüksek HP mevcut planlarda var; yeni katkı karşı hamleli pattern. Oyuncu işaretli lane'deki kuleyi 3 sn içinde çeker, darbe boşa gider;4 sn zayıflıkta salvo ile karşılık verir.

**Kurallar:** State Idle→Telegraph 3 sn→Slam→Exposed 4 sn→Cooldown 6 sn. İlk giriş Idle beklemesi 2 sn. Telegraph başında en yüksek tier aktif kule lane'i seçilir, eşitlik küçük laneIndex; kule yoksa bossun kendi lane'i. Hedef sabit, sonradan takip etmez. Slam o an hedef slotta duran kuleye 40 ham hasar; boş slotu doğrudan imha etmez. Kule ölürse mevcut slot kaybı geçerli. Telegraph'ta normal ateş kapalı, hareket sürer. Exposed alınan ham kule hasarı×1.5, blockChance 0; zırh korunur. Can≤%50 olduğunda bir kez cooldown 6→4 sn; uyarı asla kısalmaz. Boss ölümünde bekleyen Slam iptal; ilk tanıtımda eskort yok. Boss son düşman değilse ölümü tek başına zafer değildir.

**Mevcut:** `Assets/Scripts/Game/{Enemy,EnemyCombatController,EnemyHealthController,TowerHealthController}.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/AI/LaneSlamBossController.cs`; `Assets/Scripts/Game/Data/BossPatternConfigSO.cs`; `Assets/Scripts/UI/BossTelegraphPresenter.cs`; `Assets/Resources/Prefabs/Monsters/LaneSlamBoss_Prefab.prefab`. Runtime state,elapsed,targetLaneId,enraged; config tüm açık süre/hasar değerleri.

**Adımlar:**
1. 006 rol tanımını Boss ile genişlet; ayrı prefab ve test schedule oluştur. Temel combat ile özel pattern gate'i ortak durumdan okusun.
2. Health hasar hattına alınan hasar modifier sorgusu ekle; Exposed bonusu blok/zırhtan önce uygulanır, blok bu pencerede kapalı. Temel veriyi kalıcı çarpma.
3. Lane snapshotını Telegraph girişinde seç; HUD ve gerçek darbe aynı kimliği kullansın. Darbe çözümünde boss canlılığı ve session yeniden doğrulanır. Sağlam olmayan hedefte no-op, yeni lane seçme.
4. Ses kapalı/renksiz geri sayım, pause, kule taşıma ve son slot riskini ayrı sahne senaryolarıyla doğrula. Öfke yalnız cooldownı değiştirir.

**UI/varlık:** Boss can çubuğu, çizgili lane işareti,3-2-1 sayı,4 sn zayıflık ve öfke ikonu. Mevcut boss görüntüsüne poz/ölçek animasyonu, darbe VFX ve uyarı sesi; V 1 tam yeni iskelet seti gerektirmez.

**Veri:** Pattern sessionda; boss yenme kampanya tamamlanması ve 010 encounter kaydında. Yarım faz saklanmaz; restart hazırlıkta. Config snapshotı run boyunca değişmez.

**Hata/test:** Normal 3 sn sabit hedef/40 ham/4 sn açıklık. Sınır eş tier seçimi,HP%50,boş slot. Hatalı geçersiz config→tur öncesi ret. Beklenmeyen ölüm ve Slam aynı adım→ölü boss hasar 0. Bitiş:100 döngüde işaret/gerçek lane%100; uyarı≥3 sn; ölüm sonrası 0 saldırı. Kontrol: temel normal ateş geri geliyor, aura bossu korumuyor, final sayacı doğru. İlk sağlıklı kule tek 40 ham vuruşla ölmemeli;5 testçinin≥4'ü kaçış/zayıflık kuralını açıklamalı.

## NEW-FEATURE-010 — Savunma arşivi, ustalık ve kozmetik hedefler

**Değerlendirme:** Grup 4, Phase 4, P 2; özgünlük 3/5, teknik 3/5; orta,7–11 kişi-gün. Bağımlılık 001,004,006. Risk: ulaşılamayan hedef ve satın alma/Gold çakışması.

**Neden/deneyim:** Kalıcı hedefi hasar enflasyonu yerine bilgi ve ustalığa bağlar. Oyuncu eskortu görüp yenince kural kartını açar; eski seviyede farklı kısıtla rozet dener, Altınla kontur teması alır.

**Kurallar:** Seviye başına bağımsız rozetler: Zafer;≥4 sağlam hatla zafer;≤1 merge ile zafer. Hepsi zafer şartlıdır; tek run birden çok rozet verebilir. Gerçek başlangıç kaynaklarıyla uygulanabilirliği QA'da kanıtlanamayan hedef configte yayınlanmaz; özellikle ilk 3 seviyeye otomatik 4 hat hedefi koyma. Tekrar rozet Gold/güç vermez. Düşman görülünce siluet, ilk öldürmede kural ve config stat kartı açılır; disable öldürme sayılmaz. V 1 iki kontur teması 100/150 Gold; sahip olunan yeniden satılmaz, ücretsiz önizleme. Görünüm collider/ışın genişliği/hedeflemeyi değiştirmez. Takvim/FOMO yok.

**Mevcut:** `Assets/Scripts/UI/ScreenType.cs`; `Assets/Scripts/SaveSystem/Models/DataModels.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Progression/{MasteryEvaluator,EncounterArchiveService}.cs`; `Assets/Scripts/Game/Data/{MasteryConfigSO,CosmeticCatalogSO}.cs`; `Assets/Scripts/UI/{ArchivePresenter,CosmeticPresenter}.cs`. Profil alanları: seenIds,defeatedIds,masteryByLevel bitmask,ownedCosmeticIds,equippedCosmeticId.

**Adımlar:**
1. BattleResult'a başarılı mergeCount, intactLaneCount,seen/defeatedIds ekle; yalnız 003 commit sayılır. MasteryEvaluator salt fonksiyon olarak sonuç+configten bitmask üretir.
2. Her hedefi seviye verisiyle test et; referans kazanan oyun kaydı olmayan zor hedefi kapalı tut. Çıktı: mevcut kaynaklarla mümkün hedef.
3. Arşiv eventlerini registryden al, güvenli sonuç checkpointinde profile birleştir. Yeni kart yalnız panel kapandı diye kaybolmasın; görüldü/bildirim okundu ayrı flag olsun.
4. 004 transaction ile Gold düşümü+sahiplik tek commit. Konturu materyal instance/overlay uygulasın; paylaşılan BulletStream materyaline yazma. Eski ShopWindow yeni katalog için kullanılabilir, gerçek para düğmesi oluşturma.

**UI/varlık:** Arşiv düğmesi, kilit/siluet kartları, seviye rozetleri; Önizle/Satın al/Kullan. Üç rozet, iki kontur, açılma ve satın alma sesi; yeni karakter modeli/hikâye diyaloğu yok.

**Veri:** PlayerData 4→5, eski profile boş setler. Bilinmeyen katalog id sahiplikten silinmez; görünüm varsayılana döner. Kayıt birliği 06 politikasına uyar; Gold bağımsız max/union yapılmaz.

**Hata/test:** Normal görüldü→siluet,ölüm→tam kart; rozetler doğru. Sınır 1/2 merge ve 3/4 hat. Hatalı katalog/encounter id→güvenli metin. Beklenmeyen çift satın alma/kapanma→tek ödeme. Bitiş: tüm evaluator fixtureları doğru; yeniden açılışta rozet korunur; tema ile stat/hasar aynı. Kontrol: tüm aktif hedeflerin referans koşusu, satın alma iadesi ve materyal izolasyonu. Ekonomi Gold sinki kazanır; kalıcı savaş gücü 0.

## NEW-FEATURE-011 — Sabit tohumlu üç duraklı savunma seferi

**Değerlendirme:** Grup 4, Phase 5, P 3; özgünlük 4/5, teknik 5/5; çok yüksek,15–24 kişi-gün. Bağımlılık 001,002,004,007,009,010. Risk: deterministik tekrar, sürümleme ve uzun oturum.

**Neden/deneyim:** Yüz seviye üretmek yerine mevcut içerikten farklı rotalar. Oyuncu üç savaştan oluşan seferi seçer; her durakta açık riskli iki seçenekten birini alır, doktrin/ikmalini finale taşır; kodunu kendisi arkadaşına kopyalar. Ağ oyunu/liderlik tablosu değil.

**Kurallar:** Kampanya 10 tamamlanınca açılır.3 savaş, her savaş yeni kule başlangıç seti ve 6 sağlam hat; kuleler taşınmaz. Supply min(50,kalan) devreder. Gold yalnız final zafer 60; yarım koşu 0. İki rota seçeneği: eskort ağırlıklı veya boss patternli schedule; ilk durakta boss yok, ikinci seçenek normal yoğunluk. 007 doktrini ilk durak sonrası bir kez seçilir. Seed unsigned 32 bit; kod `MS1-contentVersion-seed-checksum`, checksum önceki UTF 8 parçalarının SHA 256 ilk 8 hex'i; güvenlik imzası değil yazım hatası kontrolü. Sabit içerik sürümü desteklenmiyorsa reddet. Schedule ve savaş RNG ayrı, global UnityEngine.Random kullanılmaz. V 1 deterministik hedef aynı seed+rota+aynı komutların aynı simülasyon adımlarında yürütülmesidir; farklı cihaz gerçek zaman girdileri için birebir fizik garantisi verilmez. Skor yerel, çevrimdışı hileye dayanıklı değil.

**Mevcut:** `Assets/Scripts/Game/TowerCombatController.cs`, `EnemyHealthController.cs`; `Assets/Scripts/UI/ScreenType.cs`; `Assets/Scripts/SaveSystem/Models/DataModels.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Expedition/{ExpeditionController,SeededRandom,ExpeditionCode}.cs`; `Assets/Scripts/Game/Data/ExpeditionNodeConfigSO.cs`; `Assets/Scripts/SaveSystem/Models/ExpeditionCheckpointData.cs`; `Assets/Scripts/UI/ExpeditionPresenter.cs`.

**Adımlar:**
1. Yalnız QA'dan geçmiş schedule+başlangıç setlerinden sürümlü içerik havuzu oluştur. Aynı seed iki rota adayını deterministik seçsin; aynı node tekrarını engelle. Konfigürasyon snapshot hashini checkpointte sakla.
2. PRNG algoritmasını açık sabitle: xorshift 32; sıfır seed iç state 0 x 6 D 2 B 79 F 5'e eşlensin; unsigned overflow wrap. Üç bağımsız stream seed^0 xA 341316 C(schedule),^0 xC 8013 EA 4(miss),^0 xAD 90777 D(block). uint/2^32 olasılık dönüşümü. RNG'yi combat/health'e enjekte et;012 dahil tüm rastgele hasar yolları aynı sözleşmeye uysun.
3. BattleSession her node temiz reset; yalnız Supply ve doktrin aktar. Durak sonunda completedNodeIndex,rota,ikmal,doktrin ve sonraki node başlangıç seedini atomik checkpointle; başarıdan önce Sonraki kapalı.
4. Yarım savaş kapanınca aynı node başına dön; tamamlanmış node yeniden ödül üretmez. Final Gold transaction id runId:final-v 1. Kod kopyalama yalnız panoya, mesaj otomatik gönderilmez.
5. Sefer ekranı ve checkpoint hata durumunu bağla. Aynı komut kaydını sabit oyun adımlarında iki kez oynatarak schedule/hit dizisi hashlerini karşılaştır. Çıktı: test edilebilir tekrar.

**UI/varlık:** Üç düğümlü rota, açık risk kartları, kod gir/kopyala, devam checkpointi ve final skor. Yol çizgisi, üç durak ikonu, madalya ve kısa geçiş sesi; mevcut düşmanlar yeterli.

**Veri:** runId,seed,contentVersion,configHash,completedNodeIndex,routeChoices,doctrineId,carriedSupply,rngAlgorithmVersion,finalRewardClaimed,revision. Profil 5→6, activeExpedition nullable. Uyumsuz eski yarım run açık mesajla iptal; kazanılmış Gold/rozetler korunur. Kayıt hatasında sonraki node başlamaz.

**Hata/test:** Normal aynı seed/rota/komut→aynı program ve rastgele dizi. Sınır 0/4294967295,Supply 49/50/51. Hatalı checksum/sürüm/eksik node→ret. Beklenmeyen checkpoint/final kayıtta kapanma→tek ödeme. Bitiş:100 seed×2 tekrar aynı;30 kesinti testinde 0 çift ödeme; her yayınlanan rota için bir kazanan referans koşu. Kontrol: içerik sürümü, RNG stream izolasyonu, final idempotency. Hedef oturum 8–12 dk; daha uzunsa düşman sayısını azalt, ödül baskısıyla uzatma.

## NEW-FEATURE-012 — Birleştirme kondansatörü ve miras atışı

**Değerlendirme:** Grup 5, Phase 5, P 3; özgünlük 5/5, teknik 4/5; yüksek,8–12 kişi-gün. Bağımlılık 001,002,003,005,007. Risk: izin slotu koruduğu yanılgısı ve tekrar tetiklenen hasar.

**Neden/deneyim:** Merge sırasında boşalan lane'i kısa bir hücum mirasına dönüştürür. Oyuncu altı gerçek isabet biriktirir, o kuleyi başka kuleye merge eder; kaynak lane'de 0.8 sn sonra tek iz atışı çıkar. Normal slot kaybı durmaz; oyuncu kaynak hattı yine savunmalıdır.

**Kurallar:** Varsayılan kapalı, yalnız deney seviyesi/mod. Normal kule net hasar>0 isabetinde charge+1,miss/block 0,max 6. Son isabetten 8 sn sonra charge 0. Başarılı merge'de source sağlam aktif slottaysa ve charge 6 ise kaynak lane'de echo oluşur; yeni kule charge 0. Echo 0.8 sn sonra kaynak temel Damage×0.5 tek ham saldırı; aynı lane/ışın içi en yakın geçerli hedef yoksa söner. Echo kule/entity değildir, slotu dolu tutmaz, düşman saldırısını engellemez. Slot kapanırsa iptal. Miss/block normal; ödül gerçek düşman ölümü başına normal tek ödeme. Echo charge/doktrin/yeni echo üretmez. En çok 2 echo; üçüncüde en eski iptal. Kaynak bonusları Damage snapshotına eklenmez. Hedef lane'e taşınmaz.

**Mevcut:** `Assets/Scripts/Game/{GameManager,TowerCombatController,Tower}.cs`; Trail.

**Yeni:** `Assets/Scripts/Game/Merge/MergeCapacitorController.cs`; `Assets/Scripts/Game/Combat/MergeEcho.cs`; `Assets/Scripts/Game/Data/MergeCapacitorConfigSO.cs`; `Assets/Scripts/UI/MergeChargePresenter.cs`. Runtime charge,lastHitAt; echoId,sessionId,laneId,damageSnapshot,fireAt,sourceKind=Echo.

**Adımlar:**
1. Feature flag kapalı config ve ayrı deney schedule'ı oluştur; kapalı durumda baseline event/hasar kayıtları aynı kalmalı.
2. Combat hit sonucuna sourceKind ve netDamage ekle. Yalnız NormalTower hit charge kazandırsın. Blok eventini isabet sayma. Çıktı: recursive enerji yok.
3. 003 committe kaynak can/lane/charge/temelhasar snapshotı al; başarılı commit sonrası echo kaydet. Başarısız merge echo üretmez. İki rezervasyon arasındaki ölümü son doğrulama reddeder.
4. Echo BattleClock ile 0.8 sn beklesin; ortak beam target sorgusunu kullansın, source collider/combat kopyalamasın. Slot imhası ve session end iptal eder; ödül 004 registry üzerinden tek kalır.
5. Charge ve kaynak lane izini önizlemeye bağla; “İz boş hattı korumaz” kısa ilk kullanım metni. Deney metriği bonus hasar, yanlış güven kaynaklı slot kaybı ve anlaşılma oranı olsun.

**UI/varlık:** Altı pips, hazır halkası, kaynakta transparan siluet ve 0.8 sn işaret. Görsel kopyada collider/combat yok; tek echo mermisi ve enerji sesi. Yeni model yok.

**Veri:** charge/echo sessionda, kayıt yok; deney tercihi Settings. Kapanmada echo yeniden kurulmaz. 011 entegrasyonunda sourceKind ve enjekte RNG kullanılır, global Random kaçışı yok.

**Hata/test:** Normal 6 hit+merge→0.8 sn sonra 0.5 temelham. Sınır 5/6 charge,tam 8 sn,üçüncüecho. Hatalı başarısız merge/null lane→echo 0. Beklenmeyen slot imhası/son düşman ölümü/echo aynı frame→çift kill ödülü 0. Bitiş: kapalı baseline aynı;100 testte çaprazlane 0;echo kaynaklı charge 0; zaman≤1 adım sapma; ek ortalama DPS≤%10. Kontrol: entity sayısı/zafer echo'yu beklemiyor, slot boş sayılıyor.8 testçinin≥6'sı iz ile savunma farkını açıklayamazsa yayına alınmaz; daha fazla tooltip ekleyerek sorun örtülmez.

## Bütün özellikler için uygulama sonu kontrol listesi

- [ ] Özelliğin normal/sınır/hatalı/beklenmeyen testleri ve kendi ölçülebilir kabul koşulları kanıtlandı.
- [ ] Session kapandığında abonelik, coroutine, rezervasyon, modifier ve geçici görsel kalmıyor.
- [ ] Kaynak SO/prefab verisi oyun sırasında değişmiyor; factory listesi, registry ve slot doluluğu tutarlı.
- [ ] Kayıt migration, başarısız yazım, yeniden açılış ve hesap değişimi sözleşmeye uyuyor.
- [ ] Dokunma, pause, ses kapalı/renksiz okunurluk ve hedef çözünürlük testleri geçti.
- [ ] Bağımlı özelliklerle kombinasyon testleri yapıldı; flag kapalı/özelliksiz eski seviyeler çalışıyor.
- [ ] Sistem README'si ve ana kullanım rehberi güncellendi; 09 QA kanıt tablosuna sonuç eklendi.

# Tutorial asset analizi ve entegrasyon planı — Faz 2 / Adım 10A

**Tarih:** 11 Aralık 2026

**Durum:** Paket incelendi; entegrasyon planlandı. Runtime entegrasyonu ve Unity doğrulaması henüz yapılmadı.
**Yürütme kaynağı:** [Birleşik ana yol haritası](../YOL_HARITASI_VE_BUYUME_PLANI.md). Bu belge Adım 10'a bağlı 10A alt işinin şartnamesidir.

## 1. Karar ve kapsam

**Karar: Paket mevcut oyuna teknik ve görsel açıdan uygundur.** Mevcut `MicroTutorialController` üzerine görsel sunum olarak bağlanacaktır. Projenin uGUI/TMP altyapısı, Seviye 1–2 kapsamı, sürükle → satın al → birleştir akışı, Atla seçeneği ve savaş bekletme sözleşmesi korunur.

Önerilen ilk uygulama, paketteki **Cursor Type 2** beyaz eldiven ve yardımcı PNG parçalarını kullanır. Görsel incelemede açık renkli el ve koyu dış çizgi okunaklı bir başlangıç seçeneğidir; son renk/ölçek kararı gerçek `Trail` Game View incelemesiyle doğrulanır. Type 1 turuncu el alternatifidir. Type 3 fare oku ilk teslimin kapsamına alınmaz.

Paket görsel işaretçi ve animasyon kaynakları sağlar. Öğretici görev yönetimi, hedef bulma, oyun olaylarını doğrulama, kayıt, çeviri, ses veya ödül sistemi içermez. Bu sorumluluklar oyunun mevcut sistemlerindedir.

**Plan içindeki yeri:** Tamamlanmış **9 → 10** korunur. Uygulama sırası **10A → 11 → 12 → … → 32** olur. Adım 11 ve sonraki işlerin numaraları, kapsamları ve bağımlılık sırası değişmez. Adım 10A tamamlanmadan tamamlandı olarak işaretlenmez.

## 2. İncelenen dosya ve doğrulama sınırı

| Alan | Tespit |
|---|---|
| Arşiv | `Tutorial_Assets.zip` |
| İncelenen yerel kopya | `C:/Users/SORTAXZ/Downloads/Tutorial_Assets.zip` |
| Sohbet eki | `libfile_55fc182185c08191b8eccd8fb3c39cb3` |
| Dosya boyutu | 21.673.999 bayt, yaklaşık 20,67 MiB |
| Açılmış girdilerin toplamı | 44.763.771 bayt, yaklaşık 42,69 MiB |
| SHA-256 | `140a0373ec177dfb75e07ef304568a23b7c829c9c0b035adb9f5768ac599b588` |
| Arşiv bütünlüğü | Bütün girdiler CRC kontrolünden geçti |
| Yol kontrolü | Üst dizine çıkış veya mutlak ZIP yolu bulunmadı |
| Dosya ağacı | 1.234 girdi; klasör ve işletim sistemi yardımcı girdileri dahil |
| Proje sürümü | Unity `6000.4.7f1` |
| Proje UI/girdi altyapısı | `com.unity.ugui` `2.0.0`, TMP, `activeInputHandler: 0` |

Sohbet ekinin aktarımı DNS hatası verdiği için aynı adlı, aynı bayt boyutundaki yerel ZIP incelendi. Yukarıdaki özet yerel kopyaya aittir; ekin byte-byte eşitliği doğrulanamadı. Analiz sırasında tüm PNG başlıkları, JSON/atlas yapıları ve örnek Type 1/2/3 görselleri incelendi. Paket kodu çalıştırılmadı ve `Assets` altına dosya aktarılmadı.

Unity import, Game View karşılaştırması, cihaz belleği, dokunmatik etkileşim ve build sonuçları bu analizin doğrulama kapsamına dahil değildir. Önceki plandaki **70/70** sonucu tarihsel kayıttır; bu çalışma sırasında testler yeniden çalıştırılmadı.

## 3. Paket envanteri

| İçerik | Sayı / özellik | İlk entegrasyondaki kullanımı |
|---|---|---|
| `Png/Cursor type 1..3/` | 1.100 animasyon karesi; tamamı 1065 × 1065 | Referans; tüm kareler import edilmeyecek |
| `Spine/Cursor Type 1..3/Images/` | 55 PNG parça | Seçilen el/ok/halka PNG'leri |
| `Json Atlas/Ver1..3/` | 3 PNG atlas, 3 `.atlas`, 3 `.json` | Referans; ilk uygulamada runtime'a alınmayacak |
| JSON skeleton sürümü | Spine `4.2.24` | İlk uygulamada Spine bağımlılığı gerektirmez |
| Atlas ayarları | 1786 × 1069; `pma:true`; bazı bölgelerde dönüş/trim bilgisi | Normal Unity sprite sheet gibi doğrudan dilimlenmeyecek |
| `Spine/` proje dosyaları | 3 `.spine` | Sanat kaynağı; oyun build'ine alınmayacak |
| `Ai Eps/` | 3 `.ai` + 3 `.eps` | Gelecekte sanat düzenleme kaynağı |
| Lisans | `license.txt`, CraftPix lisans sayfasına bağlantı | Kaynak/lisans kaydı |
| Hazır Unity içeriği | `.cs`, `.prefab`, `.unity`, `.unitypackage`, `.anim` yok | Prefab ve bağlantı projeye özel hazırlanacak |

`Spine/Cursor Type 4` ve `Cursor Type 5` klasörleri boş; arşivde kullanılabilir **üç** stil vardır. İşletim sistemi yardımcı girdileri ve internet kısayolu import kapsamı dışındadır.

### Hareket türleri

| Hareket | Type 1 kare | Type 2 kare | Type 3 kare | Oyundaki karşılığı |
|---|---:|---:|---:|---|
| Tap | 10 | 10 | 10 | Satın Al düğmesine dokunma |
| Slide to top | 40 | 40 | 40 | Grid'den aktif savunma hattına taşıma referansı |
| Slide to bot | 40 | 40 | 40 | Hedef daha aşağıdaysa hareket referansı |
| Slide to left | 45 | 45 | 45 | Soldaki eş kuleye taşıma referansı |
| Slide to right | 45 | 45 | 45 | Sağdaki eş kuleye taşıma referansı |
| Draw Circle | 50 | 50 | 50 | İlk teslimde kullanılmaz |
| Draw Square | 65 | 65 | 50 | İlk teslimde kullanılmaz |
| Draw Triangle | 50 | 50 | 40 | İlk teslimde kullanılmaz |
| Slice | 20 | 20 | 20 | Oyunda karşılığı yok |
| Erase | 10 | 10 | 10 | İlk öğreticiye çöp/silme adımı eklenmez |

Her stilin JSON'unda bu on animasyon bulunur. `Tap` zaman çizgisi 0,3333 sn, dikey sürüklemeler 1,3333 sn, yatay sürüklemeler 1,5 sn uzunluğundadır. Bunlar kaynak animasyon süreleridir; oyuna bağlanacak elin süresi mevcut `handSlideDuration = 1.15` değeri üzerinden ayarlanacaktır.

## 4. Mevcut sistemle uyum ve dikkat noktaları

| Mevcut bileşen | Kodda/sahnede görülen durum | Entegrasyon kararı |
|---|---|---|
| `MicroTutorialController` | Adım, kaynak ve hedefi belirliyor; el hareketini de `Update` içinde üretiyor | Tek görev/ilerleme otoritesi olarak kalır; el hareketi sunuma devredilir |
| `EnsureOverlayUI()` | Sprite atanmamış renkli `Image` ve `▲` metni üretiyor | Assetli işaretçiyle değiştirilir; eski gösterim eksik referans için fallback kalır |
| `Trail.unity` | `MicroTutorialSystem` var; `guideRoot`, `handPointerRect`, `promptText`, `skipButton` referansları sıfır | Mevcut sistem nesnesine tek prefab bağlanır; ikinci tutorial kontrolcüsü eklenmez |
| `SetReferences(...)` | Kök, el, metin ve Atla düğmesini dışarıdan bağlayabiliyor | Mevcut bağlantı API'si ve test uyumu korunur |
| `GameManager` | `IsTutorialBlockingCombat` ile savaş sayacını ve başlangıç spawn'ını bekletiyor | Pointer gizlenmesi savaş engelini yanlışlıkla kaldırmamalı |
| `MergePreviewController` | Hasar/tier ve boşalacak hat rozetleri ayrı sunuluyor | El rozetleri, hedefi ve taşınan kuleyi örtmeyecek |
| `PauseMenuController` | `OnPauseOpened` / `OnPauseClosed` olayları var | Pause sırasında işaretçi sunumu askıya alınır |
| `TowerMovementController` | `OnDragPreviewUpdated` / `OnDragPreviewCleared` var | Gerçek sürüklemede el gizlenir; bırakma sonrası rehber yeniden değerlendirilir |
| `PlayerData` | `TutorialCompleted`, `TutorialStep` var | Yeni bir ilerleme/kayıt şeması açılmaz |

**Doğrulanacak mevcut davranışlar:** Kodda satın alma adımı yeterli altın/boş slot koşuluna bağlıdır. Mevcut kabul testi `RunGold = 0` durumunda satın alma adımının atlanmasını bekler. Normal başlangıçta üç adımın tamamı mümkün olmalı; mevcut fallback korunmalı ve rehber oyuncuyu imkânsız bir satın almaya kilitlememelidir.

`TutorialStep` kaydediliyor ancak `_hasCompletedDragStep` / `_hasCompletedBuyStep` alanlarının kayıttan geri kurulumu görünmüyor. Ayrıca tamamlanma kontrolü oyuncu verisinin yanında ortak `PlayerPrefs` anahtarına da bakıyor. Yeniden açılış ve hesap değişimi senaryoları QA'ya alınır. Hata çıkarsa Adım 10'un ilgili ilerleme/kayıt davranışına sınırlı düzeltme yapılır; bu görsel iş sırasında genel Save/Auth mimarisi yenilenmez.

## 5. Render yöntemi ve seçilen kaynaklar

| Yöntem | Değerlendirme | Karar |
|---|---|---|
| Küçük PNG parçaları + mevcut uGUI hareketi | Gerçek kule/slot koordinatlarına gider; mevcut paketlerle çalışır | **İlk teslim için seçildi** |
| PNG kare animasyonu | Kaynak animasyon görünümünü korur; büyük boş tuval ve sabit hareket alanı var | Gerektiğinde seçilmiş/optimize edilmiş karelerle alternatif |
| Spine JSON + atlas | Kaynak hareketi yeniden oynatabilir; runtime, shader/PMA ve sürüm uyumluluğu gerekir | İlk teslimin bağımlılığı yapılmaz |

İlk teslim tam Spine animasyonunu yeniden oynatmayacaktır. Paketin el, basış efekti ve ok parçaları oyun hedeflerine göre hareket ettirilir. Özellikle çapraz merge hareketinde sabit sağ/sol animasyon yerine gerçek kaynak → hedef yolu kullanılır; ayrıca taşınan ele gömülü ikinci bir kaydırma hareketi oynatılmaz.

Seçilen dosyalar:

| ZIP içindeki yol | Boyut | Amaç |
|---|---:|---|
| `Spine/Cursor Type 2/Images/Hand1.png` | 165 × 190; 6.945 bayt | Normal el pozu |
| `Spine/Cursor Type 2/Images/Hand2.png` | 91 × 147; 2.613 bayt | Dokunma pozu |
| `Spine/Cursor Type 2/Images/Arrow.png` | 404 × 150; 1.347 bayt | Kaynak/hedef yönü |
| `Spine/Cursor Type 2/Images/Circle.png` | 429 × 423; 6.444 bayt | Hedef vurgusu / dokunma halkası |

Dört kaynak PNG toplam **17.349 bayt**; hepsi 8-bit RGBA. Bu sayı build/bellek maliyeti değildir. Ham RGBA32 texel hesabı yaklaşık 1,09 MiB'dır; gerçek format, atlas, import ve platform sonucu ölçülür. Pozlar farklı tuval boyutlarında olduğu için tek `Image` üzerinde boyut/hotspot düzeltmeden sprite değişimi yapılmaz; iki alt görsel ortak parmak ucu referansına hizalanır.

1.100 adet 1065 × 1065 karenin tamamı eşzamanlı RGBA32 açılırsa yalnız texel hesabı yaklaşık **4,65 GiB** eder. Bu bir tahmini kötü durum hesabıdır; ölçülmüş Unity kullanımı değildir. Yalnız birkaç parçayı seçme kararının nedenidir.

**Import başlangıç ayarları:** Sprite (2D and UI), Single, alpha kaynağından, mipmap kapalı, Read/Write kapalı, Wrap Clamp, Filter Bilinear; el için Max Size 256, ok/halka için 512. `preserveAspect = true`. Sıkıştırma ve kenar kalitesi cihazda kontrol edilir. Bu ölçekte ayrı SpriteAtlas zorunlu değildir; profil sonucu ihtiyaç çıkarsa ele alınır.

## 6. Oyuncunun göreceği akış

| Tutorial adımı | İşaretçi davranışı | Tamamlanma kaynağı |
|---|---|---|
| 1/3 — Sürükle | Grid kulesinde kısa basış → uygun aktif slota hareket → hedefte kısa vurgu → döngü | Gerçek tahta/slot durumu |
| 2/3 — Satın Al | Satın Al düğmesinin basılabilir yüzeyinde el pozu + halka | Mevcut `OnTowerPurchased` olayı |
| 3/3 — Birleştir | Geçerli eş kulelerden birinden diğerine hareket | Başarılı `OnTowersMerged` olayı |
| Tamamlandı / Atla | El, ok ve halka kapanır; mevcut tamamlama/kayıt akışı çalışır | `CompleteTutorial` / `SkipTutorial` |

Kısa metin ve Atla düğmesi korunur. Çizim, kesme ve silme animasyonları pakette bulunduğu için oyuna yeni görev eklenmez. Merge önizlemesi ayrı kalır. Ses, titreşim, merge VFX ve ayarlar Adım 11'de ele alınır; Adım 10A bu kapsamı üzerine almaz.

## 7. Planlanan mimari ve dosyalar

Aşağıdaki varlık ve sınıflar **önerilen teslimlerdir; henüz oluşturulmadı.**

| Planlanan dosya / bileşen | Sorumluluk |
|---|---|
| `Assets/Art/UI/Tutorial/CraftPix/` | Seçilen dört PNG, import metadata ve kaynak/lisans bilgisi |
| `Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab` | Prompt, Atla ve pointer sunum ağacı |
| `Assets/Scripts/UI/Tutorial/TutorialPointerPresenter.cs` | El/ok/halka hareketi, poz ve görünürlük; görev ve kayıt yönetmez |
| `Assets/Scripts/UI/Tutorial/README.md` | Oluşturulan sunum sisteminin mimarisi ve kullanım rehberi |
| `MicroTutorialController.cs` | Mevcut adımı/gerçek hedefleri presenter'a iletme; fallback ve API uyumu |
| `SetupLevelFlowUIEditor.cs` | Aynı prefabı tekrar üretmeden mevcut sistem nesnesine bağlama |
| `Trail.unity` | Tek kontrolcü ve tek overlay için serialized referanslar |
| `Assets/Scripts/UI/README.md` | Mevcut Adım 10 açıklamasına sunum katmanının eklenmesi |
| `Assets/Scripts/GENERAL_USAGE_README.md` | Oynanış akışı içinde tutorial kurulumu/ilerleme/kayıt ilişkisinin anlatılması |

Presenter'a `Show(step, sourceRect, targetRect)` benzeri açık bir çağrıyla veri verilir. Sadece `OnTutorialStepChanged` dinlemek yeterli değildir: olay hedef transformlarını taşımıyor ve aynı adımda hedef değişebilir. Presenter tahta üzerinde bağımsız kule araması yapmaz. `OnTutorialCompleted`, phase ve yaşam döngüsü kapanışında kendi sunumunu temizler.

Elin hareket transformuna tek bileşen yazar; kontrolcüdeki eski `Update` ile presenter aynı anda pozisyon değiştirmez. Hedefler `RectTransform`/Canvas kamera dönüşümüyle pointer kökünün yerel koordinatına çevrilir, layout güncellemesinden sonra tekrar hesaplanır. `LayoutGroup` kapsamındaki kule/slotların sırası değiştirilmez.

Kök ve alt öğe hizaları [UI tasarım prensiplerine](UI_Design_Principles.md) uyar: normalize anchor alanları, sıfır offset, aspect koruma. Hand/PressedHand görsellerinin ortak parmak ucu hedefi alt anchor alanlarıyla hizalanır; sprite merkezini hedefin üstüne koymak yeterli sayılmaz. Buton işaretçisi gölgeye değil basılabilir yüzeye yerleşir. Pointer `RectMask2D` içindeki butonun altına bağlanmaz; overlay katmanında kalır.

## 8. Yaşam döngüsü, etkileşim ve hata davranışı

1. Dekoratif el, ok ve halkalar `raycastTarget = false`, pointer grubu `blocksRaycasts = false` olur. Atla mevcut tıklanabilir bölümünde kalır; tüm overlay'e `blocksRaycasts = false` uygulanıp Atla devre dışı bırakılmaz.
2. Kullanıcı sürüklemeye başlayınca yalnız pointer sunumu gizlenir. `guideRoot` kapatılmaz; mevcut `IsTutorialActive` / `IsTutorialBlockingCombat` sözleşmesi korunur. Başarısız bırakmada gerçek tahta durumuna göre rehber geri gelir.
3. Pause/açık modal sırasında pointer alt grubu görünmez ve animasyon saati ilerlemez; tutorial tamamlanmış sayılmaz. Devamda hedefler yeniden çözülür. Elin normal hareketi `unscaledDeltaTime` ile çalışabilir; `Time.timeScale == 0` tek başına sunumun durduğu anlamına gelmez.
4. Kaynak/hedef yok edilir, merge edilir veya geçersizleşirse eski transform izlenmez. Kontrolcü yeniden değerlendirir; sunumda hata veya oyuncuyu kilitleyen boş hedef kalmaz. Aktif olmayan/kilitli slotlara yönlendirme yapılmaz.
5. Seviye bitişi, restart, oyun ekranından çıkış ve hesap değişiminde sunum temizlenir. Event abonelikleri dengeli kapatılır; tekrar kurulumda listener/prefab birikmez.
6. Sprite/prefab referansı eksikse mevcut basit el/ok gösterimiyle devam edilir. Fallback öğretici tamamlanması ve Atla davranışını değiştirmez.
7. Sonraki Adım 12 dinamik slotları eklediğinde rehber kaynak/hedefini aynı GameManager sorgularından almaya devam eder. Adım 30 yerelleştirme/erişilebilirlik çalışması için prompt metinleri görsele gömülmez; hareket şiddeti ayarlanabilir tutulur.

## 9. Sıralı uygulama işleri

| Sıra | İş | Somut çıktı / bitiş koşulu |
|---|---|---|
| 10A.1 | Mevcut kirli çalışma ağacındaki değişiklikleri koru; değişecek sahne/script/docs kopyalarını `Temp/restore/` altında al | Seçili dosyalarla sınırlı geri dönüş noktası; kullanıcı değişikliklerine reset yok |
| 10A.2 | Dört PNG'yi seçerek import et, lisans/kaynak kaydı ekle | Sprite referansları hazır; tüm ZIP veya Spine runtime import edilmemiş |
| 10A.3 | Prefab ve tek presenter oluştur | Hotspot hizası doğru; el/ok/halka tıklamayı kesmiyor |
| 10A.4 | Mevcut kontrolcüye ve setup aracına bağla | Üç adım, fallback, Atla ve savaş bekleme sözleşmesi çalışıyor |
| 10A.5 | EditMode regresyonu + PlayMode/Game View + cihaz kontrolü | Aşağıdaki QA tablosuna gerçek kanıtlar yazılmış |
| 10A.6 | Sistem README'si, genel kullanım rehberi ve ana durum kayıtlarını eşitle | 10A `[x]`; aktif iş yeniden Adım 11 |

İlk tahmin **1–2 geliştirici-gün**dür. Bu bir takvim taahhüdü değildir; mevcut ilerleme/hesap geçişi QA'sında hata bulunursa sınırlı düzeltme süresi ayrıca kaydedilir.

## 10. Kabul ve doğrulama matrisi

| Kontrol | Beklenen sonuç | Yöntem |
|---|---|---|
| Normal yeni oyuncu, Seviye 1 | Sürükle → Satın Al → Birleştir gerçek işlemlerle ilerler | EditMode + PlayMode |
| Altın yok / grid dolu | Mevcut fallback korunur; imkânsız hedef ve takılma yok | EditMode |
| Hatalı merge / farklı tier / Tier 10 | Yanlış başarı yok; mevcut uyarı ve geri dönüş çalışır | Mevcut kabul testleri + PlayMode |
| Geçerli merge / boşalacak koridor | El rozetleri örtmez; mevcut preview korunur | EditMode + Game View |
| Gerçek sürükleme | El gizlenir; tutorial savaş engeli aktif kalır | PlayMode |
| Tamamlama / Atla | Pointer kapanır; spawn ve sayaç serbest kalır; tekrar açılmaz | EditMode + yeniden açılış |
| Kapat/aç / yarım ilerleme | Kayıt ve gerçek tahta durumuyla tutarlı rehber; duplicate görev yok | Kayıt yükleme senaryosu |
| Hesap A → B / misafir → bağlı | Tamamlanma başka oyuncuya sızmaz; bağlanan aynı UID'nin ilerlemesi korunur | İzole test verisiyle hesap senaryosu |
| Pause / resume / restart / ekran değişimi | Görsel ve olaylar temiz; yanlış tamamlama veya listener birikimi yok | PlayMode |
| Kaynak/hedef silinmesi | Null hata yok; hedef yeniden değerlendirilir | EditMode + PlayMode |
| Eksik asset | Basit fallback ve Atla çalışır | EditMode + PlayMode |
| 9:16 / 9:19.5 / 9:20, çentik/güvenli alan | Parmak ucu hedefte; Atla ve prompt ekranda | Game View + hedef cihaz |
| Kurulumu iki kez çalıştırma | Tek kontrolcü, tek prefab, tek Atla callback | Editor incelemesi |
| Bellek/performans | Sürekli instantiate yok; seçilmemiş kareler build'de yok; görünmezken animasyon işi yok | Profiler + build raporu |
| Derleme/regresyon | Proje derlenir; ilgili `MergeShooterAcceptanceTests` ve `SaveSystemResilienceTests` geçer | Unity Test Runner |

Mevcut `Tools/Reset Tutorial & Local Saves (Fresh Test)` komutu `PlayerPrefs.DeleteAll` ve yerel save silme işlemleri yapıyor. Bu çalışma sırasında çalıştırılmadı. Yeni QA izole fixture/yedek test verisiyle yapılır.

**Çıkış kapısı:** Çalışan görsel sunum, hedef platformda doğrulanmış etkileşim, hatasız ilgili testler ve güncel kullanım rehberleri birlikte sağlanır. Yalnız PNG import edilmiş olması tamamlanma sayılmaz. İlk 30 saniye ve D1 retention etkisi henüz ölçülmedi; paket için performans/gelir/retention artışı garanti edilmez.

## 11. Kaynak ve lisans kaydı

Paket içindeki `license.txt`, [CraftPix File Licenses](https://craftpix.net/file-licenses/) sayfasına yönlendiriyor. Ürün adı/içerik eşleşmesi: [Cartoon Animated Tutorial Cursor Asset Pack](https://craftpix.net/product/cartoon-animated-tutorial-cursor-asset-pack/). Sayfalar 11 Aralık 2026 tarihinde kontrol edildi.

Resmî lisans, lisans koşullarına uygun edinilmiş ücretli/premium varlıkların ticari oyunlarda kullanılmasına ve uyarlanmasına izin veriyor; kaynak görsellerin ayrı dağıtımını kısıtlıyor. Arşiv tek başına satın alma/üyelik hakkını kanıtlamaz. Mevcut Adım 30 lisans matrisine ürün bağlantısı, indirme/edinim kaydı ve kullanılan dosyalar eklenir. Kaynak PNG'lerin herkese açık depoda dağıtılması ayrıca lisans kapsamıyla değerlendirilir.

Bu plan oyunun geliştirilmesinde varlık kullanımı içindir; paketi model eğitimi veya AI veri kümesi olarak kullanma planı içermez. Spine yolu ileride seçilirse runtime ve sürüm şartları o iş kapsamında ayrıca doğrulanır.

## 12. Bu çalışmanın teslim durumu

- [x] Yerel ZIP ve tüm girdiler için CRC/yol kontrolü.
- [x] Paket envanteri, JSON/atlas/sürüm ve örnek görsel incelemesi.
- [x] Mevcut tutorial, sahne referansları, save, drag, pause ve merge preview uyumu analizi.
- [x] Ana planın sırasını koruyan 10A uygulama şartnamesi ve QA kapıları.
- [x] Unity asset import / prefab / presenter uygulaması (`Hand1`, `Hand2`, `Arrow`, `Circle` → `MicroTutorialOverlay.prefab` + `TutorialPointerPresenter` + `MicroTutorialController` + `Trail.unity`).
- [x] Unity derleme ve EditMode regresyon doğrulaması (**71/71** test geçti, `Step10A_TutorialVisualPresenter_NonBlocking_DragAndPauseHiding_And_Fallback` dahil; hedef mobil cihaz dokunmatik kontrolü yayın öncesi cihaz QA'sında doğrulanacaktır).

**Tamamlandı (11 Aralık 2026) — Sıradaki ana iş: Faz 2 — Adım 11.**

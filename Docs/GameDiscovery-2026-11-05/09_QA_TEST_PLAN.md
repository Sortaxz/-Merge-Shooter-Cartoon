# QA TEST PLAN

Bu belge gelecekte uygulanacak test planıdır. Oyun testleri **çalıştırılmadı**. Bu keşifte yalnız belge tutarlılığı ve kaynak dosyalarının değişmezliği doğrulandı. Bütün oyun vakalarının mevcut durumu **Not Run**.

## Kurulum ve test katmanları

- EditMode: merge doğrulaması, state geçişi, schedule, para işlemi, migration, PRNG ve ustalık hesabı. Test assembly kurulumu uygulamada yapılır; mevcutmuş gibi varsayılmaz.
- PlayMode: Trail test kopyasında gerçek prefab, slot ve Canvas bağlantıları; drag, merge, ölüm, retry ve pause. Üretim varlıkları testte değiştirilmez.
- Hata enjeksiyonu: factory null, disk yazma hatası, bozuk JSON, gecikmiş bulut, tekrar callback ve kapanma. Yeni test adapterları oluşturulur; canlı oyuncu profili kullanılmaz.
- Cihaz: hedef platform kesinleşince en düşük ve orta destekli cihaz, desteklenen ekran oranları, touch ve arka plan dönüşü. Paket bulunması cihaz işlev kanıtı değildir.
- Oyuncu: çekirdek ve boss için beş yeni oyuncu, karmaşık deneyler için sekiz oyuncu. Kural anlatımı ve karar anları gözlenir; bu küçük örneklem retention kanıtı değildir.

Referans test tahtası: altı lane, on iki merge yuvası, iki tier1, iki tier2 ve bir tier10 kule; kontrollü can/zırh, fake clock ve scripted RNG. Bu yuva sayısı test fixture tasarımıdır; mevcut Trail'de on iki yuva olduğu iddiası değildir. Gerçek sahnenin slot sayısı ve ilk on seviyenin bağlantıları ayrıca envanterlenir.

## Özellik test matrisi

Her satırdaki N, S, H, B ayrı vaka kimliğidir; örneğin NEW-FEATURE-003-H. Bunlar normal, sınır, hatalı ve beklenmeyen senaryolardır. Tam kurallar ve kabul ölçütleri [ayrıntı belgesinde](05_DETAILED_FEATURE_DOCUMENTATION.md) aynı ID altındadır.

| ID son eki | N: normal | S: sınır | H: hatalı | B: beklenmeyen | Kabul kanıtı |
|---|---|---|---|---|---|
| 001 | Son spawn sonrası canlı düşman varken bekle | Son hat ve son kill aynı adımda Lost; kapalı hatta Breached | Eksik programda Error, ilerleme yok | Yirmi retry, eski callback, hesap değişimi | Bir sonuç; temiz reset; kilitlenen düşman yok |
| 002 | t=5 ve lane2 önizlemesi gerçek spawn ile aynı | Üç eş zamanlı spawn, altı tehdit, son kayıt | NaN veya geçersiz lane reddi | Pause, ekran oranı, HUD kapatma | Yüz girdide doğru tip/lane; zaman farkı en çok bir adım |
| 003 | Tier1+1 sonucu tier2, doğru hedef slot | Tier10, aynı kule, eşit olmayan tier reddi | Factory null veya yanlış veri eskileri korur | Çift touch, ölüm ve focus kaybı | Elli hatada sıfır kayıp; başarı tam iki kuleyi bire çevirir |
| 004 | İki kill ve tek upgrade sonrası doğru bakiye | Tam ücret, bir eksik ücret, maksimum level | Config hatasında tam rollback | Çift ölüm, çift sonuç, kayıtta kapanma | Yüz tekrarda tek ödeme; negatif bakiye yok |
| 005 | İlk salvo 1.5x, devamı 1x | Kapasite bir, nişan sonunda hedef ölümü | Negatif süre config reddi | Reload içinde on mode toggle, pause ve drag | Ücretsiz mermi yok; Sürekli baseline aynı |
| 006 | Arkadaki hedef +6 zırh, kaynak ölünce sıfır | 180/180.1 mesafe, iki kaynak | Boss, eskort ve null hedef dışı | Çift kaynak ölümü veya scene disable | Yüz döngüde temel zırh aynı; başka lane etkilenmez |
| 007 | Tek doktrin ve doğru bonus süresi | 5.99/6 saniye, aynı slot, cooldown | İki seçimden tek modifier | Bonus sırasında merge, ölüm ve reset | Run başına tek seçim; sızıntı ve erken zafer yok |
| 008 | İki kule ve otuz ikmalle tek boş hat | Yirmi dokuz ikmal, tier1, progress=0.8 | Aynı kuleyi iki seçme veya sağlam lane reddi | Kanal sonunda tehlike veya son hat kaybı | Elli kesintide tam iade; bir restore sınırı |
| 009 | Üç saniye uyarı, kırk ham hasar, dört saniye açıklık | Eş tier hedef seçimi, yüzde elli can, boş hedef | Geçersiz pattern başlangıçta reddedilir | Ölüm ve Slam aynı adımda | Yüz döngüde işaret ve hedef aynı; ölüm sonrası saldırı yok |
| 010 | Görülme ve öldürme kartı, doğru rozet | Bir/iki merge, üç/dört sağlam hat | Bilinmeyen katalog kimliği fallback | Çift satın alma ve kapanma | Rozet kalıcı; kozmetik stat değiştirmez; çift ödeme yok |
| 011 | Aynı seed, rota ve komut kaydı aynı program | Seed sıfır/uint max, ikmal 49/50/51 | Yanlış kod, sürüm veya eksik node reddi | Checkpoint veya final kaydında kesinti | Yüz seed iki tekrarda aynı; otuz kesintide çift ödül yok |
| 012 | Altı hit ve merge sonrası 0.8 saniyede echo | Beş/altı charge, sekiz saniye, üçüncü echo | Başarısız merge veya null lane echo üretmez | Slot kaybı, son kill ve echo aynı adımda | Çapraz lane hasarı ve recursive charge yok; ek DPS en çok yüzde on |

## Birleşik sistem testleri

| Vaka | İşlem | Beklenen |
|---|---|---|
| INT-01 | İstihbaratta baskı olan kaynak lane'den merge | Önizleme boşalan hattı gösterir; commit sonrası tehdit işareti doğru |
| INT-02 | Salvo ile eskort korumalı düşmana ve Exposed boss'a ateş | Her katsayı doğru hedefte; boss eskort koruması almaz |
| INT-03 | İlk salvo, Gezici ve Exposed birlikte | Ham katsayı 1.5×1.2×1.5=2.7; blok/zırh sırası entegrasyon planıyla aynı |
| INT-04 | Ücretli yükselt, önizlemeyi gör, merge | İkmal bir kez gider; upgrade kaybı yazılır; yeni kule upgrade1 |
| INT-05 | Recovery kanalı sırasında son sağlam slotu kaybet | Lost, kanal iptal, tek sonuç, restore yok |
| INT-06 | Mevzi bonuslu kuleyle retry | Eski modifier ve timer temiz; yeni run kuralları geçerli |
| INT-07 | Echo ve normal atış aynı düşmanı aynı adımda öldürür | Tek death, tek ikmal, tek arşiv; echo charge kazandırmaz |
| INT-08 | Sefer düğüm1 commit; düğüm2 yarıda kapanma | Düğüm2 başından devam; düğüm1 tekrarlanmaz; final ödeme tek |
| INT-09 | Boş hat kapanır; arkadan iki düşman aynı hatta ulaşır | Breached temizliği, ikmal sıfır, ikinci slot kaybı yok; tur bitişi kilitlenmez |
| INT-10 | Bağımlı özellik açık, gerekli özellik kapalı | Başlangıç doğrulaması hatayı açıklar; yarım aktif sistem yok |

## Kayıt ve profil matrisi

- SAVE-01: V1–V5 fixture'ları güncel sürüme taşınır; Currency/Gems ve eski alanlar korunur. Eski Gems100 migrationı yalnız bir kez çalışır.
- SAVE-02: Yerel dosya yok, geçerli bulut var: bulut yüklenir; yerel Exists erken dönüşü yok.
- SAVE-03: Yerel kayıt bulutun doğrulanmış devamı: yerel korunur; yalnız cihaz saatiyle seçim yapılmaz.
- SAVE-04: İki cihaz farklı soy: seçim ekranı ve iki yedek; Gold toplanmaz veya max alınmaz.
- SAVE-05: JSON, ciphertext veya hash bozuk: geçerli yedek ya da kurtarma ekranı; otomatik boş profil eski dosyayı ezmez.
- SAVE-06: Tmp yazımı, replace ve bulut yüklemesinde kesinti: önceki doğrulanmış yerel snapshot korunur. Ağ hatası yerel başarıyı geri almaz.
- SAVE-07: Hesap A'dan B'ye geçişte A'nın geç callback'i B'ye alan taşımaz; guest ayrıdır.
- SAVE-08: Gelecek schema sürümü reddedilir; sessiz sıfırlama yok. Aynı sonuç on defa işlense ödül değişmez.
- SAVE-09: Zaman servisine erişilemiyorsa yerel commit yine tamamlanır; oyun saati ağdan bağımsızdır.

## Performans ve erişilebilirlik

Hedef cihaz bilinmediği için bugün FPS sonucu yoktur. Ürün hedefi onaylanınca geçici bütçe 60 FPS/16.7 ms; en düşük cihaz için 30 FPS seçilecekse 33.3 ms ayrı profil olarak açıkça belirlenir. Aynı on dakikalık koşuda 95. yüzdelik frame, UI rebuild ve bellek eğimi ölçülür. Sürekli yeni GC/frame hedefi sıfırdır; yükleme ve sonuç ekranı tahsisleri ayrı raporlanır. Yüz retry sonrası yaşayan session nesnesi ve listener sayısı artmaz.

Metin taşması ve buton örtüşmesi sıfır olmalıdır. Dokunma hedefleri en az 44 tasarım birimi başlangıç hedefiyle gerçek cihazda doğrulanır. Ses kapalıyken boss ve tehdit anlaşılmalı, renk çıkarılınca şekil/sayı farkı kalmalıdır. Hızlı flaş ve büyük kamera sarsıntısı eklenmez; beam ve mevcut görseller cihazda okunur olmalıdır.

## Kanıt ve yayın kapısı

Her vaka için build/config sürümü, kaynak commit veya workspace hash, cihaz/Editor, seed, adımlar, beklenen/gerçek sonuç, Pass/Fail, log/ekran kaydı ve hata ID'si tutulur. Bugün oyun vakaları Not Run durumundadır.

P0: kayıt/kaynak kaybı, çift ödeme, çökme veya tur kilitlenmesi. P1: yanlış sonuç/lane/hasar veya kullanılamayan kontrol. P2: belirgin görsel/okunurluk hatası. Yayın için açık P0/P1 sıfır, kritik işlem/kayıt vakaları yüzde yüz Pass ve seçilen özelliklerin kendi kabul koşulları kanıtlı olmalıdır. Geçmeyen özellik ve bağımlıları kapsamdan kapatılabilir; başarısız test yalnız bilinen sorun etiketiyle geçerli sayılmaz.

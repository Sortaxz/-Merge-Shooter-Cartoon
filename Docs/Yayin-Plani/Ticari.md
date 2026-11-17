# Satın alma, edinme ve deney planı

## İlk teklif

| Model | Bu oyunda değer | Üretim ve etki | Karar |
|---|---|---|---|
| Tek sefer kalıcı kozmetik | Kule görünümü ve oyuncu kimliği, her turda kullanılabilir | Sanat ve sahiplik maliyeti, denge bozulmaz | İlk hipotez |
| Ücretli bölüm paketi | Yeni kararlar ve anlamlı saatler | Sürekli içerik ve yayın testi maliyeti, kapsam henüz doğrulanacak | Sonraki paket |
| Ödüllü reklam | İsteğe bağlı görünüm denemesi | SDK, bağlantı ve veri beyanı; yanlış ödül ekonomiyi etkiler | İlk sürüm dışında |
| Premium indirme | Başta şeffaf ödeme | İlk zafer geliştirme ve edinme hipotezini denemeden giriş eşiği | Alternatif |
| Abonelik / güç satışı | Düzenli içerik veya zaman kazanımı | Sürekli yayın taahhüdü veya taktik dengenin bozulması | Yayın kapsamı dışında |

**Karakol Atölyesi**, tek tüketilemeyen SKU. İki T1–T3 görsel seti (çam ve taş), menü rozeti ve ayrı yerleştirme efekti. Aynı siluet, hitbox, istatistik ve uyarı okunurluğu. L03 sonrası koleksiyon ekranında isteğe bağlı kart, önce savaş önizlemesi ve mağazadan yerel fiyat, ardından satın alma. Mağaza kartı savaş arasına otomatik girmez. Sahiplikten sonra koleksiyonda seç ve sonraki savaşta kullan; çevrimdışı daha önce doğrulanmış sahiplik korunur. Ücretsiz üç renk, bir amblem, tüm bölümler ve iki kit ücretsiz ekonomide. Başlangıç fiyat hipotezi 2,99 USD eşdeğeri; aynı pazardaki oyunculara test fiyatı ve hangi dönemde uygulandığı açık.

Satış varsayılan kapalı. Android test kanalında SKU, doğrulama ve destek hazır olunca aç. Pending durumda bilgi ve yeniden sorgula, hak verme yok. İptalde ekran tekrar kullanılabilir. Ağ kesilince debit durumu tahmin edilmez, bağlanınca mevcut satın almalar sorgulanır. Doğrulanmış PURCHASED durumunda token ve SKU, atomik sahiplik ledger’ı, ardından acknowledge; tekrar callback aynı sonucu döndürür. Ağ acknowledge sırasında kesilirse teslim korunur ve işlem yeniden denenir. Ürünü consume etme. Açılış, resume ve açık geri yükle tuşu mağaza hesabındaki sahipliği uzlaştırır; yeni cihazdaki ilk restore doğrulaması internete bağlı. İade doğrulanırsa bu kozmetiği kaldır ve varsayılana dön; ücretsiz ilerlemeye dokunma. Mağaza token’ı analitik olayda bulunmaz. [Google Play Billing işlem kuralları](https://developer.android.com/google/play/billing/integrate)

## Tanıtım deneyleri

| Hedef kitle | İlk görüntü ve vaat | Gerçek çekim | Birincil davranış |
|---|---|---|---|
| Merge bulmacası oyuncusu | Bir araya gelen iki T1, savunmasız kalan yan hat | L02’de merge ve tek T1 ile yan hattın korunması, 10 sn | Mağaza ziyaretçisi → yükleme; L02 merge yapan / L02 başlayan |
| Kısa savunma seven | İki yanda koşucu ikonu, parmakla kuleyi kaydırma | L06’da iki gecikmeli hedef ve Seçici mod, 12 sn | Atfedilen ilk açılış → L01 ilk zafer, ardından L06 erişimi |
| Zorluk ve boss seven | Renksiz de görülen boss zayıflık işareti | L10 teleğraf ve gerçek kazanma/replay ekranı, 15 sn | Atfedilen ilk açılış → D7 geri dönüş ve gönüllü replay |

Çekim ancak ilgili mekanizma cihazda doğrulanırsa kullanılır. İlk deney aynı dil/pazar/sürümde mağaza ilk görseli; edinme kanalı bütçesi ayrı. Önce organik kohort ve ilk zafer testi, sonra küçük ücretli tanıtım. [Play Console mağaza deneyleri](https://support.google.com/googleplay/android-developer/answer/12053285?hl=en)

## Ölçüm sözleşmesi

Mağaza gösterimi → ziyaret → yükleme mağaza sayacıyla, first_open → run_start → run_end → tekrar → offer_view → purchase_verified → cosmetic_used iç olaylarıyla. Mağaza verisi toplu, oyun verisi izinli anonim kurulum/oyuncu anahtarıyla; farklı kapsamlardaki sayılar bire bir eşleştirilmez. Her olayda schemaVersion, build, contentVersion, UTC zaman ve uygun eventId; run’da levelId, runId, giriş kaynağı, kit/mod ve kayıp/zaman; sonuç ve satın alma mantıksal kimlikle tek sayılır. Yeniden kurulum mağaza kohortundan ayrı raporlanır. Özellik varyantı ve ülke başta kayda alınır.

| Ölçü | Pay / payda ve pencere | Başlangıç hipotezi |
|---|---|---|
| Mağaza dönüşümü | Mağazadan ilk yükleme / tekil mağaza ziyaretçisi, aynı ülke/kanal | Yaratıcılar arası +%10 göreli |
| Aktivasyon | L01’i ilk oturumda kazanan / first_open | ≥%65, ilk açılış ve tutorial çıkışları dahil |
| İlk deneme başarısı | İlk L01 run'ı kazanan / ilk L01 başlatan | ≥%70; abandon da paydada |
| Gönüllü tekrar | Kazandığı bir bölümü veya meydan okumayı menüden yeniden başlatan / ilk zaferli ve 7 gün penceresi dolmuş oyuncular | ≥%20; zorunlu retry hariç |
| D1/D7/D30 | İlk açılıştan [24,48), [168,192), [720,744) saat sonra savaş başlatan kurulum / ilgili pencereyi tamamlamış first_open kohortu | %30/%12/%5 |
| Satın alma | Doğrulanmış ilk SKU alıcısı / teklif gören ve 7 günü dolmuş oyuncular; ayrıca D30 alıcısı / first_open | Teklif ≥%3; kurulum ≥%1 baz |
| İade | 30 gün içinde iade edilmiş token / aynı gözlem süresini dolduran doğrulanmış token | ≤%5 hipotez |
| Kullanım | İlk 7 günde satın alınan setle savaş başlatan sahip / 7 günü dolmuş doğrulanmış sahip | ≥%60 |
| Kabul güveni | 10 cihaz koşusunda başarılı teslim/restore / 10 test; üretimde ayrı | Testte 10/10 |

Düşük hacimde nokta tahminiyle karar verme. İlk nitelik turu 12 yeni oyuncu, sonraki nicel test için en az 500 tamamlanmış kurulumluk gözlem hedefi. A/B’de birincil metriği, minimum etkiyi, örneklemi ve bitişi başlamadan yaz; küçük alıcı adedinde belirsizliği raporla. Sonuç kötü ise kopuş basamağını üründe düzelt; fiyatı ilk zafer oranıyla karıştırma.

## Gelir ve ücretli edinme

Örnek D30, 10.000 kurulum; fiyat 2,99 USD, %15 etkin platform kesintisi varsayımı, %5 iade, satın alan başına bir adet. Gelir = kurulum × oran × 2,99 × 0,85 × 0,95. Vergi, destek ve altyapı örnek netine henüz dahil değil; gerçek ödeme ekstresiyle hesaba girer.

| Kurulumdan satın alma | Satış | Örnek net | Kurulum başına |
|---|---:|---:|---:|
| %0,3 | 30 | 72,43 USD | 0,0072 USD |
| %1 | 100 | 241,44 USD | 0,0241 USD |
| %3 | 300 | 724,33 USD | 0,0724 USD |

0,12 USD örnek CPI’de 10.000 kurulum maliyeti 1.200 USD, üç senaryo da altında. Ölçekleme eşiği, aynı kanal/ülkede gözlenmiş net edinilmiş oyuncu geliri eksi değişken giderlerin alt güven sınırı > CPI × 1,20; D30 sonrası gelir gözlenmeden modele eklenmez. Organik edinme ve mağaza iletişimiyle başla. Ücretli küçük keşif kampanyası yapılıyorsa ölçüm maliyeti ayrı kabul edilir.


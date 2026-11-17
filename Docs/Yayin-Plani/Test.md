# Yayın kabulü ve test matrisi

Her çalıştırmada build/commit veya çalışma kopyası hash’i, cihaz/OS, çözünürlük, içerik sürümü, profil başlangıcı, koşu kimliği ve kanıt kaydedilir. Bu matristeki tüm sonuçlar **bekliyor**. Kayıp, çöken sonuç, hatalı ödeme veya açılmayan bölüm P0; tekrar edilebilir büyük oynanış erişim hatası P1. Yayında ikisi de sıfır.

| Alan ve sorun | Beklenen davranış | Nasıl yakalanır | Yayın kapısı |
|---|---|---|---|
| İçerik eksik/erişilemez | 10 kampanya + 3 varyant; ilk sahne, ilk ödül ve sonraki kilit | Temiz profille 13 satır; makine ID ve grafik kontrolü, önizleme/spawn karşılaştırması | Zorunlu |
| Denge ve kapasite | Bölüm başına iki geçerli ücretsiz çözüm; hazırlık ve motion payı, en az bir hat | Simülatörde 10 tekrar/bölüm, düşük cihazda kayıtlı iki girdi dizisi, 2 sn hata ve 0,8 sn taşıma | Zorunlu |
| Profil ve ekonomi | Kesinti atomik, bozuk kayıt yedekten; eski profil alias; çift sonuç çift ödeme yaratmaz | Temp yazım ortası öldür, iki işlem yarıştır, legacy/yeni şema, yetersiz bakiye, 20 retry | Zorunlu |
| Bulut/hesap geçişi | Revizyon ve hesap ayrı; yalnız bulutta mevcut profil bulunur; yerel daha yeni veri korunur | Çevrimdışı aç, iki farklı hesap, eski/yeni cloud, sign-out ve yeni cihaz | Bulut açıksa zorunlu |
| Sahne geçişleri | Menü→tur→sonuç→ileri/tekrar temiz; önceki mermi/event kalmaz | 20 döngü, arka arkaya düğme, tek terminal olayı, memory snapshot | Zorunlu |
| Duraklatma ve yaşam döngüsü | Saat, animasyon girdileri ve reload durur; sürükleme iptal, devamda güvenli; süreç ölürse sonuç atomik | Spawn’dan 1 kare önce, boss uyarısı, drag, sonuç yazımı, Android Home ve force-stop | Zorunlu |
| Cihaz performansı | Geçici hedef 30 fps; yoğun sahnede p95 ≤33,3 ms; 20 tekrar sonunda GC sonrası bellek ilk 3 turun tabanına göre ≤%10 artış | Düşük/orta cihazda 10 dk release benzeri build, L10, profiler ve sıcaklık kaydı | Zorunlu; cihaz listesi açık |
| Ekran oranı | 16:9, 19.5:9, 20:9 ve kesikli ekranda altı hat, kontrol ve safe area; portrait | UI ve sürükleme ekran kaydı, en küçük viewport | Zorunlu |
| Erişilebilirlik | Renk dışında ikon/şekil, izlenebilir uyarı; en az 48dp dokunma hedefi, titreşim ve efekt şiddeti seçenekleri | Gri ton/kontrast, muted cihaz, tek el, drop tap alternatifi ve büyük metin | Zorunlu |
| Yerelleştirme | TR/EN başlangıç; metin anahtarları, sayılar, para birimi mağazadan; taşma yok | Sahte %40 uzatma, Türkçe karakter, offline ve boş fiyat | Zorunlu |
| Ses | Sesli tehdit destekleyici; ayrı müzik ve efekt ayarı kaydolur; pause/resume aynı anda iki döngü açmaz | Kulaklık/telefon, muted, Bluetooth kesintisi; görsel uyarı her zaman var | Zorunlu |
| Varlık lisansı | Dağıtılan her PNG grubu, ses, font, shader ve bağımlılık için kaynak/izin/atıf | Dosya sahipliği matrisi ve dağıtım çıktısı; belirsiz öğe değiştir/çıkar | Zorunlu |
| Ödeme ve iade | Doğrulanmış tek teslim, restore ve iptal; iade yalnız kozmetik hakkını kaldırır | Test mağazasında pending→paid/cancel, kayıp bağlantı, 20 duplicate, reinstall, iade | Satış açıksa zorunlu |
| Mağaza ve dağıtım | İmzalı AAB, sürüm kodu, Android hedef API ve içerik açıklaması; gerçek ekran görüntüsü, veri beyanı ve destek URL | İç test kanalından kurulum/güncelleme, paket manifesti ve Play Console kontrolü | Zorunlu |
| Destek ve güncelleme | Kopan ödeme için talep kanalı; tanılama oyuncu izniyle, geri uyumlu içerik ve dağıtımı durdurma | İki destek tatbikatı, v1→v1.1 kayıt ve geri dönüş, sahiplik korunur | Zorunlu |
| Telemetri | Aynı sonuç bir kez sayılır, izin yoksa ilgili veri gönderilmez | İzin açık/kapalı, offline kuyruk, sürüm alanları, senaryo raporunun tekrar üretimi | Ölçümlü test öncesi |

Android telefon yayını için 16 Kasım 2026 itibarıyla yeni uygulama hedef API 36. Projedeki minimum SDK 25 değeri hedef SDK yerine geçmez. Gönderim günü tekrar kontrol edilir. [Google Play hedef API tablosu](https://support.google.com/googleplay/android-developer/answer/11926878)

Yayın sonrası kademeli küçük kohort → genişleme. İlk 48 saatte giriş, çökme, P0 kayıt, teslim/restore ve destek kontrolü. P0 görülürse dağıtımı durdur, satış/ilgili varyantı bayrakla kapat, veri ve satın alma hakları korunarak düzeltme paketi çıkar. İlk hafta kampanya ve cihaz kırılımları, ilk tam D30 kohortunda geri dönüş ve gelir. Yeni bölüm ekinde içerik ID, bayrak, varsayılan katalog, migration, QA kaydı ve mağaza metni eşleşir.


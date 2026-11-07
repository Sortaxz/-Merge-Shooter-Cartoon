# FEATURE PRIORITY MATRIX

P 0 ilk yatırım, P 1 çekirdek gelişim, P 2 derinlik/içerik, P 3 prototip kapılı uzun vade. Değer/özgünlük/teknik zorluk 1 düşük–5 yüksek. Puanlar ölçülmüş sonuç değil tasarım değerlendirmesidir. Süre bir deneyimli geliştirici ve gerektiğinde sanat/QA desteği için kişi-gündür; 1 gün=6 odaklı saat. Özellik süreleri kendi entegrasyon/QA'sını içerir, bağımlılıkların hazır olduğunu varsayar.

| ID son eki | Özellik | Grup | Phase | Öncelik | Değer /5 | Özgünlük /5 | Teknik /5 | Maliyet | Süre | Bağımlılık | Başlıca risk |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 001 | Tam tur ve kampanya | 1 | 1 | P 0 | 5 | 2 | 4 | Orta-yüksek | 9–13 | — | Kayıt ve tur yaşam döngüsü |
| 002 | İstihbarat | 1 | 1 | P 0 | 5 | 3 | 2 | Düşük | 4–6 | 001 | UI kalabalığı / zaman farkı |
| 003 | Güvenli merge | 1 | 1 | P 0 | 5 | 3 | 3 | Düşük-orta | 5–8 | 001 | Atomik işlem |
| 004 | İkmal ve ücretli upgrade | 2 | 2 | P 1 | 5 | 3 | 3 | Orta | 7–11 | 001,003 | Çift ödeme / güç eğrisi |
| 005 | Ateş disiplini | 2 | 2 | P 1 | 4 | 4 | 3 | Orta | 5–8 | 001,002 | Tek baskın mod |
| 006 | Kalkan eskortu | 2 | 3 | P 1 | 4 | 4 | 3 | Orta | 6–10 | 001,002,005 | Zırh bonusu sızıntısı |
| 007 | Doktrin seçimi | 3 | 3 | P 1 | 4 | 4 | 4 | Yüksek | 9–14 | 001,002,004 | Karmaşıklık / güç artışı |
| 008 | Enkaz rölesi | 3 | 4 | P 2 | 4 | 5 | 4 | Yüksek | 9–13 | 001,002,003,004 | Escrow / yanlış güven |
| 009 | Boss patterni | 4 | 4 | P 2 | 4 | 4 | 4 | Yüksek | 10–16 | 001,002,005,006 | Kaçınılmaz saldırı hissi |
| 010 | Arşiv ve ustalık | 4 | 4 | P 2 | 4 | 3 | 3 | Orta | 7–11 | 001,004,006 | Ulaşılamayan hedef |
| 011 | Sefer | 4 | 5 | P 3 | 3 | 4 | 5 | Çok yüksek | 15–24 | 001,002,004,007,009,010 | Determinizm / içerik sürümü |
| 012 | Kondansatör | 5 | 5 | P 3 | 3 | 5 | 4 | Yüksek | 8–12 | 001,002,003,005,007 | Slot korumasıyla karışması |

ID'ler `NEW-FEATURE-` ön ekini taşır. Kapsam kararında büyüklük tek ölçüt değildir: 002'nin düşük maliyetli anlaşılabilirlik katkısı, 011'in içerik hacminden önce gelir. 001 özgünlüğü düşük olsa da diğer bütün deneyimlerin zeminidir. 012 özgünlüğü yüksek fakat oyuncu değeri henüz kanıtlanmamış deneydir.

## Yatırım paketleri ve tahmin

| Paket | Özellikler | Doğrudan emek |
|---|---|---|
| Okunur ve güvenli çekirdek | 001–003 | 18–27 kişi-gün |
| Taktik savaş | 004–006 | 18–29 kişi-gün |
| Derinlik ve içerik | 007–010 | 35–54 kişi-gün |
| Uzun vade / deney | 011–012 | 23–36 kişi-gün |
| Ortak son regresyon ve dengeleme | Phase 6 | 8–12 kişi-gün |

Özellik toplamı 94–146, Phase 6 dahil 102–158 kişi-gün. Planlama rezervi ayrıca%25–35 önerilir; hedef cihaz/ekip/içerik kalitesi belirsizliği nedeniyle takvim taahhüdü değildir. Yeni ekip üyelerinin paralel çalışması kişi-gün toplamını otomatik düşürmez. Ayrı maliyet teklifi olmadan para tutarı uydurulmadı.

## Durma / sadeleştirme kapıları

- 001 kayıt güvenilirliği ve retry testi geçmeden kalıcı ödül/ilerleme genişletilmez.
- 005 her dizide baskınsa ikinci mod yerine okunur tek mod ve daha iyi geri bildirim tercih edilir.
- 007 iki kart arasındaki bedel oyuncularca anlatılamıyorsa yeni doktrin eklenmez.
- 008 kurtarma yüzünden risk kararını siliyorsa bedel/kullanım kapsamı daraltılır; otomatik kurtarma yapılmaz.
- 011 temel kampanyaya göre oturum kalitesi kanıtlamadan içerik havuzu büyütülmez.
- 012 anlaşılma eşiğini sağlamazsa kapalı kalır; harcanan emek yayın gerekçesi değildir.

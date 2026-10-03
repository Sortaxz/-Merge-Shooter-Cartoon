# 🎮 GENEL KULLANIM VE ENTEGRASYON REHBERİ
**(Authentication + Save System Birlikteliği)**

Bu belge, oyununuzda **Kimlik Doğrulama (Auth)** ve **Bulut Kayıt (Cloud Save)** sistemlerinin baştan sona nasıl bir bütün olarak çalıştığını adım adım açıklar. 

Oluşturduğumuz mimaride iki sistem de ayrı klasörlerde, kendi işlerinden sorumlu temiz modüllerdir. Ancak `AuthenticationController` ve `SaveManager` aracılığıyla kusursuz bir uyum içinde çalışırlar.

---

## 🎬 ADIM 1: Oyuna Giriş Akışı (Login Screen)

Oyuncu uygulamayı ilk açtığında karşısına Login UI çıkar.

1. Oyuncu **"Guest Login (Misafir Girişi)"** butonuna basar.
2. `AuthenticationController`'daki buton event'i tetiklenir ve ekrandaki butonları kilitler (Spam koruması).
3. `AuthenticationManager`, arka plandaki `FirebaseAuthenticationService` aracılığıyla Firebase'e istek atar.
4. **Sonuç:** Firebase oyuncuya benzersiz bir ID (`UID`) verir. Bu UID, `AuthenticationManager.Instance.PlayerId` içerisine yazılır.

---

## ☁️ ADIM 2: Firebase'den Veri Çekme (Cloud Load)

Login başarılı olduktan hemen sonra, oyun ekranına (Game Screen) **geçmeden önce** senkronizasyon başlar.

1. `AuthenticationController`, girişin başarılı olduğunu görünce şu kodu tetikler:
   `await SaveManager.Instance.LoadGameAsync();`
2. `SaveManager` kendi depolama katmanı olan `CloudSyncStorage`'ı devreye sokar.
3. Sistem, 1. Adımda alınan `UID`'yi kullanarak Firebase Realtime Database'de (Örn: `users/ABCD123/saves/PlayerData`) kayıtlı veri olup olmadığına bakar.
4. **Kayıt Varsa:** İnternetten indirilir, cihazdaki lokal (eski/boş) dosyayı ezer ve oyuna hazır hale gelir.
5. **Kayıt Yoksa (Yeni Oyuncu):** Sistem otomatik olarak `new PlayerData()` oluşturur ve sıfır bakiye ile başlatır.
6. **Ekran Değişimi:** Veriler başarıyla belleğe alındıktan sonra Login UI kapatılır, Game UI açılır.

---

## 🗡️ ADIM 3: Oyun İçi Etkileşimler (Oynanış)

Oyun açıldıktan sonra oyuncunun parası, leveli veya kuleleri değiştiğinde veriler `SaveManager` üzerindeki değişkene işlenir.

```csharp
// Örnek bir silah satın alma durumu
SaveManager.Instance.CurrentPlayerData.Currency -= 50;
SaveManager.Instance.CurrentPlayerData.Towers.Add("Tower_Level_2", new TowerData());
```

Artık bellekteki (RAM) veri değişmiştir. Bunu kalıcı hale getirmek için:

```csharp
// Veriyi cihaza ve buluta kaydet
await SaveManager.Instance.SaveGameAsync();
```

---

## 💾 ADIM 4: Cihaz ve Bulut Kaydı (Local & Cloud Upload)

Siz sadece tek bir kodla (`SaveGameAsync`) kaydet dediğinizde mimari şunları yapar:

1. **İnternet Saati:** Önce hileyi engellemek için `WorldTimeApiProvider` internet üzerinden güncel UTC saatini çeker ve `LastExitTime` içine yazar.
2. **Güvenlik (AES-256):** Veri JSON'a çevrildikten sonra karmaşık bir şifreleme algoritması ile okunamaz hale getirilir.
3. **Cihaza Kayıt (Atomic):** Veri cihaza (.tmp olarak) yazılır, eskisinin yedeği alınır, ve asıl dosyayla değiştirilir. (Elektrik kesilse dahi save bozulmaz).
4. **Buluta Yükleme (Fire & Forget):** Cihaza yazım bittikten hemen sonra, oyun zerre kadar kasmadan arkaplanda bu şifreli JSON dizilimi Firebase Database'deki ilgili oyuncu (UID) alanına yüklenir.

---

## 🔗 ADIM 5: Hesabın Kaybolmaması (Account Linking)

Bir gün oyuncu "Oyunumu silersem her şeyim gider, Google hesabıma bağlayayım" derse, Ayarlar menüsünde "Google ile Bağlan" butonuna basar.

1. UI, Google'ın eklentisinden dönen token'ı sisteme verir:
   `await AuthenticationManager.Instance.LinkGoogleAccountAsync(token);`
2. Firebase, mevcut Guest hesabını alıp Google kimliği ile birleştirir.
3. **Önemli Kısım:** Oyuncunun Firebase `UID`'si değişmediği için (ABC12345 olarak kaldığı için), daha önce Cloud'da kaydettiğimiz `users/ABC12345/saves/...` verilerine aynen erişmeye devam eder. Sıfırdan başlamamış olur!

---

## 🛠️ ÖZET KULLANIM LİSTESİ

- Oyuna başlarken: Sistem Inspector'dan bağlandığı için sadece UI panellerini ayarlarsınız.
- Kaydedeceğiniz zaman: `SaveManager.Instance.SaveGameAsync();`
- Veriye erişeceğiniz zaman: `SaveManager.Instance.CurrentPlayerData.Currency`
- Hata çıktıysa: Sistem Console'a kırmızılarla değil, anlamlı ve uygulamanın çökmesini önleyen sarı `Warning`'lerle hatayı yazar ve lokal/cihaz verisine geri döner (Offline Fallback).

İki sistem, tek bir sarmalayıcı (Decorator) olan `CloudSyncStorage` üzerinden birbirine muazzam bir esneklikle bağlıdır!

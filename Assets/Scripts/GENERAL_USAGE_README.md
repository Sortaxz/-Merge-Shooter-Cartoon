# 🎮 GENEL KULLANIM VE ENTEGRASYON REHBERİ
**(Authentication + Save System Birlikteliği)**

Bu belge, oyununuzda **Kimlik Doğrulama (Auth)** ve **Bulut Kayıt (Cloud Save)** sistemlerinin baştan sona nasıl bir bütün olarak çalıştığını adım adım açıklar. 

Oluşturduğumuz mimaride iki sistem de ayrı klasörlerde, kendi işlerinden sorumlu temiz modüllerdir. Ancak `AuthenticationController` ve `SaveManager` aracılığıyla kusursuz bir uyum içinde çalışırlar.

---

## 🎬 ADIM 1: Sürtünmesiz İlk Açılış ve Giriş Akışı (Zero-Friction Open & Auth)

Oyuncu uygulamayı **ilk kez** açtığında karşısına Login duvarı çıkmaz:

1. `AuthenticationUIController.InitializeStartupRouteAsync()` açılışta `AuthenticationManager.IsExplicitSignInRequired()` bayrağını kontrol eder.
2. Kullanıcı daha önce açıkça çıkış yapmadıysa veya hesabını silmediyse doğrudan `GamePlay` ekranı açılır; arka planda `AuthenticationManager.TryRestorePreviousSessionAsync()` mevcut oturumu geri yükler veya otomatik **Misafir (Guest)** oturumu oluşturur (ağ yoksa `ActivateOfflineGuestFallback()` ile yerel misafir kimliği kullanılır).
3. Kullanıcı **Pause Menüsü -> Hesabı Sil** veya `SignOut()` ile açıkça çıkış yaparsa `Auth_RequireExplicitSignIn` işaretlenir ve bir sonraki açılışta/dönüşte `SignIn` ekranı (`Guest / Google / Facebook / Apple`) gösterilir.
4. **Sonuç:** Firebase veya çevrimdışı misafir modülü oyuncuya benzersiz bir `PlayerId` sağlar.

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

## 🔗 ADIM 5: Hesabın Kaybolmaması ve Ödüllü Bağlama (Account Linking)

Bir gün oyuncu "Oyunumu silersem her şeyim gider, Google/Apple/Facebook hesabıma bağlayayım" derse, **Pause Menüsü** üzerinden **"Hesabı Bağla (+50 Elmas)"** butonuna basar (`PauseMenuController.OpenAccountLinkingFromPause` → `AuthenticationUIController.OpenForAccountLinking()`).

1. UI, sağlayıcıdan dönen token'ı sisteme verir:
   `await AuthenticationManager.Instance.LinkGoogleAccountAsync(idToken, accessToken);`
2. Firebase, mevcut Guest hesabını alıp sosyal kimlikle birleştirir; ilk kez sosyal hesap bağlandığında `AuthenticationManager.TryGrantAccountLinkReward(...)` tek seferlik **+50 Elmas** verir.
3. **Önemli Kısım:** Oyuncunun Firebase `UID`'si değişmediği için daha önce Cloud'da kaydettiğimiz `users/<UID>/saves/...` verilerine aynen erişmeye devam eder. Sıfırdan başlamamış olur!

---

## 🛠️ ÖZET KULLANIM LİSTESİ

- Oyuna başlarken: Sistem Inspector'dan bağlandığı için sadece UI panellerini ayarlarsınız.
- Kaydedeceğiniz zaman: `SaveManager.Instance.SaveGameAsync();`
- Veriye erişeceğiniz zaman: `SaveManager.Instance.CurrentPlayerData.Currency`
- Hata çıktıysa: Sistem Console'a kırmızılarla değil, anlamlı ve uygulamanın çökmesini önleyen sarı `Warning`'lerle hatayı yazar ve lokal/cihaz verisine geri döner (Offline Fallback).

İki sistem, tek bir sarmalayıcı (Decorator) olan `CloudSyncStorage` üzerinden birbirine muazzam bir esneklikle bağlıdır!

---

## 🎯 ADIM 6: İlk Açılış Mikro-Öğretici ve Görsel Sunum (Adım 10 & 10A)

Seviye 1–2 için eklenen mikro-öğretici (`MicroTutorialController`) ve görsel sunum (`TutorialPointerPresenter`) mevcut kayıt sistemiyle doğrudan entegredir:

1. **Kurulum:** `Tools -> Setup Micro-Tutorial & Merge Preview In Trail Scene` menüsü `Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab` ve `TutorialPointerPresenter` bileşenini `Trail.unity` sahnesindeki `MicroTutorialSystem` nesnesine bağlar.
2. **İlerleme ve Kalıcılık:** Oyuncunun tamamladığı adım `PlayerData.TutorialStep` ve tamamlanma durumu `PlayerData.TutorialCompleted` (+ `PlayerPrefs` fallback) içinde saklanır; `Atla (Skip)` seçildiğinde öğretici kalıcı olarak kapanır ve savaş sayacı/düşman spawn'ı serbest kalır.
3. **Sıfırlama (Test İçin):** Editörde `Tools -> Reset Tutorial & Local Saves (Fresh Test)` komutu yerel kayıtları ve öğretici durumunu sıfırlar. (Ayrıntı: [`Assets/Scripts/UI/Tutorial/README.md`](UI/Tutorial/README.md))

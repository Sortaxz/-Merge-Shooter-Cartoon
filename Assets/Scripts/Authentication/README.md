# 🔐 Firebase Giriş Yapma (Authentication) Sistemi Rehberi

Bu rehber, oyunda giriş yapma ekranını ve bulut kayıt sistemini kullanmak için hem **Firebase'in web sitesinde** hem de **Unity'de** neler yapmanız gerektiğini adım adım, en basit haliyle anlatır.

---

## 🟢 BÖLÜM 1: Firebase Web Sitesinde (Console) Yapılacaklar

Bu sistemi kullanmak için önce Google Firebase'de projenizi oluşturmalısınız.

### Adım 1: Projeyi Oluşturma
1. İnternet tarayıcınızdan **[Firebase Console](https://console.firebase.google.com/)** adresine gidin.
2. Ekranda ortadaki **"Add project (Proje ekle)"** butonuna tıklayın.
3. Projenize bir isim verin (Örn: `MergeShooter`) ve kurulum adımlarını geçerek projeyi oluşturun.

### Adım 2: Unity Projeni Firebase'e Bağlama
1. Projenizin ana ekranında kocaman bir **Unity ikonu** göreceksiniz. Ona tıklayın.
2. "Register App" kısmına projenizin paket adını yazın (Bunu Unity'de `Player Settings -> Package Name` kısmından bulabilirsiniz, Örn: `com.Sirketiniz.MergeShooter`).
3. Kaydet dediğinizde size **`google-services.json`** adında ufak bir dosya indirecektir.
4. Bu dosyayı bilgisayarınızdan tutup **Unity'nin içine (Assets klasörüne)** sürükleyip bırakın. *(Oyununuzun Firebase'e hangi projeyle bağlanacağını bu dosya söyler).*
5. Aynı ekranda Firebase size **"Firebase Unity SDK"** adında bir ZIP dosyası indirtecektir. Bunu indirin, birazdan lazım olacak.

### Adım 3: Misafir Girişini (Guest Login) Aktif Etme
1. Firebase Console sol menüsünden **Build -> Authentication** sekmesine tıklayın.
2. Ekranda çıkan **"Get Started (Başla)"** butonuna basın.
3. Üst kısımdan **"Sign-in method"** sekmesine gelin.
4. Karşınıza çıkan listeden **"Anonymous (Misafir)"** seçeneğine tıklayın ve **"Enable (Aktif et)"** diyerek kaydedin.
*Bunu yapmazsanız, oyuncularınız hesap bağlamadan "Misafir" olarak oyuna giremezler.*

### Adım 4: Bulut Kaydını (Database) Aktif Etme
1. Sol menüden **Build -> Realtime Database** sekmesine tıklayın.
2. **"Create Database"** butonuna basın ve çıkan uyarıları onaylayarak geçin.
3. Kurulum bitince üstten **"Rules (Kurallar)"** sekmesine gelin.
4. İçerideki kodu silip yerine aynen şunu yapıştırın:
   ```json
   {
     "rules": {
       "users": {
         "$uid": {
           ".read": "$uid === auth.uid",
           ".write": "$uid === auth.uid"
         }
       }
     }
   }
   ```
5. **Publish (Yayınla)** diyerek kaydedin. 
*Bu ayar; oyuncuların başkasının parasını veya kulesini değiştirmesini yasaklar, sadece giriş yapmış olan kişi **kendi** eşyalarını kaydedebilir.*

---

## 🟢 BÖLÜM 2: Unity İçerisinde Yapılacaklar

Web sitesiyle işimiz bitti, şimdi Unity'yi ayarlıyoruz.

### Adım 1: Paketleri (SDK) Kurma
1. Birinci bölümde indirdiğiniz **Firebase SDK ZIP** dosyasını masaüstünde bir klasöre çıkartın.
2. Klasörün içinde `dotnet4` klasörüne girin ve şu **iki paketi** tutup Unity'ye (Project sekmesine) sürükleyin:
   - `FirebaseAuth.unitypackage`
   - `FirebaseDatabase.unitypackage`
3. Çıkan ekranlarda "Import" ve eğer sorarsa "Auto-Resolution (Otomatik Onar)" diyerek kurulumun bitmesini bekleyin.

### Adım 2: Kodu Aktif Etme
1. Unity'de sol üstten **Edit -> Project Settings -> Player** menüsüne gidin.
2. **Other Settings** sekmesini aşağıya doğru bayağı kaydırın ve **Scripting Define Symbols** yazan kutucuğu bulun.
3. Kutuya büyük harflerle **`FIREBASE_ENABLED`** yazın ve klavyeden Enter'a (veya alttaki Apply tuşuna) basın.
*Bu işlem projeyi yeniden yükleyecek ve kodlarımızın içindeki gerçek Firebase bağlantılarını aktif edecektir.*

### Adım 3: Sahneyi ve Butonları Hazırlama
Oyuncunun tıklayacağı ekranı hazırlamak kod yazmayı gerektirmez:

1. Oyununuzun açıldığı ilk sahnede sağ tıklayıp boş bir `Create Empty` yapın ve adını `Managers` koyun.
2. Bu Managers objesine `SaveManager` ve `AuthenticationManager` scriptlerini tutup sürükleyin.
3. Canvas içerisine bir Panel (Login Ekranı) oluşturun. İçine bir **Giriş Butonu**, bir **Hata Yazısı** (Text) ve bir **Yükleniyor** (Loading) görseli koyun.
4. Bu Login Paneline `AuthenticationController` scriptini atın.
5. Inspector'a (sağ tarafa) baktığınızda bu scriptin sizden bazı şeyler istediğini göreceksiniz. İlgili yerlere az önce oluşturduğunuz Butonu, Hata Yazısını ve Loading görselini sürükleyip bırakın.
6. Giriş başarılı olduğunda Login ekranının kapanıp asıl oyunun açılması için **"Login Screen"** ve **"Game Screen"** boşluklarına ilgili panelleri sürükleyin.

**Tebrikler! İşlem bu kadar.** 
Şu anda Play tuşuna basıp oluşturduğunuz butona tıkladığınızda; sistem otomatik olarak internete çıkacak, Firebase'den yeni bir kimlik numarası (UID) alacak, varsa eski kayıtlarınızı indirecek ve oyunu başlatacaktır.

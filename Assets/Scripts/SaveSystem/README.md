# 💾 Runtime Generic Save System for Unity

Bu sistem, oyun projelerinde verilerin **güvenli**, **şifreli**, **çökmelere karşı dayanıklı (Atomic Save)** ve **Bulut (Firebase) Senkronizasyonlu** bir şekilde kaydedilmesini sağlayan tamamen Runtime (oyun-içi) odaklı bir mimaridir. 

Sistem hiçbir Unity Editor koduna veya sabit (hard-coded) veri modellerine bağlı değildir. Tamamen **Generic** olarak çalışır.

---

## 🚀 1. Kurulum ve Başlatma (Initialization)
Sistem **Dependency Injection (DI)** prensibiyle çalışır. `SaveManager.cs` içerisinde sistemi bir kere ayağa kaldırmanız yeterlidir.

```csharp
private void InitializeSystem()
{
    // 1. Serialization (JSON)
    ISerializer serializer = new JsonSerializer();
    
    // 2. Encryption (AES-256)
    ISaveEncryptor encryptor = new AesEncryptor("MySuperSecretKeyForSaveFile12345", "MySuperSecretIV0");
    
    // 3. Storage (Disk + Firebase Cloud Senkronizasyonu)
    ISaveStorage localStorage = new DiskSaveStorage();
    SaveSystem.Cloud.ICloudSyncService cloudService = new SaveSystem.Cloud.FirebaseRealtimeSyncService();
    
    // CloudSyncStorage, diske yazılan veriyi arkaplanda otomatik Firebase'e atar.
    ISaveStorage storage = new CloudSyncStorage(
        localStorage, 
        cloudService, 
        () => AuthenticationManager.Instance != null ? AuthenticationManager.Instance.PlayerId : string.Empty
    );

    // 4. Sistemi Birleştir
    _saveSystem = new DefaultSaveSystem(serializer, encryptor, storage);
}
```

---

## ☁️ 2. Cloud (Firebase) Senkronizasyonu Nasıl Çalışır?
`CloudSyncStorage` sınıfı (Sarmalayıcı/Decorator mantığı ile) yerel kayıt sistemiyle bulut kayıt sistemini birleştirir.
- **Yükleme (Load):** `SaveManager.Instance.LoadGameAsync()` çağrıldığında sistem önce Firebase'e bakar. Eğer bulutta güncel kayıt varsa onu indirir, lokaldeki save dosyasını ezer ve belleğe güncel dosyayı yükler. (İnternet yoksa lokalden devam eder).
- **Kaydetme (Save):** Siz normal bir kayıt attığınızda (`SaveManager.Instance.SaveGameAsync()`), veri cihaza atomik olarak güvenle kaydedilir. Hemen ardından oyun donmadan (asenkron olarak) Firebase Realtime Database'e (`users/{uid}/saves/...`) yüklenir.

---

## 💾 3. Veri Kaydetme (Save) ve Yükleme (Load)

Kullanımı son derece basittir. İstediğiniz herhangi bir **sınıfı** kaydedebilirsiniz.

### Yükleme (Load)
```csharp
PlayerData myData = await _saveSystem.LoadAsync<PlayerData>();
```
> 💡 **Not:** Daha önce oluşturulmuş bir save dosyası yoksa, sistem null döndürmez! Çökmeleri engellemek için `new PlayerData()` oluşturup size verir.

### Kaydetme (Save)
```csharp
myData.Currency += 100;
bool basarili = await _saveSystem.SaveAsync(myData); // Cihaza + Cloud'a yazar
```

---

## 🧱 4. Yeni Veri Sınıfları (Data Models) Oluşturmak
Sistem `PlayerData` sınıfına özel değildir. İstediğiniz yapıyı kaydedebilirsiniz (Örn: `InventoryData`, `SettingsData`). Tek kural sınıfın MonoBehaviour olmamasıdır.

---

## 🔄 5. Versiyonlama ve Göç (Migration) Sistemi
Oyununuza yeni özellik eklendiğinde, modelinize `IMigratable` interface'ini eklerseniz sistem eski save okunduğunda otomatik geçiş yapar.

```csharp
public class PlayerData : IMigratable
{
    public int Version { get; set; } = 1;
    [Newtonsoft.Json.JsonIgnore]
    public int CurrentVersion => 2; 

    public int Gems { get; set; } 

    // Sistem eski save okuduğunda OTOMATİK çalıştırır
    public void Migrate()
    {
        if (Version < 2)
        {
            Gems = 100; // Telafi
            Version = 2;
        }
    }
}
```

---

## 🌍 6. Zaman Hilesi Koruması (Time Provider)
Oyuncuların cihazın saatini ileri almasını engellemek için:
```csharp
DateTime gercekZaman = await _timeProvider.GetCurrentUtcTimeAsync();
myData.LastExitTime = gercekZaman;
```

---

## 🛡️ 7. Dosya Koruması (Atomic Save)
DiskSaveStorage cihazda işlem yaparken batarya biterse save dosyasının bozulmaması için **Atomic Save** kullanır: Yeni veriyi `.tmp` olarak yazar, ardından orijinal `.save` dosyasını değiştirir. Eski verinin bozulması imkansız hale gelir.

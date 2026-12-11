using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Authentication.Core;
using Authentication.Models;
using Authentication.FirebaseImpl;

namespace Authentication.Managers
{
    public class AuthenticationManager : MonoBehaviour
    {
        public const string HasSignedInPrefKey = "Auth_HasSignedIn";
        public const string LastAuthProviderPrefKey = "Auth_LastProvider";
        public const string ExplicitSignInRequiredPrefKey = "Auth_RequireExplicitSignIn";
        public const string LocalGuestIdPrefKey = "Auth_LocalGuestId";
        public const string AccountLinkRewardClaimedPrefKey = "Auth_AccountLinkRewardClaimed";
        public const int AccountLinkGemReward = 50;

        public static AuthenticationManager Instance { get; set; }

        private IAuthenticationService _authService;
        private readonly object _initLock = new object();
        private Task<bool> _sharedInitTask;
        private CancellationTokenSource _lifetimeCts;
        private bool _isDestroyed;
        private string _offlineGuestPlayerId = string.Empty;

        public AuthenticationState CurrentState =>
            !string.IsNullOrEmpty(_offlineGuestPlayerId)
                ? AuthenticationState.SignedIn
                : (_authService?.CurrentState ?? AuthenticationState.Uninitialized);

        public string PlayerId =>
            !string.IsNullOrEmpty(_authService?.PlayerId)
                ? _authService.PlayerId
                : _offlineGuestPlayerId;

        public bool IsOfflineGuestSession =>
            !string.IsNullOrEmpty(_offlineGuestPlayerId) && string.IsNullOrEmpty(_authService?.PlayerId);

        public bool IsInitialized => (_authService != null && _authService.IsInitialized) || !string.IsNullOrEmpty(_offlineGuestPlayerId);

        public event Action<AuthenticationState> OnAuthenticationStateChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying)
                {
                    DontDestroyOnLoad(gameObject);
                }

                _lifetimeCts = new CancellationTokenSource();
                SetAuthenticationService(new FirebaseAuthenticationService());
            }
            else if (Instance != this)
            {
                // Aynı GameObject üzerinde başka yöneticiler (örn. SaveManager) varsa GameObject'i değil yalnızca kopya bileşeni yok et
                if (GetComponents<Component>().Length > 2)
                {
                    Destroy(this);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        /// <summary>
        /// Yönetici kapatıldığında aktif kimlik doğrulama servisini ve abonelikleri temizler (B14).
        /// </summary>
        public void Shutdown()
        {
            _isDestroyed = true;

            if (Instance == this)
            {
                Instance = null;
            }

            if (_lifetimeCts != null)
            {
                try
                {
                    _lifetimeCts.Cancel();
                    _lifetimeCts.Dispose();
                }
                catch
                {
                    // Ignore disposal errors
                }
                _lifetimeCts = null;
            }

            DisposeCurrentService();
        }

        /// <summary>
        /// Sahnede AuthenticationManager yoksa veya Instance henüz atanmamışsa güvenli şekilde bulur/oluşturur.
        /// </summary>
        public static AuthenticationManager EnsureInstance()
        {
            if (Instance != null && !Instance._isDestroyed)
                return Instance;

            AuthenticationManager existing = FindAnyObjectByType<AuthenticationManager>(FindObjectsInactive.Include);
            if (existing != null && !existing._isDestroyed)
            {
                Instance = existing;
                if (!existing.gameObject.activeSelf)
                {
                    existing.gameObject.SetActive(true);
                }
                if (existing._authService == null)
                {
                    existing._lifetimeCts = new CancellationTokenSource();
                    existing.SetAuthenticationService(new FirebaseAuthenticationService());
                }
                return existing;
            }

            GameObject go = new GameObject("AuthenticationManager");
            return go.AddComponent<AuthenticationManager>();
        }
        /// <summary>
        /// Bağımlılık enjeksiyonu veya testler için kimlik doğrulama servisini güvenli şekilde atar (önceden varsa Dispose eder).
        /// </summary>
        public void SetAuthenticationService(IAuthenticationService service)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));

            DisposeCurrentService();

            if (_lifetimeCts == null)
            {
                _lifetimeCts = new CancellationTokenSource();
            }

            _authService = service;
            _authService.OnStateChanged += HandleServiceStateChanged;
        }

        private void DisposeCurrentService()
        {
            lock (_initLock)
            {
                _sharedInitTask = null;
            }

            if (_authService != null)
            {
                _authService.OnStateChanged -= HandleServiceStateChanged;
                _authService.Dispose();
                _authService = null;
            }
        }

        private void HandleServiceStateChanged(AuthenticationState state)
        {
            if (!_isDestroyed)
            {
                OnAuthenticationStateChanged?.Invoke(state);
            }
        }

        /// <summary>
        /// Paralel çağrılarda tek paylaşılan Task döndürür; başlatma tamamlanmadan asla true dönmez (B14).
        /// </summary>
        public Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_isDestroyed || _authService == null)
            {
                return Task.FromResult(false);
            }

            lock (_initLock)
            {
                if (_authService.IsInitialized)
                {
                    return Task.FromResult(true);
                }

                if (_sharedInitTask != null)
                {
                    return _sharedInitTask;
                }

                _sharedInitTask = InitializeSharedInternalAsync(cancellationToken);
                return _sharedInitTask;
            }
        }

        private async Task<bool> InitializeSharedInternalAsync(CancellationToken externalToken)
        {
            CancellationToken effectiveToken = externalToken;
            CancellationTokenSource linked = null;

            if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
            {
                linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token, externalToken);
                effectiveToken = linked.Token;
            }

            try
            {
                bool ok = await _authService.InitializeAsync(effectiveToken);
                if (!ok || _isDestroyed || effectiveToken.IsCancellationRequested)
                {
                    lock (_initLock)
                    {
                        _sharedInitTask = null;
                    }
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthenticationManager] InitializeAsync hatası: {ex.Message}");
                lock (_initLock)
                {
                    _sharedInitTask = null;
                }
                return false;
            }
            finally
            {
                linked?.Dispose();
            }
        }

        public async Task<AuthenticationResult> SignInAsGuestAsync()
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            return await _authService.SignInAnonymouslyAsync();
        }

        public async Task<AuthenticationResult> SignInWithGoogleAsync(string idToken = "", string accessToken = "")
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            return await _authService.SignInWithGoogleAsync(idToken, accessToken);
        }

        public async Task<AuthenticationResult> SignInWithFacebookAsync(string accessToken = "")
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            return await _authService.SignInWithFacebookAsync(accessToken);
        }

        public async Task<AuthenticationResult> SignInWithAppleAsync(string idToken = "", string rawNonce = "")
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            return await _authService.SignInWithAppleAsync(idToken, rawNonce);
        }

        public async Task<AuthenticationResult> LinkGoogleAccountAsync(string idToken, string accessToken)
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            var result = await _authService.LinkWithGoogleAsync(idToken, accessToken);
            if (result != null && result.Success)
            {
                _offlineGuestPlayerId = string.Empty;
                SaveSignedInSession(AuthenticationProvider.Google);
                TryGrantAccountLinkReward(AuthenticationProvider.Google);
            }
            return result;
        }

        public async Task<AuthenticationResult> LinkFacebookAccountAsync(string accessToken)
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            var result = await _authService.LinkWithFacebookAsync(accessToken);
            if (result != null && result.Success)
            {
                _offlineGuestPlayerId = string.Empty;
                SaveSignedInSession(AuthenticationProvider.Facebook);
                TryGrantAccountLinkReward(AuthenticationProvider.Facebook);
            }
            return result;
        }

        public async Task<AuthenticationResult> LinkAppleAccountAsync(string idToken, string rawNonce)
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            var result = await _authService.LinkWithAppleAsync(idToken, rawNonce);
            if (result != null && result.Success)
            {
                _offlineGuestPlayerId = string.Empty;
                SaveSignedInSession(AuthenticationProvider.Apple);
                TryGrantAccountLinkReward(AuthenticationProvider.Apple);
            }
            return result;
        }

        public async Task<string> GetBackendIdTokenAsync()
        {
            if (!await EnsureInitializedAsync())
                return string.Empty;

            return await _authService.GetIdTokenAsync();
        }

        public void SignOut()
        {
            _offlineGuestPlayerId = string.Empty;
            ClearSavedSession();
            SetExplicitSignInRequired(true);
            _authService?.SignOut();
        }

        /// <summary>
        /// Aktif hesaba ait tüm bulut (Firebase Auth + Realtime DB), yerel kayıt dosyaları ve PlayerPrefs verilerini kalıcı olarak siler.
        /// ÖNEMLİ: Veritabanı kuralları ($uid === auth.uid) nedeniyle önce DB/Save verileri, ardından Auth kullanıcısı silinir.
        /// </summary>
        public async Task<bool> DeleteAccountAsync()
        {
            string targetUserId = PlayerId;
            bool dbCleared = true;

            if (SaveSystem.SaveManager.Instance != null)
            {
                dbCleared = await SaveSystem.SaveManager.Instance.DeleteAllAccountDataAsync(targetUserId);
            }

            bool authDeleted = true;
            if (_authService != null)
            {
                authDeleted = await _authService.DeleteAccountAsync();
            }

            _offlineGuestPlayerId = string.Empty;
            ClearSavedSession();
            PlayerPrefs.DeleteKey(LocalGuestIdPrefKey);
            PlayerPrefs.DeleteKey(AccountLinkRewardClaimedPrefKey);
            SetExplicitSignInRequired(true);
            return dbCleared && authDeleted;
        }

        /// <summary>
        /// Oyuncunun daha önce başarılı bir giriş yapıp yapmadığını döner.
        /// </summary>
        public static bool HasSavedSignInSession()
        {
            return PlayerPrefs.GetInt(HasSignedInPrefKey, 0) == 1;
        }

        public static bool IsExplicitSignInRequired()
        {
            return PlayerPrefs.GetInt(ExplicitSignInRequiredPrefKey, 0) == 1;
        }

        public static void SetExplicitSignInRequired(bool required)
        {
            PlayerPrefs.SetInt(ExplicitSignInRequiredPrefKey, required ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool HasClaimedAccountLinkReward()
        {
            return PlayerPrefs.GetInt(AccountLinkRewardClaimedPrefKey, 0) == 1;
        }

        public static void SaveSignedInSession(AuthenticationProvider provider)
        {
            PlayerPrefs.SetInt(HasSignedInPrefKey, 1);
            PlayerPrefs.SetInt(LastAuthProviderPrefKey, (int)provider);
            PlayerPrefs.SetInt(ExplicitSignInRequiredPrefKey, 0);
            PlayerPrefs.Save();
        }

        public static void ClearSavedSession()
        {
            PlayerPrefs.DeleteKey(HasSignedInPrefKey);
            PlayerPrefs.DeleteKey(LastAuthProviderPrefKey);
            PlayerPrefs.Save();
        }

        public static AuthenticationProvider GetLastSavedProvider()
        {
            int raw = PlayerPrefs.GetInt(LastAuthProviderPrefKey, (int)AuthenticationProvider.Anonymous);
            return Enum.IsDefined(typeof(AuthenticationProvider), raw)
                ? (AuthenticationProvider)raw
                : AuthenticationProvider.Anonymous;
        }

        /// <summary>
        /// Mevcut oturumun Misafir (veya çevrimdışı misafir) olup olmadığını döner.
        /// </summary>
        public bool IsGuestSession()
        {
            if (IsOfflineGuestSession)
                return true;

            if (!HasSavedSignInSession())
                return true;

            return GetLastSavedProvider() == AuthenticationProvider.Anonymous;
        }

        /// <summary>
        /// Sosyal hesap bağlama tamamlandığında tek seferlik Elmas ödülünü (+50 Gems) verir.
        /// </summary>
        public static bool TryGrantAccountLinkReward(AuthenticationProvider provider)
        {
            if (provider == AuthenticationProvider.Anonymous)
                return false;

            if (HasClaimedAccountLinkReward())
                return false;

            PlayerPrefs.SetInt(AccountLinkRewardClaimedPrefKey, 1);
            PlayerPrefs.Save();

            if (Game.CurrencyManager.Instance != null)
            {
                Game.CurrencyManager.Instance.AddGems(AccountLinkGemReward, saveImmediately: true);
            }

            Debug.Log($"[AuthenticationManager] Sosyal hesap bağlama ödülü verildi: +{AccountLinkGemReward} Elmas ({provider}).");
            return true;
        }

        /// <summary>
        /// Açılışta sürtünmesiz giriş (Zero-Friction First Open) uygular:
        /// - Kullanıcı açıkça çıkış yapmadıysa veya hesabını silmediyse, önceki oturumu geri yükler
        ///   veya ilk açılışta otomatik Misafir oturumu açar (ağ yoksa yerel misafir fallback'i ile devam eder).
        /// </summary>
        public async Task<bool> TryRestorePreviousSessionAsync()
        {
            if (IsExplicitSignInRequired())
                return false;

            bool initialized = await EnsureInitializedAsync();
            if (initialized && CurrentState == AuthenticationState.SignedIn && !string.IsNullOrEmpty(_authService?.PlayerId))
            {
                _offlineGuestPlayerId = string.Empty;
                SaveSignedInSession(GetLastSavedProvider());
                return true;
            }

            if (initialized)
            {
                AuthenticationResult result = await SignInAsGuestAsync();
                if (result != null && result.Success)
                {
                    _offlineGuestPlayerId = string.Empty;
                    SaveSignedInSession(AuthenticationProvider.Anonymous);
                    return true;
                }
            }

            // Ağ veya Firebase başlatma başarısız olsa bile ilk açılışta oyuna sürtünmesiz giriş (Offline Guest Fallback)
            ActivateOfflineGuestFallback();
            return true;
        }

        private void ActivateOfflineGuestFallback()
        {
            string localId = PlayerPrefs.GetString(LocalGuestIdPrefKey, string.Empty);
            if (string.IsNullOrEmpty(localId))
            {
                localId = $"local_guest_{Guid.NewGuid():N}".Substring(0, 20);
                PlayerPrefs.SetString(LocalGuestIdPrefKey, localId);
            }

            _offlineGuestPlayerId = localId;
            SaveSignedInSession(AuthenticationProvider.Anonymous);
            OnAuthenticationStateChanged?.Invoke(AuthenticationState.SignedIn);
            Debug.Log($"[AuthenticationManager] Çevrimdışı Misafir oturumu etkinleştirildi: {_offlineGuestPlayerId}");
        }

        private async Task<bool> EnsureInitializedAsync()
        {
            if (_isDestroyed || _authService == null)
                return false;

            if (_authService.IsInitialized)
                return true;

            // Başlatma devam ediyorsa veya henüz başlamadıysa aynı paylaşılan Task'ı bekler (B14)
            return await InitializeAsync();
        }
    }
}

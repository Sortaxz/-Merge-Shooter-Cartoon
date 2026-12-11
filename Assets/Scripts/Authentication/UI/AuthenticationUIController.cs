using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Authentication.Managers;
using Authentication.Models;
using UI;

namespace Authentication.UI
{
    public class AuthenticationUIController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button _btnGuestLogin;
        [SerializeField] private Button _btnGoogleLogin;
        [SerializeField] private Button _btnFacebookLogin;
        [SerializeField] private Button _btnAppleLogin;

        [Header("Feedback UI")]
        [SerializeField] private GameObject _loadingIndicator;
        [SerializeField] private Text _txtErrorMessage;

        [Header("Geliştirme / SDK Yokken Yedek Giriş")]
        [Tooltip("Native Google/Facebook SDK tokenı henüz bağlanmadığında Editör/Development ortamında Misafir oturumu ile girişe izin verir.")]
        [SerializeField] private bool _fallbackToGuestWhenSocialTokenMissing = true;

        public event Action OnAuthenticationStarted;
        public event Action<AuthenticationResult> OnAuthenticationCompleted;
        public event Action<string> OnAuthenticationFailed;

        public bool IsProcessing => _isProcessing;

        private bool _isProcessing = false;
        private bool _isDestroyed = false;
        private bool _isAccountLinkingMode = false;

        /// <summary>
        /// Testlerde kayıt yükleme ve sahne geçişini deterministik doğrulamak için isteğe bağlı kancalar.
        /// </summary>
        public Func<Task> PostLoginPrepareOverride { get; set; }

        /// <summary>
        /// Pause veya Seviye 3+ teşvikinden sosyal hesap bağlama amacıyla SignIn ekranını açar.
        /// </summary>
        public void OpenForAccountLinking()
        {
            _isAccountLinkingMode = true;
            ClearError();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.SignIn);
            }
        }

        private void Start()
        {
            if (_btnGuestLogin != null) _btnGuestLogin.onClick.AddListener(OnGuestLoginClicked);
            if (_btnGoogleLogin != null) _btnGoogleLogin.onClick.AddListener(OnGoogleLoginClicked);
            if (_btnFacebookLogin != null) _btnFacebookLogin.onClick.AddListener(OnFacebookLoginClicked);
            if (_btnAppleLogin != null) _btnAppleLogin.onClick.AddListener(OnAppleLoginClicked);

            SetLoadingState(false);
            ClearError();

            _ = InitializeStartupRouteAsync();
        }

        /// <summary>
        /// Sürtünmesiz İlk Açılış (Zero-Friction First Open):
        /// Kullanıcı açıkça çıkış yapmadıysa veya hesabını silmediyse Login duvarı göstermeden
        /// otomatik Misafir oturumuyla doğrudan GamePlay'e geçer; aksi halde SignIn ekranını açar.
        /// </summary>
        public async Task<bool> InitializeStartupRouteAsync()
        {
            if (_isDestroyed) return false;

            bool explicitSignInRequired = AuthenticationManager.IsExplicitSignInRequired();
            if (!explicitSignInRequired && UIManager.Instance != null)
            {
                // İlk açılış veya mevcut oturumda Login duvarı göstermeden doğrudan GamePlay'e geç
                UIManager.Instance.OpenScreen(ScreenType.GamePlay);
            }

            SetLoadingState(true);
            try
            {
                var auth = AuthenticationManager.EnsureInstance();
                bool restored = await auth.TryRestorePreviousSessionAsync();
                if (_isDestroyed) return false;

                if (restored)
                {
                    if (PostLoginPrepareOverride != null)
                    {
                        await PostLoginPrepareOverride();
                    }
                    else if (SaveSystem.SaveManager.Instance != null)
                    {
                        await SaveSystem.SaveManager.Instance.LoadGameAsync();
                    }

                    if (_isDestroyed) return false;

                    TransitionToGame();
                    return true;
                }

                if (UIManager.Instance != null)
                {
                    UIManager.Instance.OpenScreen(ScreenType.SignIn);
                }
                return false;
            }
            finally
            {
                if (!_isDestroyed)
                {
                    SetLoadingState(false);
                }
            }
        }

        private void OnDestroy()
        {
            _isDestroyed = true;

            if (_btnGuestLogin != null) _btnGuestLogin.onClick.RemoveListener(OnGuestLoginClicked);
            if (_btnGoogleLogin != null) _btnGoogleLogin.onClick.RemoveListener(OnGoogleLoginClicked);
            if (_btnFacebookLogin != null) _btnFacebookLogin.onClick.RemoveListener(OnFacebookLoginClicked);
            if (_btnAppleLogin != null) _btnAppleLogin.onClick.RemoveListener(OnAppleLoginClicked);
        }

        public async void OnGuestLoginClicked()
        {
            await ProcessSignInFlowAsync(() =>
            {
                var auth = AuthenticationManager.EnsureInstance();
                return auth.SignInAsGuestAsync();
            });
        }

        public async void OnGoogleLoginClicked()
        {
            // NOTE: When Google SDK is added, fetch token here first, then pass it to AuthenticationManager.
            string idToken = string.Empty;
            await ProcessSignInFlowAsync(() =>
            {
                var auth = AuthenticationManager.EnsureInstance();
                if (string.IsNullOrEmpty(idToken) && _fallbackToGuestWhenSocialTokenMissing && (Application.isEditor || Debug.isDebugBuild))
                {
                    Debug.Log("[AuthController] Google SDK henüz bağlı değil; geliştirme/editör ortamında Misafir oturumu ile giriş yapılıyor.");
                    return auth.SignInAsGuestAsync();
                }

                if (_isAccountLinkingMode && !auth.IsOfflineGuestSession && auth.CurrentState == AuthenticationState.SignedIn)
                {
                    return auth.LinkGoogleAccountAsync(idToken, string.Empty);
                }

                return auth.SignInWithGoogleAsync(idToken);
            });
        }

        public async void OnFacebookLoginClicked()
        {
            // NOTE: Fetch actual Facebook token here when SDK is available.
            string accessToken = string.Empty;
            await ProcessSignInFlowAsync(() =>
            {
                var auth = AuthenticationManager.EnsureInstance();
                if (string.IsNullOrEmpty(accessToken) && _fallbackToGuestWhenSocialTokenMissing && (Application.isEditor || Debug.isDebugBuild))
                {
                    Debug.Log("[AuthController] Facebook SDK henüz bağlı değil; geliştirme/editör ortamında Misafir oturumu ile giriş yapılıyor.");
                    return auth.SignInAsGuestAsync();
                }

                if (_isAccountLinkingMode && !auth.IsOfflineGuestSession && auth.CurrentState == AuthenticationState.SignedIn)
                {
                    return auth.LinkFacebookAccountAsync(accessToken);
                }

                return auth.SignInWithFacebookAsync(accessToken);
            });
        }

        public async void OnAppleLoginClicked()
        {
            string idToken = string.Empty;
            string rawNonce = string.Empty;
            await ProcessSignInFlowAsync(() =>
            {
                var auth = AuthenticationManager.EnsureInstance();
                if (string.IsNullOrEmpty(idToken) && _fallbackToGuestWhenSocialTokenMissing && (Application.isEditor || Debug.isDebugBuild))
                {
                    Debug.Log("[AuthController] Apple SDK henüz bağlı değil; geliştirme/editör ortamında Misafir oturumu ile giriş yapılıyor.");
                    return auth.SignInAsGuestAsync();
                }

                if (_isAccountLinkingMode && !auth.IsOfflineGuestSession && auth.CurrentState == AuthenticationState.SignedIn)
                {
                    return auth.LinkAppleAccountAsync(idToken, rawNonce);
                }

                return auth.SignInWithAppleAsync(idToken, rawNonce);
            });
        }

        /// <summary>
        /// Giriş + kayıt yükleme + sahne hazırlığı tamamen bitene kadar UI işlem kilidini (_isProcessing) korur (B14).
        /// </summary>
        public async Task<bool> ProcessSignInFlowAsync(Func<Task<AuthenticationResult>> signInAction)
        {
            if (_isProcessing || _isDestroyed || signInAction == null)
                return false;

            SetLoadingState(true);
            OnAuthenticationStarted?.Invoke();

            try
            {
                AuthenticationResult result = await signInAction();
                if (_isDestroyed) return false;

                if (result != null && result.Success)
                {
                    AuthenticationManager.SaveSignedInSession(result.Provider);
                    OnAuthenticationCompleted?.Invoke(result);

                    // B14: Kayıt yükleme ve sahne hazırlığı bitene kadar buton kilidi AÇIK kalır.
                    if (PostLoginPrepareOverride != null)
                    {
                        await PostLoginPrepareOverride();
                    }
                    else if (SaveSystem.SaveManager.Instance != null)
                    {
                        await SaveSystem.SaveManager.Instance.LoadGameAsync();
                    }

                    if (_isDestroyed) return false;

                    TransitionToGame();
                    return true;
                }

                string errorCode = result != null ? result.ErrorCode : "UNKNOWN";
                string friendlyMessage = GetFriendlyErrorMessage(errorCode);
                ShowError(friendlyMessage);
                OnAuthenticationFailed?.Invoke(friendlyMessage);
                return false;
            }
            catch (Exception ex)
            {
                if (!_isDestroyed)
                {
                    string friendlyMessage = GetFriendlyErrorMessage("FIREBASE_ERR");
                    ShowError(friendlyMessage);
                    OnAuthenticationFailed?.Invoke(friendlyMessage);
                    Debug.LogError($"[AuthController] Unexpected login exception: {ex.Message}");
                }
                return false;
            }
            finally
            {
                if (!_isDestroyed)
                {
                    SetLoadingState(false);
                }
            }
        }

        private string GetFriendlyErrorMessage(string errorCode)
        {
            switch (errorCode)
            {
                case "PROVIDER_NOT_CONFIGURED":
                    return "Bu giriş yöntemi şu anda kapalıdır. Lütfen misafir (Guest) girişini kullanın.";
                case "NETWORK_ERROR":
                    return "İnternet bağlantınızı kontrol edin ve tekrar deneyin.";
                case "INITIALIZATION_FAILED":
                    return "Sistem başlatılamadı. Lütfen oyunu yeniden başlatın.";
                case "FIREBASE_ERR":
                    return "Sunucu ile bağlantı kurulamadı. Lütfen tekrar deneyin.";
                default:
                    return "Bilinmeyen bir hata oluştu. Lütfen tekrar deneyin.";
            }
        }

        private void SetLoadingState(bool isLoading)
        {
            _isProcessing = isLoading;

            if (_loadingIndicator != null)
            {
                _loadingIndicator.SetActive(isLoading);
            }

            if (_btnGuestLogin != null) _btnGuestLogin.interactable = !isLoading;
            if (_btnGoogleLogin != null) _btnGoogleLogin.interactable = !isLoading;
            if (_btnFacebookLogin != null) _btnFacebookLogin.interactable = !isLoading;
            if (_btnAppleLogin != null) _btnAppleLogin.interactable = !isLoading;

            if (isLoading)
            {
                ClearError();
            }
        }

        private void ShowError(string message)
        {
            if (_txtErrorMessage != null)
            {
                _txtErrorMessage.text = message;
                _txtErrorMessage.gameObject.SetActive(true);
            }
        }

        private void ClearError()
        {
            if (_txtErrorMessage != null)
            {
                _txtErrorMessage.text = string.Empty;
                _txtErrorMessage.gameObject.SetActive(false);
            }
        }

        private void TransitionToGame()
        {
            _isAccountLinkingMode = false;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.GamePlay);
            }
            else
            {
                Debug.Log($"[AuthController] Oyuna giriş yapıldı! PlayerID: {(AuthenticationManager.Instance != null ? AuthenticationManager.Instance.PlayerId : string.Empty)}");
            }
        }
    }
}

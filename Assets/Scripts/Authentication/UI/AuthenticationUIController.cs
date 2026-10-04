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
        [SerializeField] private Text _txtErrorMessage; // Veya TMP_Text

        // Screens are now managed via UIManager

        // Events for external systems (e.g., animations, sound effects)
        public event Action OnAuthenticationStarted;
        public event Action<AuthenticationResult> OnAuthenticationCompleted;
        public event Action<string> OnAuthenticationFailed;

        private bool _isProcessing = false;

        private void Start()
        {
            // Bind buttons
            if (_btnGuestLogin != null) _btnGuestLogin.onClick.AddListener(OnGuestLoginClicked);
            if (_btnGoogleLogin != null) _btnGoogleLogin.onClick.AddListener(OnGoogleLoginClicked);
            if (_btnFacebookLogin != null) _btnFacebookLogin.onClick.AddListener(OnFacebookLoginClicked);
            if (_btnAppleLogin != null) _btnAppleLogin.onClick.AddListener(OnAppleLoginClicked);

            SetLoadingState(false);
            ClearError();
        }

        private void OnDestroy()
        {
            if (_btnGuestLogin != null) _btnGuestLogin.onClick.RemoveListener(OnGuestLoginClicked);
            if (_btnGoogleLogin != null) _btnGoogleLogin.onClick.RemoveListener(OnGoogleLoginClicked);
            if (_btnFacebookLogin != null) _btnFacebookLogin.onClick.RemoveListener(OnFacebookLoginClicked);
            if (_btnAppleLogin != null) _btnAppleLogin.onClick.RemoveListener(OnAppleLoginClicked);
        }

        public async void OnGuestLoginClicked()
        {
            if (_isProcessing) return;

            SetLoadingState(true);
            OnAuthenticationStarted?.Invoke();
            
            AuthenticationResult result = await AuthenticationManager.Instance.SignInAsGuestAsync();
            
            HandleAuthenticationResult(result);
        }

        public async void OnGoogleLoginClicked()
        {
            if (_isProcessing) return;

            SetLoadingState(true);
            OnAuthenticationStarted?.Invoke();
            
            // NOTE: When Google SDK is added, fetch token here first, then pass it to AuthenticationManager.
            // string idToken = await GoogleSignIn.GetTokenAsync();
            string fakeTokenToFailSafely = ""; 
            
            AuthenticationResult result = await AuthenticationManager.Instance.SignInWithGoogleAsync(fakeTokenToFailSafely);
            
            HandleAuthenticationResult(result);
        }

        public async void OnFacebookLoginClicked()
        {
            if (_isProcessing) return;

            SetLoadingState(true);
            OnAuthenticationStarted?.Invoke();
            
            // NOTE: Fetch actual Facebook token here when SDK is available.
            string fakeTokenToFailSafely = "";

            AuthenticationResult result = await AuthenticationManager.Instance.SignInWithFacebookAsync(fakeTokenToFailSafely);
            
            HandleAuthenticationResult(result);
        }

        public async void OnAppleLoginClicked()
        {
            if (_isProcessing) return;

            SetLoadingState(true);
            OnAuthenticationStarted?.Invoke();
            
            // NOTE: Fetch actual Apple credential here when SDK is available.
            string fakeIdToken = "";
            string fakeNonce = "";

            AuthenticationResult result = await AuthenticationManager.Instance.SignInWithAppleAsync(fakeIdToken, fakeNonce);
            
            HandleAuthenticationResult(result);
        }

        private async void HandleAuthenticationResult(AuthenticationResult result)
        {
            SetLoadingState(false);

            if (result.Success)
            {
                OnAuthenticationCompleted?.Invoke(result);
                
                // Login başarılı olduğunda Firebase'den kayıt verilerini çek ve Save Sistemine yansıt
                if (SaveSystem.SaveManager.Instance != null)
                {
                    await SaveSystem.SaveManager.Instance.LoadGameAsync();
                }

                TransitionToGame();
            }
            else
            {
                string friendlyMessage = GetFriendlyErrorMessage(result.ErrorCode);
                ShowError(friendlyMessage);
                OnAuthenticationFailed?.Invoke(friendlyMessage);
                
                // Do NOT log the raw Firebase message or raw token strings directly to standard UI,
                // but you can log them securely to a file or debug console.
                Debug.LogWarning($"[AuthController] Login failed for {result.Provider}. Code: {result.ErrorCode}");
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
                    // Firebase specific raw errors should be masked from the user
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

            // Butonları kilitle / aç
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
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.GamePlay);
            }
            else
            {
                Debug.LogWarning("[AuthController] UIManager instance is missing! Cannot open GameUI screen.");
            }
            
            Debug.Log($"[AuthController] Oyuna giriş yapıldı! PlayerID: {AuthenticationManager.Instance.PlayerId}");
        }
    }
}

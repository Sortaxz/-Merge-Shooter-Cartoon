using System;
using System.Threading;
using System.Threading.Tasks;
using Authentication.Models;
using Authentication.Core;

#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
#endif

namespace Authentication.FirebaseImpl
{
    public class FirebaseAuthenticationService : IAuthenticationService
    {
        private const string LocalGuestIdPrefKey = "Auth_LocalGuestPlayerId";

        public AuthenticationState CurrentState { get; private set; } = AuthenticationState.Uninitialized;
        public string PlayerId { get; private set; } = string.Empty;
        public bool IsInitialized => _isInitialized && !_isDisposed;
        public bool IsUsingLocalFallback => _isLocalFallback;
        public event Action<AuthenticationState> OnStateChanged;

        private readonly object _initLock = new object();
        private Task<bool> _sharedInitTask;
        private bool _isInitialized;
        private bool _isLocalFallback;
        private bool _isDisposed;
        private CancellationTokenSource _lifetimeCts = new CancellationTokenSource();

#if FIREBASE_ENABLED
        private FirebaseAuth _auth;
        private FirebaseUser _currentUser;
#endif

        private void SetState(AuthenticationState newState)
        {
            if (_isDisposed) return;
            CurrentState = newState;
            OnStateChanged?.Invoke(CurrentState);
        }

        public Task<bool> InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_isDisposed)
                return Task.FromResult(false);

            lock (_initLock)
            {
                if (_isInitialized)
                {
                    return Task.FromResult(true);
                }

                if (_sharedInitTask != null)
                {
                    return _sharedInitTask;
                }

                _sharedInitTask = InitializeInternalAsync(cancellationToken);
                return _sharedInitTask;
            }
        }

        private async Task<bool> InitializeInternalAsync(CancellationToken externalToken)
        {
            using (var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(_lifetimeCts.Token, externalToken))
            {
                CancellationToken ct = linkedCts.Token;

                if (ct.IsCancellationRequested || _isDisposed)
                {
                    ResetSharedInitTaskIfFaulted();
                    return false;
                }

                SetState(AuthenticationState.Initializing);

#if FIREBASE_ENABLED
                try
                {
                    var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
                    if (ct.IsCancellationRequested || _isDisposed)
                    {
                        SetState(AuthenticationState.Uninitialized);
                        ResetSharedInitTaskIfFaulted();
                        return false;
                    }

                    if (dependencyStatus == DependencyStatus.Available)
                    {
                        FirebaseAuth authInstance = FirebaseAuth.DefaultInstance;
                        if (_auth != null)
                        {
                            _auth.StateChanged -= AuthStateChanged;
                        }

                        _auth = authInstance;
                        _auth.StateChanged += AuthStateChanged;
                        _isLocalFallback = false;
                        _isInitialized = true;

                        AuthStateChanged(this, EventArgs.Empty);

                        if (CurrentState == AuthenticationState.Initializing)
                        {
                            SetState(_currentUser != null ? AuthenticationState.SignedIn : AuthenticationState.Uninitialized);
                        }

                        return true;
                    }
                    else
                    {
                        UnityEngine.Debug.Log($"[Auth] Firebase bağımlılıkları kullanılamıyor ({dependencyStatus}); yerel misafir oturum moduna geçiliyor.");
                        return EnableLocalFallback();
                    }
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.Log($"[Auth] Firebase başlatılamadı ({ex.Message}); yerel misafir oturum moduna geçiliyor.");
                    return EnableLocalFallback();
                }
#else
                UnityEngine.Debug.Log("[Auth] FIREBASE_ENABLED tanımlı değil; yerel misafir oturum modunda başlatılıyor.");
                return await Task.FromResult(EnableLocalFallback());
#endif
            }
        }

        private bool EnableLocalFallback()
        {
            if (_isDisposed) return false;
            _isLocalFallback = true;
            _isInitialized = true;
            SetState(AuthenticationState.Uninitialized);
            return true;
        }

        private static string GetOrCreateLocalGuestId()
        {
            string existing = UnityEngine.PlayerPrefs.GetString(LocalGuestIdPrefKey, string.Empty);
            if (!string.IsNullOrEmpty(existing))
                return existing;

            string generated = "guest_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            UnityEngine.PlayerPrefs.SetString(LocalGuestIdPrefKey, generated);
            UnityEngine.PlayerPrefs.Save();
            return generated;
        }

        private void ResetSharedInitTaskIfFaulted()
        {
            lock (_initLock)
            {
                if (!_isInitialized)
                {
                    _sharedInitTask = null;
                }
            }
        }

#if FIREBASE_ENABLED
        private void AuthStateChanged(object sender, EventArgs eventArgs)
        {
            if (_isDisposed || _auth == null) return;

            if (_auth.CurrentUser != _currentUser)
            {
                bool signedIn = _currentUser != _auth.CurrentUser && _auth.CurrentUser != null;
                if (!signedIn && _currentUser != null)
                {
                    PlayerId = string.Empty;
                    SetState(AuthenticationState.SignedOut);
                }

                _currentUser = _auth.CurrentUser;

                if (signedIn)
                {
                    PlayerId = _currentUser.UserId;
                    SetState(AuthenticationState.SignedIn);
                }
            }
        }
#endif

        public async Task<AuthenticationResult> SignInAnonymouslyAsync()
        {
            if (_isDisposed || !IsInitialized)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "INITIALIZATION_FAILED", "Authentication service is not initialized.");

            SetState(AuthenticationState.SigningIn);

            if (_isLocalFallback)
            {
                PlayerId = GetOrCreateLocalGuestId();
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous);
            }

#if FIREBASE_ENABLED
            try
            {
                if (_auth == null)
                {
                    _isLocalFallback = true;
                    PlayerId = GetOrCreateLocalGuestId();
                    SetState(AuthenticationState.SignedIn);
                    return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous);
                }

                var result = await _auth.SignInAnonymouslyAsync();
                if (_isDisposed)
                    return AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "DISPOSED", "Service disposed during sign in.");

                PlayerId = result.User.UserId;
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.Log($"[Auth] Firebase anonim giriş başarısız ({ex.Message}); yerel misafir oturumu ile devam ediliyor.");
                _isLocalFallback = true;
                PlayerId = GetOrCreateLocalGuestId();
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous);
            }
#else
            PlayerId = GetOrCreateLocalGuestId();
            SetState(AuthenticationState.SignedIn);
            return await Task.FromResult(AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous));
#endif
        }

        public async Task<AuthenticationResult> SignInWithGoogleAsync(string idToken, string accessToken)
        {
            if (_isDisposed || !IsInitialized)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "INITIALIZATION_FAILED", "Authentication service is not initialized.");

#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(idToken) && string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "PROVIDER_NOT_CONFIGURED", "Google Authentication token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                Credential credential = GoogleAuthProvider.GetCredential(idToken, accessToken);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
                if (_isDisposed)
                    return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "DISPOSED", "Service disposed during sign in.");

                PlayerId = result.User.UserId;
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Google);
            }
            catch (Exception ex)
            {
                SetState(AuthenticationState.Failed);
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "FIREBASE_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "PROVIDER_NOT_CONFIGURED", "Google Authentication is not fully configured."));
#endif
        }

        public async Task<AuthenticationResult> SignInWithFacebookAsync(string accessToken)
        {
            if (_isDisposed || !IsInitialized)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "INITIALIZATION_FAILED", "Authentication service is not initialized.");

#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "PROVIDER_NOT_CONFIGURED", "Facebook Access Token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                Credential credential = FacebookAuthProvider.GetCredential(accessToken);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
                if (_isDisposed)
                    return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "DISPOSED", "Service disposed during sign in.");

                PlayerId = result.User.UserId;
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Facebook);
            }
            catch (Exception ex)
            {
                SetState(AuthenticationState.Failed);
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "FIREBASE_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "PROVIDER_NOT_CONFIGURED", "Facebook Authentication is not fully configured."));
#endif
        }

        public async Task<AuthenticationResult> SignInWithAppleAsync(string idToken, string rawNonce)
        {
            if (_isDisposed || !IsInitialized)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "INITIALIZATION_FAILED", "Authentication service is not initialized.");

#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(idToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "PROVIDER_NOT_CONFIGURED", "Apple ID Token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                Credential credential = OAuthProvider.GetCredential("apple.com", idToken, rawNonce, null);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
                if (_isDisposed)
                    return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "DISPOSED", "Service disposed during sign in.");

                PlayerId = result.User.UserId;
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Apple);
            }
            catch (Exception ex)
            {
                SetState(AuthenticationState.Failed);
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "FIREBASE_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "PROVIDER_NOT_CONFIGURED", "Apple Authentication is not fully configured."));
#endif
        }

        public async Task<AuthenticationResult> LinkWithGoogleAsync(string idToken, string accessToken)
        {
#if FIREBASE_ENABLED
            if (_isDisposed || !IsInitialized || _currentUser == null)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "INITIALIZATION_FAILED", "User is not signed in.");

            if (string.IsNullOrEmpty(idToken) && string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "PROVIDER_NOT_CONFIGURED", "Google config missing.");

            try
            {
                Credential credential = GoogleAuthProvider.GetCredential(idToken, accessToken);
                var result = await _currentUser.LinkWithCredentialAsync(credential);
                return AuthenticationResult.CreateSuccess(result.User.UserId, AuthenticationProvider.Google);
            }
            catch (Exception ex)
            {
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "LINK_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "PROVIDER_NOT_CONFIGURED", "Not configured."));
#endif
        }

        public async Task<AuthenticationResult> LinkWithFacebookAsync(string accessToken)
        {
#if FIREBASE_ENABLED
            if (_isDisposed || !IsInitialized || _currentUser == null)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "INITIALIZATION_FAILED", "User is not signed in.");

            if (string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "PROVIDER_NOT_CONFIGURED", "Facebook config missing.");

            try
            {
                Credential credential = FacebookAuthProvider.GetCredential(accessToken);
                var result = await _currentUser.LinkWithCredentialAsync(credential);
                return AuthenticationResult.CreateSuccess(result.User.UserId, AuthenticationProvider.Facebook);
            }
            catch (Exception ex)
            {
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "LINK_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "PROVIDER_NOT_CONFIGURED", "Not configured."));
#endif
        }

        public async Task<AuthenticationResult> LinkWithAppleAsync(string idToken, string rawNonce)
        {
#if FIREBASE_ENABLED
            if (_isDisposed || !IsInitialized || _currentUser == null)
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "INITIALIZATION_FAILED", "User is not signed in.");

            if (string.IsNullOrEmpty(idToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "PROVIDER_NOT_CONFIGURED", "Apple config missing.");

            try
            {
                Credential credential = OAuthProvider.GetCredential("apple.com", idToken, rawNonce, null);
                var result = await _currentUser.LinkWithCredentialAsync(credential);
                return AuthenticationResult.CreateSuccess(result.User.UserId, AuthenticationProvider.Apple);
            }
            catch (Exception ex)
            {
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "LINK_ERR", ex.Message);
            }
#else
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "PROVIDER_NOT_CONFIGURED", "Not configured."));
#endif
        }

        public async Task<string> GetIdTokenAsync(bool forceRefresh = false)
        {
#if FIREBASE_ENABLED
            if (!_isDisposed && _currentUser != null)
            {
                try
                {
                    return await _currentUser.TokenAsync(forceRefresh);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"[Auth] Failed to get ID token: {ex.Message}");
                    return string.Empty;
                }
            }
#endif
            return await Task.FromResult(string.Empty);
        }

        public void SignOut()
        {
            if (_isDisposed) return;

#if FIREBASE_ENABLED
            if (_auth != null)
            {
                _auth.SignOut();
            }
            _currentUser = null;
#endif
            PlayerId = string.Empty;
            SetState(AuthenticationState.SignedOut);
        }

        public async Task<bool> DeleteAccountAsync()
        {
            if (_isDisposed) return false;

            bool deleted = true;

#if FIREBASE_ENABLED
            try
            {
                FirebaseUser userToDelete = _currentUser ?? (_auth != null ? _auth.CurrentUser : null);
                if (userToDelete != null)
                {
                    await userToDelete.DeleteAsync();
                    UnityEngine.Debug.Log($"[Auth] Firebase Auth kullanıcısı kalıcı olarak silindi: {userToDelete.UserId}");
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[Auth] Firebase Auth kullanıcısı silinemedi ({ex.Message}); yerel oturum temizlenip çıkış yapılıyor.");
                deleted = false;
            }

            if (_auth != null)
            {
                _auth.SignOut();
            }
            _currentUser = null;
#endif

            UnityEngine.PlayerPrefs.DeleteKey(LocalGuestIdPrefKey);
            UnityEngine.PlayerPrefs.Save();

            _isLocalFallback = false;
            PlayerId = string.Empty;
            SetState(AuthenticationState.SignedOut);
            return await Task.FromResult(deleted);
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            _isInitialized = false;

            try
            {
                _lifetimeCts.Cancel();
                _lifetimeCts.Dispose();
            }
            catch
            {
                // Ignore cancellation disposal errors
            }

#if FIREBASE_ENABLED
            if (_auth != null)
            {
                _auth.StateChanged -= AuthStateChanged;
                _auth = null;
            }
            _currentUser = null;
#endif
            OnStateChanged = null;
            lock (_initLock)
            {
                _sharedInitTask = null;
            }
        }
    }
}

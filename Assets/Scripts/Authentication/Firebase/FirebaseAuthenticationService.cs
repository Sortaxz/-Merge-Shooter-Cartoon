using System;
using System.Threading.Tasks;
using Authentication.Models;
using Authentication.Core;

// Gerekli Firebase SDK class'ları. Eğer projede kurulu değilse compile error verecektir.
// Package Manager'dan veya Firebase konsolundan Unity SDK'sını (Auth) kurmanız gerekir.
#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
#endif

namespace Authentication.FirebaseImpl
{
    public class FirebaseAuthenticationService : IAuthenticationService
    {
        public AuthenticationState CurrentState { get; private set; } = AuthenticationState.Uninitialized;
        public string PlayerId { get; private set; } = string.Empty;
        public event Action<AuthenticationState> OnStateChanged;

#if FIREBASE_ENABLED
        private FirebaseAuth _auth;
        private FirebaseUser _currentUser;
#endif

        private void SetState(AuthenticationState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(CurrentState);
        }

        public async Task<bool> InitializeAsync()
        {
            SetState(AuthenticationState.Initializing);

#if FIREBASE_ENABLED
            try
            {
                var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (dependencyStatus == DependencyStatus.Available)
                {
                    _auth = FirebaseAuth.DefaultInstance;
                    _auth.StateChanged += AuthStateChanged;
                    AuthStateChanged(this, null);

                    SetState(_currentUser != null ? AuthenticationState.SignedIn : AuthenticationState.Uninitialized);
                    return true;
                }
                else
                {
                    UnityEngine.Debug.LogError($"[Auth] Firebase dependencies failed: {dependencyStatus}");
                    SetState(AuthenticationState.Failed);
                    return false;
                }
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[Auth] Initialize Exception: {ex.Message}");
                SetState(AuthenticationState.Failed);
                return false;
            }
#else
            UnityEngine.Debug.LogWarning("[Auth] FIREBASE_ENABLED directive is missing or SDK not installed.");
            SetState(AuthenticationState.Failed);
            return await Task.FromResult(false);
#endif
        }

#if FIREBASE_ENABLED
        private void AuthStateChanged(object sender, EventArgs eventArgs)
        {
            if (_auth.CurrentUser != _currentUser)
            {
                bool signedIn = _currentUser != _auth.CurrentUser && _auth.CurrentUser != null;
                if (!signedIn && _currentUser != null)
                {
                    // Signed out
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
            SetState(AuthenticationState.SigningIn);
#if FIREBASE_ENABLED
            try
            {
                var result = await _auth.SignInAnonymouslyAsync();
                PlayerId = result.User.UserId;
                SetState(AuthenticationState.SignedIn);
                return AuthenticationResult.CreateSuccess(PlayerId, AuthenticationProvider.Anonymous);
            }
            catch (Exception ex)
            {
                SetState(AuthenticationState.Failed);
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "FIREBASE_ERR", ex.Message);
            }
#else
            SetState(AuthenticationState.Failed);
            return await Task.FromResult(AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "SDK_MISSING", "Firebase SDK is not configured."));
#endif
        }

        public async Task<AuthenticationResult> SignInWithGoogleAsync(string idToken, string accessToken)
        {
#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(idToken) && string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Google, "PROVIDER_NOT_CONFIGURED", "Google Authentication token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                Credential credential = GoogleAuthProvider.GetCredential(idToken, accessToken);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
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
#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(accessToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Facebook, "PROVIDER_NOT_CONFIGURED", "Facebook Access Token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                Credential credential = FacebookAuthProvider.GetCredential(accessToken);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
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
#if FIREBASE_ENABLED
            if (string.IsNullOrEmpty(idToken))
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Apple, "PROVIDER_NOT_CONFIGURED", "Apple ID Token is missing.");

            SetState(AuthenticationState.SigningIn);
            try
            {
                // Note: AppleAuthProvider configuration in Unity Firebase SDK might vary by version.
                // Assuming standard GetCredential usage.
                Credential credential = OAuthProvider.GetCredential("apple.com", idToken, rawNonce, null);
                var result = await _auth.SignInAndRetrieveDataWithCredentialAsync(credential);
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
            if (_currentUser != null)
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
#if FIREBASE_ENABLED
            if (_auth != null)
            {
                _auth.SignOut();
            }
#endif
            PlayerId = string.Empty;
            SetState(AuthenticationState.SignedOut);
        }
    }
}

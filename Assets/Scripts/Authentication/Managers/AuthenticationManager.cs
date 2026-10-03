using System;
using System.Threading.Tasks;
using UnityEngine;
using Authentication.Core;
using Authentication.Models;
using Authentication.FirebaseImpl;

namespace Authentication.Managers
{
    public class AuthenticationManager : MonoBehaviour
    {
        public static AuthenticationManager Instance { get; private set; }

        private IAuthenticationService _authService;

        public AuthenticationState CurrentState => _authService?.CurrentState ?? AuthenticationState.Uninitialized;
        public string PlayerId => _authService?.PlayerId ?? string.Empty;

        public event Action<AuthenticationState> OnAuthenticationStateChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                
                // Initialize the dependency securely. 
                // In a true DI setup (like Zenject), this would be injected.
                _authService = new FirebaseAuthenticationService();
                _authService.OnStateChanged += (state) => OnAuthenticationStateChanged?.Invoke(state);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public async Task<bool> InitializeAsync()
        {
            if (CurrentState == AuthenticationState.SignedIn || CurrentState == AuthenticationState.Initializing)
            {
                return true;
            }

            return await _authService.InitializeAsync();
        }

        public async Task<AuthenticationResult> SignInAsGuestAsync()
        {
            if (!await EnsureInitializedAsync())
                return AuthenticationResult.CreateFailure(AuthenticationProvider.Anonymous, "INITIALIZATION_FAILED", "Authentication system failed to initialize.");

            return await _authService.SignInAnonymouslyAsync();
        }

        // To use real Google/Facebook/Apple login, the UI or an external SDK manager
        // will provide the tokens to these methods.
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
            return await _authService.LinkWithGoogleAsync(idToken, accessToken);
        }

        public async Task<AuthenticationResult> LinkFacebookAccountAsync(string accessToken)
        {
            return await _authService.LinkWithFacebookAsync(accessToken);
        }

        public async Task<AuthenticationResult> LinkAppleAccountAsync(string idToken, string rawNonce)
        {
            return await _authService.LinkWithAppleAsync(idToken, rawNonce);
        }

        public async Task<string> GetBackendIdTokenAsync()
        {
            // Bu token güvenlidir ve MyBackend sistemine HTTP Authorization header (Bearer) ile gönderilmelidir.
            return await _authService.GetIdTokenAsync();
        }

        public void SignOut()
        {
            _authService.SignOut();
        }

        private async Task<bool> EnsureInitializedAsync()
        {
            if (CurrentState == AuthenticationState.Uninitialized || CurrentState == AuthenticationState.Failed)
            {
                return await InitializeAsync();
            }
            return true;
        }
    }
}

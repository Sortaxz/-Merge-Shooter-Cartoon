using System;
using System.Threading.Tasks;
using Authentication.Models;

namespace Authentication.Core
{
    public interface IAuthenticationService
    {
        AuthenticationState CurrentState { get; }
        string PlayerId { get; }
        
        event Action<AuthenticationState> OnStateChanged;

        Task<bool> InitializeAsync();
        
        Task<AuthenticationResult> SignInAnonymouslyAsync();
        
        Task<AuthenticationResult> SignInWithGoogleAsync(string idToken, string accessToken);
        Task<AuthenticationResult> SignInWithFacebookAsync(string accessToken);
        Task<AuthenticationResult> SignInWithAppleAsync(string idToken, string rawNonce);
        
        Task<AuthenticationResult> LinkWithGoogleAsync(string idToken, string accessToken);
        Task<AuthenticationResult> LinkWithFacebookAsync(string accessToken);
        Task<AuthenticationResult> LinkWithAppleAsync(string idToken, string rawNonce);

        Task<string> GetIdTokenAsync(bool forceRefresh = false);
        
        void SignOut();
    }
}

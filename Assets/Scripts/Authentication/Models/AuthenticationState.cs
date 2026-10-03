namespace Authentication.Models
{
    public enum AuthenticationState
    {
        Uninitialized,
        Initializing,
        SigningIn,
        SignedIn,
        SignedOut,
        Failed
    }
}

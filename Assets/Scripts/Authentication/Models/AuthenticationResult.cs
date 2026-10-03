namespace Authentication.Models
{
    public class AuthenticationResult
    {
        public bool Success;
        public string PlayerId;
        public AuthenticationProvider Provider;
        public string ErrorCode;
        public string ErrorMessage;

        public static AuthenticationResult CreateSuccess(string playerId, AuthenticationProvider provider)
        {
            return new AuthenticationResult
            {
                Success = true,
                PlayerId = playerId,
                Provider = provider,
                ErrorCode = string.Empty,
                ErrorMessage = string.Empty
            };
        }

        public static AuthenticationResult CreateFailure(AuthenticationProvider provider, string errorCode, string errorMessage)
        {
            return new AuthenticationResult
            {
                Success = false,
                PlayerId = string.Empty,
                Provider = provider,
                ErrorCode = errorCode,
                ErrorMessage = errorMessage
            };
        }
    }
}

namespace Payout.Bangladesh.IslamiBank.Api.Models;

/// <summary>
/// Response model for authentication token operations with partner APIs.
/// Contains token information returned from partner authentication endpoints
/// used for securing subsequent API communications.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Access token for API authentication
/// - Token type and expiration information
/// - Refresh token for token renewal
/// - Scope or permissions granted by the token
/// - Token metadata and validation information
/// 
/// The response structure should be customized based on the partner's
/// authentication API specification and OAuth/JWT implementation.
/// </remarks>
public class TokenResponse
{
    // NOTE: This class should be populated with properties based on partner authentication API specification
    // Common properties might include:
    // - AccessToken (string)
    // - TokenType (string - usually "Bearer")
    // - ExpiresIn (int - seconds until expiration)
    // - RefreshToken (string - for token renewal)
    // - Scope (string - granted permissions)
    // - IssuedAt (DateTime)
    // - ExpiresAt (DateTime)
}

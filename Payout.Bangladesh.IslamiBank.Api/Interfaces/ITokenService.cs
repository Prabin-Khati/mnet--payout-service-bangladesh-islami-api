using Payout.Bangladesh.IslamiBank.Api.Models;
using VPayout.CommonService.Models;

namespace Payout.Bangladesh.IslamiBank.Api.Interfaces;

/// <summary>
/// Interface defining the contract for authentication token management services.
/// Provides abstraction for token acquisition and management across different
/// authentication schemes used by partner APIs (OAuth, JWT, API Key, etc.).
/// </summary>
/// <remarks>
/// This interface supports various authentication patterns including:
/// - OAuth 2.0 client credentials flow
/// - JWT token generation and validation  
/// - API key management and rotation
/// - Custom partner-specific authentication schemes
/// - Token caching and automatic renewal
/// 
/// Implementations should handle token lifecycle management including
/// acquisition, caching, renewal, and expiration handling.
/// </remarks>
public interface ITokenService
{
    /// <summary>
    /// Retrieves an authentication token for secure API communication with the partner.
    /// Handles token acquisition, caching, and renewal based on the partner's authentication requirements.
    /// </summary>
    /// <param name="payoutDetail">Partner configuration containing authentication credentials, endpoints, and settings</param>
    /// <param name="transactionId">Unique transaction identifier for logging and audit trail purposes</param>
    /// <param name="cancellationToken">Cancellation token to abort the token acquisition process if needed</param>
    /// <returns>
    /// A task that resolves to a TokenResponse containing the access token and metadata,
    /// or null if authentication fails or is not required for the current operation
    /// </returns>
    /// <remarks>
    /// The method should:
    /// - Check for cached valid tokens before making new authentication requests
    /// - Handle different authentication flows based on partner configuration
    /// - Implement proper error handling and retry logic for transient failures
    /// - Log authentication attempts for security monitoring and debugging
    /// - Manage token expiration and automatic renewal when possible
    /// </remarks>
    Task<TokenResponse?> GetToken(PayoutDetailResponse payoutDetail, long transactionId, CancellationToken cancellationToken);
}

using VPayout.CommonService.Extensions;
using VPayout.CommonService.Models;

namespace Payout.Bangladesh.IslamiBank.Api.Services;

public static class ApiUtility
{
    /// <summary>
    /// Creates HTTP authorization headers required for API authentication.
    /// Builds standard headers including Bearer token, signature, timestamp,
    /// and any additional method-specific headers.
    /// </summary>
    /// <param name="token">Access token for bearer authentication</param>
    /// <param name="signature">HMAC signature for request validation</param>
    /// <param name="timestamp">Request timestamp for replay attack prevention</param>
    /// <param name="payoutMethod">Payout method containing additional header details</param>
    /// <returns>Dictionary of HTTP headers for API request</returns>
    public static Dictionary<string, string> CreateAuthorizationHeader(string token, string signature,
        string timestamp,
        PayoutMethod? payoutMethod)
    {
        Dictionary<string, string> headerDetail = new()
        {
            {
                "Authorization", "Bearer " + token
            },
            {
                "Signature", signature
            },
            {
                "Timestamp", timestamp
            },
        };
        if (!string.IsNullOrEmpty(payoutMethod?.HeaderDetail))
        {
            headerDetail.AppendDictionary(payoutMethod.HeaderDetail);
        }

        return headerDetail;
    }
}

using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Interfaces;

/// <summary>
/// Interface defining the contract for communicating with partner's API system.
/// Provides abstraction for both REST and SOAP communication protocols.
/// Supports all transaction operations including quote, confirm, send, and inquiry operations.
/// </summary>
/// <remarks>
/// This interface abstracts the communication layer with external partner systems,
/// allowing for different implementation strategies (REST/SOAP) while maintaining
/// consistent method signatures for all transaction and inquiry operations.
/// 
/// Key responsibilities:
/// - Transaction processing (quote, confirm, send)
/// - Account and balance inquiries
/// - Status checking and reconciliation
/// - Bank list retrieval for form population
/// - Error handling and response mapping
/// </remarks>
public interface IPartnerApiService
{ 

    /// <summary>
    /// Sends a generic SOAP request to the partner API for any operation.
    /// Handles all SOAP-based communication with proper serialization, authentication, and error handling.
    /// </summary>
    /// <typeparam name="T">Expected response type from the partner SOAP API</typeparam>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="jsonRequest">Serialized JSON request containing operation details</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration containing SOAP endpoint and credentials</param>
    /// <param name="cancellationToken">Token to cancel the SOAP operation</param>
    /// <returns>Service result containing deserialized response of type T or error information</returns>
    Task<VanillaServiceResult<T>> SendSoapRequest<T>(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken = default
    ) where T : class;

}

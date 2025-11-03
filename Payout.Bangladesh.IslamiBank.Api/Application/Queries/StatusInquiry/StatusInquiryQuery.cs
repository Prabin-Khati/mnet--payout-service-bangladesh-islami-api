using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using VPayout.CommonService.Handlers;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VUtility;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;

/// <summary>
/// Query for checking transaction status and processing state from the partner's system.
/// Used to retrieve current transaction status, processing updates, and final settlement information
/// for both real-time monitoring and batch status reconciliation operations.
/// </summary>
public class StatusInquiryQuery : StatusInquiryRequestModel, IRequestWrapper<ApiResult>;

/// <summary>
/// Handler for StatusInquiryQuery that processes transaction status check requests.
/// Extends the base StatusInquiryHandler to provide partner-specific implementation
/// for retrieving transaction status and processing state information.
/// </summary>
public class StatusInquiryQueryHandler(
    IPayoutCommonService payoutService,
    IPartnerApiService partnerApiService,
    ILogger logger
) : StatusInquiryHandler<StatusInquiryResponse>(payoutService, logger),
    IRequestHandlerWrapper<StatusInquiryQuery, ApiResult>
{
    private readonly ILogger _logger = logger;

    /// <summary>
    /// Handles the status inquiry request by checking transaction processing state.
    /// Validates the request, logs the operation, and delegates to the base handler workflow.
    /// </summary>
    /// <param name="request">The status inquiry query to process</param>
    /// <param name="cancellationToken">Token to cancel the operation</param>
    /// <returns>Service result containing status information or error details</returns>
    public async Task<VanillaServiceResult<ApiResult>> Handle(
        StatusInquiryQuery request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate that the request is not null to prevent runtime errors
            Guard.Against.Null(request, message: "StatusInquiryQuery request cannot be null");

            // Log the status inquiry request for monitoring and audit purposes
            _logger.Information(
                "Processing status check for transaction {TransactionId} on partner {ParentPayAgentCd}",
                request.TransactionId, request.ParentPayAgentCd);

            // Delegate to the base handler which manages the status inquiry workflow
            return await HandleAsync(request.TransactionId, request.ParentPayAgentCd, request.ProcessingStatus,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Handle and log any exceptions that occur during status inquiry processing
            return ex.HandleException<StatusInquiryQueryHandler, ApiResult>(_logger, request);
        }
    }

    /// <summary>
    /// Determines the API method URL for status inquiry requests.
    /// Returns the specific endpoint used for checking transaction status.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Payout configuration details</param>
    /// <returns>The METHOD_URL enum value for status inquiries</returns>
    protected override Task<METHOD_URL> GetMethodUrl(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Return the standard status inquiry endpoint
        return Task.FromResult(METHOD_URL.STATUS_INQUIRY);
    }

    /// <summary>
    /// Preprocesses the JSON request before sending to the partner API.
    /// Currently returns the request unchanged as no preprocessing is required for status inquiries.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">The JSON request object to process</param>
    /// <returns>The processed JSON request (unchanged for status inquiries)</returns>
    protected override async Task<dynamic> PreprocessJsonRequest(
        long transactionId,
        string parentPayAgentCd,
        PayoutDetailResponse payoutDetail,
        dynamic jsonRequest
    )
    {
        //If any field's value needs to be modified or additional fields added,
        //this is the place to do it.
        //For example, jsonRequest.TransactionSession = "session_value";
        //Currently, we return the request unchanged as no preprocessing is required for confirmations.
        return await Task.FromResult(jsonRequest);
    }

    /// <summary>
    /// Sends the status inquiry request to the partner API.
    /// Delegates to the partner API service for actual REST/SOAP communication.
    /// </summary>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="jsonRequest">Serialized JSON request for the partner API</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service result containing status information or error details</returns>
    protected override async Task<VanillaServiceResult<StatusInquiryResponse>?> SendRequestToPartner(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {

        return await partnerApiService.SendSoapRequest<StatusInquiryResponse>(parentPayAgentCd,transactionId,jsonRequest,method, payoutDetail, cancellationToken);
    }

    /// <summary>
    /// Transforms the status inquiry service result into a standardized API result format.
    /// Converts the partner-specific status response into the common API format used by clients.
    /// </summary>
    /// <param name="response">The service result containing status inquiry response data from the partner</param>
    /// <param name="transactionId">Transaction identifier for tracking and reference</param>
    /// <param name="parentPayAgentCd">Parent payment agent code for routing context</param>
    /// <param name="paymentModeCd">Payment mode code for transaction type context</param>
    /// <param name="payoutDetail">Partner configuration details for mapping context</param>
    /// <returns>Standardized API result containing mapped status information for client consumption</returns>
    /// <remarks>
    /// This method delegates to the StatusInquiryResultMapper to perform the actual transformation
    /// from partner-specific response format to the standardized API result format.
    /// The mapping includes transaction status, processing stage, and completion details.
    /// </remarks>
    protected override ApiResult ToApiResult(
        VanillaServiceResult<StatusInquiryResponse>? response,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        return response.ToApiResult(transactionId, parentPayAgentCd, paymentModeCd, payoutDetail);
    }
}

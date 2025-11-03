using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using VPayout.CommonService.Handlers;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VUtility;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;

/// <summary>
/// Query for retrieving balance information from the partner's system.
/// Used to check available funds, account balances, and payout limits
/// for transaction processing and account management operations.
/// </summary>
public class BalanceInquiryQuery : BalanceInquiryRequestModel, IRequestWrapper<BalanceInquiryResponse>;

/// <summary>
/// Handler for BalanceInquiryQuery that processes balance information requests.
/// Extends the base BalanceInquiryHandler to provide partner-specific implementation
/// for retrieving account balance and fund availability information.
/// </summary>
public class BalanceInquiryQueryHandler(
    IPayoutCommonService payoutCommonService,
    IPartnerApiService partnerApiService,
    ILogger logger
) : BalanceInquiryHandler<BalanceInquiryResponse>(payoutCommonService, logger),
    IRequestHandlerWrapper<BalanceInquiryQuery, BalanceInquiryResponse>
{
    private readonly ILogger _logger = logger;
    public PayoutDetailResponse PayoutDetailResponse { get; set; } = new();
    /// <summary>
    /// Handles the balance inquiry request by retrieving account balance information.
    /// Validates the request, logs the operation, and delegates to the base handler workflow.
    /// </summary>
    /// <param name="request">The balance inquiry query to process</param>
    /// <param name="cancellationToken">Token to cancel the operation</param>
    /// <returns>Service result containing balance information or error details</returns>
    public async Task<VanillaServiceResult<BalanceInquiryResponse>> Handle(
        BalanceInquiryQuery request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate that the request is not null to prevent runtime errors
            Guard.Against.Null(request, message: "BalanceInquiryQuery request cannot be null");

            // Log the balance inquiry request for monitoring and audit purposes
            _logger.Information(
                "Processing balance inquiry for {ParentPayAgentCd}, Transaction ID: {TransactionId}",
                request.ParentPayAgentCd, request.TransactionId);

            // Delegate to the base handler which manages the balance inquiry workflow
            var result = await HandleAsync(request.TransactionId, request.ParentPayAgentCd,
                request.PayoutDetailResponse, cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            // Handle and log any exceptions that occur during balance inquiry processing
            return ex.HandleException<BalanceInquiryQueryHandler, BalanceInquiryResponse>(_logger, request);
        }
    }

    /// <summary>
    /// Determines the API method URL for balance inquiry requests.
    /// Returns the specific endpoint used for retrieving balance information.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Payout configuration details</param>
    /// <returns>The METHOD_URL enum value for balance inquiries</returns>
    protected override Task<METHOD_URL> GetMethodUrl(
        long transactionId,
        string parentPayAgentCd,
        PayoutDetailResponse payoutDetail
    )
    {
        PayoutDetailResponse = payoutDetail;
        // Return the standard balance inquiry endpoint
        return Task.FromResult(METHOD_URL.BALANCE_INQUIRY);
    }

    /// <summary>
    /// Preprocesses the JSON request before sending to the partner API.
    /// Currently returns the request unchanged as no preprocessing is required for balance inquiries.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">The JSON request object to process</param>
    /// <returns>The processed JSON request (unchanged for balance inquiries)</returns>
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
    /// Sends the balance inquiry request to the partner API.
    /// Delegates to the partner API service for actual REST/SOAP communication.
    /// </summary>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="jsonRequest">Serialized JSON request for the partner API</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service result containing balance information or error details</returns>
    protected override async Task<VanillaServiceResult<BalanceInquiryResponse>?> SendRequestToPartner(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await partnerApiService.SendSoapRequest<BalanceInquiryResponse>(parentPayAgentCd, transactionId, jsonRequest, method, payoutDetail, cancellationToken);
    }
}

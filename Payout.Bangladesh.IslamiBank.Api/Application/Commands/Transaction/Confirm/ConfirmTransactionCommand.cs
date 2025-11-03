using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using VPayout.CommonService.Handlers.Transaction;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VUtility;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Confirm;

/// <summary>
/// Command for confirming a previously quoted transaction.
/// Represents the final step in the two-phase commit transaction process
/// where the bank executes the money transfer based on a previously accepted quote.
/// </summary>
public class ConfirmTransactionCommand : ConfirmTransactionRequestModel, IRequestWrapper<ConfirmTransactionResponse>;

/// <summary>
/// Handler for ConfirmTransactionCommand that processes transaction confirmation requests.
/// Extends the base ConfirmTransactionHandler to provide partner-specific implementation
/// for finalizing transactions and executing actual money transfers.
/// </summary>
public class ConfirmTransactionCommandHandler(
    IPayoutCommonService payoutService,
    IPartnerApiService partnerApiService,
    ILogger logger
) : ConfirmTransactionHandler<ConfirmTransactionResponse>(payoutService, logger),
    IRequestHandlerWrapper<ConfirmTransactionCommand, ConfirmTransactionResponse>
{
    private readonly ILogger _logger = logger;

    /// <summary>
    /// Handles the confirm transaction request by processing the final transaction execution.
    /// Validates the request, logs the operation, and delegates to the base handler workflow.
    /// </summary>
    /// <param name="request">The transaction confirmation command to process</param>
    /// <param name="cancellationToken">Token to cancel the operation</param>
    /// <returns>Service result containing confirmation details or error information</returns>
    public async Task<VanillaServiceResult<ConfirmTransactionResponse>> Handle(
        ConfirmTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate that the request is not null to prevent runtime errors
            Guard.Against.Null(request, message: "ConfirmTransactionCommand request cannot be null");

            // Log the confirm request for monitoring and audit purposes
            _logger.Information(
                "Processing confirm transaction for {ParentPayAgentCd}, Transaction ID: {TransactionId}",
                request.ParentPayAgentCd, request.TransactionId);

            // Delegate to the base handler which manages the confirm workflow
            return await HandleAsync(request.TransactionId, request.ParentPayAgentCd, request.PaymentModeCd,
                request.PayoutDetailResponse, cancellationToken);
        }
        catch (Exception ex)
        {
            // Handle and log any exceptions that occur during confirm processing
            return ex.HandleException<ConfirmTransactionCommandHandler, ConfirmTransactionResponse>(_logger, request);
        }
    }

    /// <summary>
    /// Determines the API method URL for confirm transactions.
    /// Returns the specific endpoint used for transaction confirmation requests.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Payout configuration details</param>
    /// <returns>The METHOD_URL enum value for confirm transactions</returns>
    protected override Task<METHOD_URL> GetMethodUrl(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Return the standard confirm transaction endpoint
        return Task.FromResult(METHOD_URL.TXN_COMMIT);
    }

    /// <summary>
    /// Preprocesses the JSON request before sending to the partner API.
    /// Currently returns the request unchanged as no preprocessing is required for confirmations.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">The JSON request object to process</param>
    /// <returns>The processed JSON request (unchanged for confirmations)</returns>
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
    /// Sends the confirmation request to the partner API.
    /// Delegates to the partner API service for actual REST/SOAP communication.
    /// </summary>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="jsonRequest">Serialized JSON request for the partner API</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service result containing confirmation response or error details</returns>
    protected override async Task<VanillaServiceResult<ConfirmTransactionResponse>?> SendRequestToPartner(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {

        return await partnerApiService.SendSoapRequest<ConfirmTransactionResponse>(parentPayAgentCd,transactionId,jsonRequest,method, payoutDetail, cancellationToken);
    }
}

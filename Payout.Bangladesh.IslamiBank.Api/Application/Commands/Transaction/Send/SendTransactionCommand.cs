using Payout.Bangladesh.IslamiBank.Api.Constants;
using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using VPayout.CommonService.Handlers.Transaction;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VUtility;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Send;

/// <summary>
/// Command for sending transactions to the partner for immediate processing.
/// Used in single-phase transaction flows where transactions are processed immediately
/// without requiring separate quote and confirm steps.
/// </summary>
public class SendTransactionCommand : SendTransactionRequestModel, IRequestWrapper<SendTransactionResponse>;

/// <summary>
/// Handler for SendTransactionCommand that processes immediate transaction sending.
/// Extends the base SendTransactionHandler to provide partner-specific implementation
/// for direct transaction processing without the quote-confirm workflow.
/// </summary>
public class SendTransactionCommandHandler(
    IPayoutCommonService payoutCommonService,
    IPartnerApiService partnerApiService,
    ILogger logger,
    StateMachineContext stateMachineContext
) : SendTransactionHandler<SendTransactionResponse>(payoutCommonService, logger),
    IRequestHandlerWrapper<SendTransactionCommand, SendTransactionResponse>
{
    private readonly ILogger _logger = logger;

    /// <summary>
    /// Handles the send transaction request by processing immediate transaction execution.
    /// Validates the request, logs the operation, and delegates to the base handler workflow.
    /// </summary>
    /// <param name="request">The transaction send command to process</param>
    /// <param name="cancellationToken">Token to cancel the operation</param>
    /// <returns>Service result containing transaction response or error information</returns>
    public async Task<VanillaServiceResult<SendTransactionResponse>> Handle(
        SendTransactionCommand request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate that the request is not null to prevent runtime errors
            Guard.Against.Null(request, message: "SendTransactionCommand request cannot be null");

            // Log the send request for monitoring and audit purposes
            _logger.Information(
                "Processing send transaction for {ParentPayAgentCd}, Transaction ID: {TransactionId}",
                request.ParentPayAgentCd, request.TransactionId);

            // Delegate to the base handler which manages the send workflow
            VanillaServiceResult<SendTransactionResponse> result = await HandleAsync(request.TransactionId,
                request.ParentPayAgentCd, request.PaymentModeCd,
                request.PayoutDetailResponse, cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            // Handle and log any exceptions that occur during send processing
            return ex.HandleException<SendTransactionCommandHandler, SendTransactionResponse>(_logger, request);
        }
    }

    /// <summary>
    /// Determines the API method URL for send transactions.
    /// Returns the specific endpoint used for immediate transaction processing.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Payout configuration details</param>
    /// <returns>The METHOD_URL enum value for send transactions</returns>
    protected override Task<METHOD_URL> GetMethodUrl(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Return the standard send transaction endpoint
        return Task.FromResult(METHOD_URL.TXN_SEND);
    }

    /// <summary>
    /// Preprocesses the JSON request before sending to the partner API.
    /// Currently returns the request unchanged as no preprocessing is required for sends.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">The JSON request object to process</param>
    /// <returns>The processed JSON request (unchanged for sends)</returns>
    protected override async Task<dynamic> PreprocessJsonRequest(
        long transactionId,
        string parentPayAgentCd,
        PayoutDetailResponse payoutDetail,
        dynamic jsonRequest
    )
    {
        jsonRequest.beneficiaryAccNo = stateMachineContext?.Get<string>(SoapConstant.ACCOUNT_NUMBER);
        return await Task.FromResult(jsonRequest);
    }

    /// <summary>
    /// Sends the transaction request to the partner API.
    /// Delegates to the partner API service for actual REST/SOAP communication.
    /// </summary>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="jsonRequest">Serialized JSON request for the partner API</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service result containing transaction response or error details</returns>
    protected override async Task<VanillaServiceResult<SendTransactionResponse>?> SendRequestToPartner(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {

        return await partnerApiService.SendSoapRequest<SendTransactionResponse>(parentPayAgentCd,transactionId,jsonRequest,method, payoutDetail, cancellationToken);
    }
}

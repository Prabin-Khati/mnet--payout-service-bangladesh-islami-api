using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Handlers;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VUtility;
using VUtility.Interfaces;
using VUtility.Response;
using AccountValidationRequestModel = VPayout.CommonService.Models.AccountValidationRequestModel;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;

/// <summary>
/// Query for validating and retrieving account information from the partner's system.
/// Performs account existence verification, name matching, and retrieves account details
/// for both back-office validation and real-time transaction processing.
/// </summary>
public class AccountInquiryQuery : AccountValidationRequestModel, IRequestWrapper<AccountValidationApiResult>;

/// <summary>
/// Handler for AccountInquiryQuery that processes account validation and information retrieval.
/// Extends the base AccountInquiryHandler to provide partner-specific implementation
/// for account verification, name matching, and account details retrieval.
/// </summary>
public class AccountInquiryQueryHandler(
    IPayoutCommonService payoutService,
    IPartnerApiService partnerApiService,
    ILogger logger,
    StateMachineContext stateMachineContext
) : AccountInquiryHandler<AccountInquiryResponse>(payoutService, logger),
    IRequestHandlerWrapper<AccountInquiryQuery, AccountValidationApiResult>
{
    private readonly ILogger _logger = logger;
    private AccountInquiryQuery? _request;

    public async Task<VanillaServiceResult<AccountValidationApiResult>> Handle(
        AccountInquiryQuery request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            Guard.Against.Null(request, message: "AccountInquiryQuery request cannot be null");

            _logger.Information(
                "Processing pre-inquiry account validation for partner {ParentPayAgentCd}, Transaction ID: {TransactionId}",
                request.ParentPayAgentCd, request.TransactionId);

            _request = request;

            var result = await HandleAsync(_request.TransactionId, _request.ParentPayAgentCd, _request.PaymentModeCd,
                _request.PayoutDetailResponse, cancellationToken);

            return VanillaServiceResult.Success(result.ToValidationResponse(_request, stateMachineContext));
        }
        catch (Exception ex)
        {
            return ex.HandleException<AccountInquiryQueryHandler, AccountValidationApiResult>(_logger, request);
        }
    }

    /// <summary>
    /// Determines the appropriate API method URL for account inquiry requests.
    /// Selects between back-office and real-time endpoints based on request context.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment method code identifying payment mode</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <returns>The METHOD_URL enum value for account validation endpoints</returns>
    protected override Task<METHOD_URL> GetMethodUrl(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        if (_request != null)
            _request.PayoutDetailResponse = payoutDetail;

        var isBackOfficeRequest = _request?.IsBackOfficeRequest ?? false;

        if (isBackOfficeRequest)
        {
            if (string.IsNullOrEmpty(_request?.WalletNumber))
                return Task.FromResult(METHOD_URL.ACCOUNT_VALIDATE_UI);

            return Task.FromResult(METHOD_URL.WALLET_VALIDATE_UI);
        }

        if (paymentModeCd == PaymentModeCodeConstant.ACCOUNT_DEPOSIT)
            return Task.FromResult(METHOD_URL.ACCOUNT_VALIDATE);

        return Task.FromResult(METHOD_URL.WALLET_VALIDATE);
    }

    /// <summary>
    /// Preprocesses the JSON request before sending to the partner API.
    /// Currently returns the request unchanged as no preprocessing is required for account inquiries.
    /// Override this method to add partner-specific request transformations or enrichments.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">The JSON request object to process</param>
    /// <returns>The processed JSON request (unchanged for account inquiries)</returns>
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
        ArgumentNullException.ThrowIfNull(_request);

        var isBackOfficeRequest = _request?.IsBackOfficeRequest ?? false;
        if (!isBackOfficeRequest)
            return await Task.FromResult(jsonRequest);

        if (string.IsNullOrEmpty(_request?.WalletNumber))
            jsonRequest.AccountNumber = _request!.AccountNumber;
        else
            jsonRequest.WalletNo = _request!.WalletNumber;

        return await Task.FromResult(jsonRequest);
    }

    /// <summary>
    /// Sends the account inquiry request to the partner API.
    /// Handles both REST and SOAP communication protocols based on template configuration.
    /// Includes error handling and logging for failed API communications.
    /// </summary>
    /// <param name="transactionId">Transaction identifier</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="payoutDetail">Partner configuration and credentials</param>
    /// <param name="jsonRequest">Serialized JSON request for the partner API</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Service result containing account inquiry response or error details</returns>
    protected override async Task<VanillaServiceResult<AccountInquiryResponse>?> SendRequestToPartner(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        string jsonRequest,
        PayoutMethod method,
        CancellationToken cancellationToken
    )
    {

        return await partnerApiService.SendSoapRequest<AccountInquiryResponse>(parentPayAgentCd, transactionId, jsonRequest, method, payoutDetail, cancellationToken);
    }
}

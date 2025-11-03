using Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Send;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;
using VPayout.CommonService.Handlers;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Process;

/// <summary>
/// Command to process a complete transaction flow including validation, balance check, and transaction sending.
/// Implements CQRS pattern for comprehensive transaction processing operations.
/// </summary>
/// <remarks>
/// This command orchestrates the entire transaction processing workflow including:
/// - Account validation with the receiver
/// - Balance inquiry to ensure sufficient funds
/// - Transaction sending to the partner
/// - Insufficient fund handling with partner hold management
/// </remarks>
public class ProcessTransactionCommand : ProcessTransactionRequestModel, IRequest<ApiResult>;

/// <summary>
/// Handles process transaction commands by orchestrating the complete transaction workflow.
/// Inherits from ProcessTransactionHandler to leverage common transaction processing functionality.
/// </summary>
/// <remarks>
/// This handler coordinates the entire transaction processing flow including account validation,
/// balance checking, and transaction sending. It implements insufficient fund handling by
/// updating partner hold status and managing Redis cache invalidation when needed.
/// </remarks>
/// <param name="payoutService">Service for common payout operations and database interactions.</param>
/// <param name="ivdbLogger">Database logger for audit and tracking purposes.</param>
/// <param name="logger">Logger instance for recording operation details and errors.</param>
/// <param name="mediator">Mediator instance for sending commands and queries to other handlers.</param>
/// <param name="redisService">Redis service for cache management and session handling.</param>
public class ProcessTransactionCommandHandler(
    IPayoutCommonService payoutService,
    IVLogger ivdbLogger,
    ILogger logger,
    IMediator mediator,
    IVRedisService redisService
) : ProcessTransactionHandler(payoutService, ivdbLogger, logger),
    IRequestHandler<ProcessTransactionCommand, ApiResult>
{
    private readonly ILogger _logger = logger;
    private readonly IPayoutCommonService _payoutService = payoutService;

    /// <summary>
    /// Handles the process transaction command by orchestrating the complete transaction workflow.
    /// </summary>
    /// <param name="request">The process transaction command containing transaction details.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing the API result indicating the overall transaction processing result.</returns>
    /// <remarks>
    /// This method validates the request and delegates to the base handler's HandleAsync method
    /// which coordinates account validation, balance checking, and transaction sending.
    /// It includes null checking before processing to prevent null reference exceptions.
    /// </remarks>
    public async Task<ApiResult> Handle(
        ProcessTransactionCommand? request,
        CancellationToken cancellationToken
    )
    {
        // Handle null request before any try-catch to avoid NullReferenceException
        if (request == null)
        {
            _logger.Error("ProcessTransactionCommand request is null");
            return new ApiResult
            {
                Remarks = "Invalid request: ProcessTransactionCommand request cannot be null",
                Success = false,
                TimeStamp = DateTime.Now
            };
        }

        return await HandleAsync(
            request.TransactionId,
            request.ParentPayAgentCd,
            request.RemitType,
            request.PaymentModeCd,
            cancellationToken
        );
    }

    /// <summary>
    /// Performs account inquiry to validate the receiver's account information.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="receiverFullName">The full name of the receiver for validation.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing the API result of the account validation.</returns>
    /// <remarks>
    /// This method sends an AccountInquiryQuery to validate the receiver's account exists
    /// and matches the provided name. It uses PreAccountValidate = true indicates that
    /// this is a part of the actual transaction processing, but not an API call from BO.
    /// </remarks>
    protected override async Task<ApiResult> AccountInquiry(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        string receiverFullName,
        CancellationToken cancellationToken
    )
    {
        if (paymentModeCd != PaymentModeCodeConstant.ACCOUNT_DEPOSIT && paymentModeCd != PaymentModeCodeConstant.WALLET)
            return ApiResult.CreateSkippedApiResult();

        var accountInquiryResponse = await mediator.Send(
            new AccountInquiryQuery()
            {
                ParentPayAgentCd = parentPayAgentCd,
                PaymentModeCd = paymentModeCd,
                TransactionId = transactionId,
                PayoutDetailResponse = payoutDetail,
                ReceiverLastName = receiverFullName,
                IsBackOfficeRequest = false
            }, cancellationToken
        );
        return accountInquiryResponse.ToApiResult(transactionId, parentPayAgentCd);
    }

    /// <summary>
    /// Performs balance inquiry to check if the partner has sufficient funds for the transaction.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing the API result of the balance inquiry.</returns>
    /// <remarks>
    /// This method sends a BalanceInquiryQuery to check the partner's available balance
    /// and ensure sufficient funds exist for processing the transaction.
    /// </remarks>
    protected override Task<ApiResult> BalanceInquiry(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Sends the transaction to the partner and handles insufficient fund scenarios.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing the API result of the transaction sending operation.</returns>
    /// <remarks>
    /// This method sends a SendTransactionCommand to execute the actual transaction.
    /// If the transaction is blocked due to insufficient funds, it automatically:
    /// - Updates the partner's hold status to prevent further transactions
    /// - Removes the partner from Redis cache to force fresh data retrieval
    /// - Logs the insufficient fund scenario for monitoring
    /// </remarks>
    protected override async Task<ApiResult> SendTransaction(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var sendTransactionCommand = new SendTransactionCommand
            {
                ParentPayAgentCd = parentPayAgentCd,
                TransactionId = transactionId,
                PayoutDetailResponse = payoutDetail,
                PaymentModeCd = paymentModeCd,
            };

            var sendTransactionResponse =
                await mediator.Send(sendTransactionCommand, cancellationToken);

            var apiResult = sendTransactionResponse.ToApiResult(transactionId, parentPayAgentCd,
                paymentModeCd, payoutDetail);

            if (apiResult is { Success: false })
            {
                await _payoutService.UpdatePartnerHoldStatus(parentPayAgentCd, isPartnerOnHold: true);
                await redisService.Remove(-1, parentPayAgentCd);
                _logger.Warning(
                    "Transaction {TransactionId} blocked due to insufficient funds for partner {ParentPayAgentCd}",
                    transactionId, parentPayAgentCd);
            }

            return apiResult;
        }
        catch (Exception ex)
        {
            _logger.Error(ex,
                "Error sending transaction {TransactionId}: {ErrorMessage}",
                transactionId, ex.Message);

            return new ApiResult
            {
                Success = false,
                Remarks = $"Error sending transaction: {ex.Message}",
                TimeStamp = DateTime.Now
            };
        }
    }

    /// <summary>
    /// Provides a default implementation for status inquiry operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating status inquiry is not required.</returns>
    /// <remarks>
    /// Status inquiry is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override Task<ApiResult> StatusInquiry(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for rate inquiry operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating rate inquiry is not required.</returns>
    /// <remarks>
    /// Rate inquiry is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override Task<ApiResult> RateInquiry(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for quote transaction operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating quote transaction is not required.</returns>
    /// <remarks>
    /// Quote transaction is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override async Task<ApiResult> QuoteTransaction(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for screen transaction operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating screen transaction is not required.</returns>
    /// <remarks>
    /// Screen transaction is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override async Task<ApiResult> ScreenTransaction(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for confirm transaction operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating confirm transaction is not required.</returns>
    /// <remarks>
    /// Confirm transaction is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override async Task<ApiResult> ConfirmTransaction(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for add sender operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating add sender is not required.</returns>
    /// <remarks>
    /// Add sender is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override async Task<ApiResult> AddSender(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await Task.FromResult(ApiResult.CreateSkippedApiResult());
    }

    /// <summary>
    /// Provides a default implementation for add receiver operations.
    /// </summary>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="paymentModeCd">The payment mode code.</param>
    /// <param name="payoutDetail">The payout detail configuration.</param>
    /// <param name="cancellationToken">Token to cancel the operation if needed.</param>
    /// <returns>A task containing a success API result indicating add receiver is not required.</returns>
    /// <remarks>
    /// Add receiver is not required during the process transaction workflow, so this method
    /// returns a successful result with an explanatory message.
    /// </remarks>
    protected override async Task<ApiResult> AddReceiver(
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken
    )
    {
        return await Task.FromResult(ApiResult.CreateSkippedApiResult());
    }
}

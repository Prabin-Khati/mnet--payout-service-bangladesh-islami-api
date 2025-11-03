using Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Process;
using VKafka.Producer.Services;
using VPayout.CommonService.Handlers;
using VPayout.CommonService.Interfaces;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.EventProcessing;

/// <summary>
/// Command for processing transaction events received from Kafka message broker.
/// Inherits from ProcessTransactionEvent to include all event-related properties.
/// Used to trigger transaction processing workflow when events are consumed from the message queue.
/// </summary>
public class ProcessTransactionEventCommand : ProcessTransactionEvent, IRequestWrapper<ApiResult>;

/// <summary>
/// Handler for processing transaction events received from Kafka.
/// Orchestrates the complete transaction processing workflow by delegating to the ProcessTransactionCommand.
/// Extends ProcessTransactionMessageHandler to leverage common message processing functionality.
/// Manages email notifications, Kafka messaging, and transaction state transitions.
/// </summary>
public class ProcessTransactionEventCommandHandler(
    IPayoutCommonService payoutService,
    IPayoutTransactionService payoutTransactionService,
    IKafkaEmailService kafkaEmailService,
    ILogger logger,
    IVKafkaMessagingService vKafkaMessagingService,
    IMediator mediator
) : ProcessTransactionMessageHandler(
        payoutTransactionService,
        payoutService,
        vKafkaMessagingService,
        kafkaEmailService,
        logger),
    IRequestHandlerWrapper<ProcessTransactionEventCommand, ApiResult>
{
    /// <summary>
    /// Handles the processing of a transaction event command received from Kafka.
    /// Delegates to the base handler's HandleAsync method for common event processing logic.
    /// </summary>
    /// <param name="request">The transaction event command containing event details</param>
    /// <param name="cancellationToken">Cancellation token for operation cancellation</param>
    /// <returns>Vanilla service result containing the API result of the transaction processing</returns>
    public async Task<VanillaServiceResult<ApiResult>> Handle(
        ProcessTransactionEventCommand request,
        CancellationToken cancellationToken
    )
    {
        return await HandleAsync(request, cancellationToken);
    }

    /// <summary>
    /// Executes the actual transaction processing by creating and sending a ProcessTransactionCommand.
    /// This method is called by the base handler after common validation and preprocessing.
    /// Creates a ProcessTransactionCommand with the provided parameters and delegates to MediatR.
    /// </summary>
    /// <param name="transactionId">Unique identifier for the transaction to process</param>
    /// <param name="parentPayAgentCd">Partner agent code for routing and configuration</param>
    /// <param name="remitType">Type of remittance (P2P, B2B, etc.)</param>
    /// <param name="paymentModeCd">Payment method code (1=bank account, 2=wallet)</param>
    /// <param name="cancellationToken">Cancellation token for operation cancellation</param>
    /// <returns>API result indicating success or failure of the transaction processing</returns>
    protected override async Task<ApiResult> ExecuteProcessTransactionCommand(
        long transactionId,
        string parentPayAgentCd,
        REMIT_TYPE remitType,
        string paymentModeCd,
        CancellationToken cancellationToken
    )
    {
        var transactionCommand = new ProcessTransactionCommand
        {
            TransactionId = transactionId,
            ParentPayAgentCd = parentPayAgentCd,
            RemitType = remitType,
            PaymentModeCd = paymentModeCd
        };
        return await mediator.Send(transactionCommand, cancellationToken);
    }
}

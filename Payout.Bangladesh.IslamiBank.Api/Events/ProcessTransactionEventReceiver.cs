using Microsoft.Extensions.Options;
using Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.EventProcessing;
using VKafka.Consumer;
using VPayout.Enum.Constants;
using VPayout.Enum.ConsumerGroup;
using VPayout.Enum.Options;

namespace Payout.Bangladesh.IslamiBank.Api.Events;

/// <summary>
/// Kafka event receiver that processes transaction events from the message broker.
/// Extends ConsumerServiceBase to provide Kafka message consumption capabilities
/// and delegates transaction processing to the ProcessTransactionEventCommand handler.
/// </summary>
/// <remarks>
/// This receiver listens to the configured Kafka topic for transaction events
/// and automatically processes them through the MediatR pipeline. It handles:
/// - Kafka message consumption and deserialization
/// - Automatic retry and error handling through the base consumer
/// - Transaction event routing to the appropriate command handler
/// - Consumer group management for load balancing
/// </remarks>
public class ProcessTransactionEventReceiver(
    IOptions<KafkaConsumerConfig> consumerConfig,
    ILogger<ProcessTransactionEventReceiver> logger,
    IServiceScopeFactory serviceScopeFactory)
    : ConsumerServiceBase<ProcessTransactionEventCommand>(
        logger,
        TransactionConsumerGroup.BD0002,
        consumerConfig.Value.BootstrapServers,
        autoCreateTopic: false,
        enableTracing: true)
{
    /// <summary>
    /// Processes a received transaction event message by delegating to the MediatR pipeline.
    /// This method is called automatically by the base consumer when a message is received
    /// from the Kafka topic and successfully deserialized.
    /// </summary>
    /// <param name="message">The deserialized transaction event command containing transaction details</param>
    /// <returns>A task representing the asynchronous message processing operation</returns>
    /// <remarks>
    /// The method sends the received message to the ProcessTransactionEventCommandHandler
    /// through MediatR, which orchestrates the complete transaction processing workflow.
    /// Any exceptions thrown during processing will be handled by the base consumer.
    /// </remarks>
    protected override async Task ProcessMessage(ProcessTransactionEventCommand message)
    {
        using var scope = serviceScopeFactory.CreateScope();

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(message);
    }

    /// <summary>
    /// Gets the Kafka topic name for transaction event consumption.
    /// This property defines which topic this consumer will subscribe to
    /// for receiving transaction processing events.
    /// </summary>
    /// <value>The transaction processing topic constant configured for this service</value>
    /// <remarks>
    /// The topic name is derived from template parameters and should match
    /// the topic used by upstream services to publish transaction events.
    /// </remarks>
    protected override string Topic => ProcessTransactionTopicConstant.BD0002;
}

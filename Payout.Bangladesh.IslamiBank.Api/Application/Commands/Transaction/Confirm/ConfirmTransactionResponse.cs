namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Confirm;

/// <summary>
/// Response model for transaction confirmation operations.
/// Contains the final transaction execution results including status, reference numbers,
/// and confirmation details returned from the partner's API after money transfer execution.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Final transaction status (confirmed, failed, pending)
/// - Partner transaction reference number
/// - Execution timestamp and processing details
/// - Settlement information and expected completion time
/// - Any error codes or messages if the confirmation failed
/// - Updated transaction state and tracking information
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific data points they provide in their confirmation responses.
/// </remarks>
public class ConfirmTransactionResponse
{
    // NOTE: This class should be populated with properties based on partner API specification
    // Common properties might include:
    // - ConfirmationId or ConfirmationReference
    // - TransactionStatus (enum: Confirmed, Failed, Pending, etc.)
    // - PartnerTransactionId
    // - ExecutionTimestamp
    // - SettlementReference
    // - ExpectedCompletionTime
    // - StatusMessage or ErrorMessage
    // - ProcessingFee (final amount)
}
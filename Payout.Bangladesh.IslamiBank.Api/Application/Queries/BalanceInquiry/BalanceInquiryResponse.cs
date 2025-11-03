namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;

/// <summary>
/// Response model for balance inquiry operations.
/// Contains account balance information, available funds, and transaction limits
/// retrieved from the partner's banking or payment system.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Current account balance (available and ledger balance)
/// - Currency information and exchange rates
/// - Daily/monthly transaction limits
/// - Available credit or overdraft information
/// - Account status and restrictions
/// - Balance update timestamp
/// - Associated fees or charges for balance inquiries
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific balance information they provide in their balance inquiry responses.
/// </remarks>
public class BalanceInquiryResponse
{
    // NOTE: This class should be populated with properties based on partner API specification
    // Common properties might include:
    // - AvailableBalance
    // - LedgerBalance
    // - Currency
    // - DailyLimit
    // - MonthlyLimit
    // - RemainingDailyLimit
    // - RemainingMonthlyLimit
    // - BalanceTimestamp
    // - AccountStatus
    // - InquiryFee (if applicable)
}

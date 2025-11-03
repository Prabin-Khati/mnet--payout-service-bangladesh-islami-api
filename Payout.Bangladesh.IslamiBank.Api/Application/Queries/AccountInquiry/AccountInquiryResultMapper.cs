using System.Globalization;
using Newtonsoft.Json.Linq;
using Payout.Bangladesh.IslamiBank.Api.Constants;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Helpers;
using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;

/// <summary>
/// Static mapper class for converting AccountInquiryResponse results to validation response format.
/// Transforms partner-specific account inquiry responses into standardized account validation results
/// for consistent processing across different partner integrations.
/// </summary>
public static class AccountInquiryResultMapper
{
    /// <summary>
    /// Maps an AccountInquiryResponse service result to a standardized account validation result.
    /// Transforms partner-specific account validation data into the common format
    /// used for account verification and name matching operations.
    /// </summary>
    /// <param name="accountInquiryResponse">The service result containing account inquiry response data</param>
    /// <param name="request">The original account inquiry request for context</param>
    /// <returns>Standardized account validation result containing mapped account information</returns>
    public static AccountValidationApiResult ToValidationResponse(
        this VanillaServiceResult<AccountInquiryResponse>? accountInquiryResponse,
        AccountInquiryQuery request,
        StateMachineContext stateMachineContext
    )
    {
        // Input validation
        ArgumentNullException.ThrowIfNull(request);

        if (accountInquiryResponse == null)
        {
            return CreateFailedValidationResult("Invalid response", null);
        }

        // Handle service execution failure
        if (!accountInquiryResponse.Succeeded)
        {
            var error = accountInquiryResponse.Errors?.FirstOrDefault();
            var errorMessage = error?.Message ?? "Service execution failed";
            return CreateFailedValidationResult(errorMessage, error?.Code.ToString(CultureInfo.InvariantCulture));
        }

        // Handle empty or null response data
        var data = accountInquiryResponse.Data;
        if (data == null)
        {
            return CreateFailedValidationResult("Empty response from partner", null);
        }

        return CreateValidationResult(data, request, stateMachineContext);
    }

    /// <summary>
    /// Creates a standardized account validation result based on success status and parsed response
    /// </summary>
    private static AccountValidationApiResult CreateValidationResult(
        AccountInquiryResponse response,
        AccountInquiryQuery request,
        StateMachineContext stateMachineContext
    )
    {
        var accDetail = AccountDetail.FromResponse(response);

        stateMachineContext?.Set(SoapConstant.ACCOUNT_NUMBER, accDetail.AccountNumber);
        // Step 1: Extract key response fields from partner response
        // Map these fields based on actual partner API response structure
        var responseSummary = new Dictionary<string, string>
        {
            { "ResponseCode", accDetail.Status }, 
            { "ResponseDescription", "" }, 
            { "AccountNo", accDetail.AccountNumber },
            { "AccountName", accDetail.AccountHolderName }, 
            { "AccountStatus", "" } 
        };

        // Step 2: Determine inquiry type and get appropriate configuration
        var isWalletInquiry = IsWalletInquiry(request);
        var paymentModeCd = isWalletInquiry ? PaymentModeCodeConstant.WALLET : PaymentModeCodeConstant.ACCOUNT_DEPOSIT;
        var responseCodes = request.PayoutDetailResponse == null ? new PaymentModeResponseCodes() :
            request.PayoutDetailResponse.GetResponseCodes(paymentModeCd);

        // Step 3: Get success status codes based on inquiry type (wallet vs account)
        var successStatuses = isWalletInquiry ?
            responseCodes.WalletInquirySuccessStatus
            : responseCodes.AccountInquirySuccessStatus;

        // Step 4: Determine if we need to validate specific success status codes
        // This checks whether the partner configuration defines specific success status codes
        // that need to be validated for this type of account inquiry operation
        var responseCode = responseSummary["ResponseCode"];
        var isSuccessStatusCheckRequired = successStatuses != null && successStatuses.Count != 0 && !string.IsNullOrWhiteSpace(responseCode);

        // Step 5: Evaluate success based on partner configuration
        // Logic: If no success codes configured -> default to success
        //        If success codes configured -> check if response code matches
        bool isSuccess;
        if (!isSuccessStatusCheckRequired)
            isSuccess = true;
        else
            isSuccess = successStatuses?.Contains(responseCode, StringComparer.OrdinalIgnoreCase) == true;

        // Step 6: Handle partner failure responses
        if (!isSuccess)
        {
            return CreateFailedValidationResult(responseSummary["ResponseDescription"], responseSummary["ResponseCode"]);
        }

        // Step 7: Perform account name validation and matching
        var accountValidationName = responseSummary["AccountName"];
        var doesNameMatch = true;

        var receiverName = request.ReceiverFirstName + request.ReceiverMiddleName + request.ReceiverLastName;
        if (request.PayoutDetailResponse?.AccountValidationNameChecked ?? false)
        {
            // Compare account name from partner with expected receiver name
            doesNameMatch = HelperExtension.EqualsNamesIgnoringCase(accountValidationName, receiverName);
        }

        // Step 8: Create standardized account validation result with name matching details
        return new AccountValidationApiResult
        {
            TimeStamp = DateTime.Now,                                     // Current timestamp for tracking
            NameMismatched = !doesNameMatch,                              // Flag indicating name mismatch
            Success = doesNameMatch,                                      // Overall success based on name matching
            Remarks = doesNameMatch
                ? responseSummary["ResponseDescription"]                          // Success message from partner
                : MessageConstant.ACCOUNT_INQUIRY_FAILED_NAME_MISMATCHED, // Standard name mismatch message
            AccountNumber = request.AccountNumber,                        // Original account number from request
            AccountName = doesNameMatch ? accountValidationName : receiverName, // Validated or original name
            PartnerResponse = JObject.FromObject(response).ToString(),    // Full partner response as JSON
            StatusCode = responseSummary["ResponseCode"],                         // Partner response code
        };
    }

    /// <summary>
    /// Creates a failed account validation result with consistent error handling
    /// </summary>
    private static AccountValidationApiResult CreateFailedValidationResult(
        string errorMessage,
        string? statusCode
    )
    {
        return new AccountValidationApiResult
        {
            TimeStamp = DateTime.Now,
            Success = false,
            Remarks = MessageConstant.ACCOUNT_INQUIRY_FAILED.WithResponseDescription(errorMessage),
            StatusCode = statusCode ?? "",
            PartnerResponse = errorMessage
        };
    }

    private static bool IsWalletInquiry(AccountInquiryQuery request)
    {
        return !string.IsNullOrEmpty(request.WalletNumber) || request.PaymentModeCd == PaymentModeCodeConstant.WALLET;
    }
}

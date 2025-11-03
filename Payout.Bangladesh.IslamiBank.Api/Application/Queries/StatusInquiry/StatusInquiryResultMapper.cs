using System.Globalization;
using Newtonsoft.Json.Linq;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Helpers;
using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;

/// <summary>
/// Static mapper class for converting StatusInquiryResponse results to API response format.
/// Transforms partner-specific status inquiry responses into standardized API results
/// for consistent client consumption across different partner integrations.
/// </summary>
public static class StatusInquiryResultMapper
{
    /// <summary>
    /// Maps a StatusInquiryResponse service result to a standardized API result.
    /// Transforms partner-specific status data into the common API format
    /// used by clients for transaction status tracking operations.
    /// </summary>
    /// <param name="statusInquiryResponse">The service result containing status inquiry response data</param>
    /// <param name="transactionId">Transaction identifier for tracking</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Partner configuration details</param>
    /// <returns>Standardized API result containing mapped status information</returns>
    public static ApiResult ToApiResult(
        this VanillaServiceResult<StatusInquiryResponse>? statusInquiryResponse,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Step 1: Validate input parameters - ensure we have a valid response object
        if (statusInquiryResponse == null)
        {
            return CreateFailedResult("Invalid response", parentPayAgentCd, transactionId, null);
        }

        // Step 2: Check if the service call itself failed (network, authentication, etc.)
        if (!statusInquiryResponse.Succeeded)
        {
            var error = statusInquiryResponse.Errors?.FirstOrDefault();
            var errorMessage = error?.Message ?? "Service execution failed";
            return CreateFailedResult(errorMessage, parentPayAgentCd, transactionId, error?.Code.ToString(CultureInfo.InvariantCulture));
        }

        // Step 3: Validate response data - ensure partner returned actual data
        var data = statusInquiryResponse.Data;
        if (data == null)
        {
            return CreateFailedResult("Empty response from partner", parentPayAgentCd, transactionId, null);
        }

        // Step 4: Process successful response and create standardized API result
        return CreateApiResult(data, transactionId, parentPayAgentCd, paymentModeCd, payoutDetail);
    }

    /// <summary>
    /// Creates a standardized API result based on success status and parsed response
    /// </summary>
    private static ApiResult CreateApiResult(
        StatusInquiryResponse response,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        var statusDetail = StatusDetail.FromResponse(response);
        // Step 1: Extract key response fields from partner response
        // Map these fields based on actual partner API response structure
        var responseSummary = new Dictionary<string, string>
        {
            { "ResponseCode", statusDetail.Status }, 
            { "ResponseDescription", "" }, 
            { "PartnerTransactionStatus", statusDetail.TransactionStatus }, 
            { "PartnerId", "" }, 
        };

        // Step 2: Build transaction information for logging and tracking
        var transactionInfo = ResultMapper.BuildTransactionInfo(parentPayAgentCd, transactionId);

        // Step 3: Get partner configuration for this payment mode
        var responseCodes = payoutDetail.GetResponseCodes(paymentModeCd);
        var responseCode = responseSummary["ResponseCode"];

        // Step 4: Determine if we need to validate specific success status codes
        // This checks whether the partner configuration defines specific success status codes
        // that need to be validated for status inquiry operations
        var isSuccessStatusCheckRequired = responseCodes.StatusInquirySuccessStatus != null &&
            responseCodes.StatusInquirySuccessStatus.Count != 0 && !string.IsNullOrWhiteSpace(responseCode);

        // Step 5: Evaluate success based on partner configuration
        // Logic: If no success codes configured -> default to success
        //        If success codes configured -> check if response code matches
        bool isSuccess;
        if (!isSuccessStatusCheckRequired)
            isSuccess = true;
        else
            isSuccess = responseCodes.StatusInquirySuccessStatus?.Contains(responseCode, StringComparer.OrdinalIgnoreCase) == true;

        // Step 6: Handle partner failure responses
        if (!isSuccess)
        {
            return CreateFailedResult(responseSummary["ResponseDescription"], parentPayAgentCd, transactionId, responseSummary["ResponseCode"]);
        }

        // Step 7: Determine transaction status based on partner response codes
        // Map partner status codes to standardized transaction status values
        string? transactionStatusCode;
        var paymentResponseCodes = payoutDetail.GetResponseCodes(paymentModeCd);
        switch (responseSummary["PartnerTransactionStatus"])
        {
            case { } code when paymentResponseCodes.PaidStatus?.Contains(code, StringComparer.OrdinalIgnoreCase) == true:
                transactionStatusCode = nameof(TRANSACTION_STATUS.Paid);
                break;
            case { } code when paymentResponseCodes.VoidStatus?.Contains(code, StringComparer.OrdinalIgnoreCase) == true:
                transactionStatusCode = nameof(TRANSACTION_STATUS.TransactionVoid);
                break;
            default:
                transactionStatusCode = nameof(TRANSACTION_STATUS.TransactionUnPaid);
                break;
        }

        // Step 8: Prepare response codes and messages for client consumption
        var partnerMessage = string.IsNullOrEmpty(responseCode)
            ? string.Empty
            : ResultMapper.BuildPartnerMessage(responseSummary);

        // Step 9: Create standardized API result object with status inquiry details
        return new ApiResult
        {
            Success = isSuccess,                                          // Overall operation success flag
            TransactionId = transactionId,                                // Transaction ID for tracking
            PayoutPartner = parentPayAgentCd,                            // Payment partner identifier
            Remarks = MessageConstant.STATUS_INQUIRY_SUCCESS + transactionInfo, // Human-readable success message with context
            StatusCode = transactionStatusCode,                           // Mapped transaction status (Paid/Void/UnPaid)
            PartnerResponse = JObject.FromObject(response).ToString(),    // Full partner response as JSON
            PartnerMessage = partnerMessage,                               // Formatted partner message
            PartnerId = responseSummary["PartnerId"] // Partner transaction identifier
        };
    }

    /// <summary>
    /// Creates a failed API result with consistent error handling.
    /// Standardizes error responses across all failure scenarios (null input, service failures, empty responses).
    /// </summary>
    /// <param name="errorMessage">The specific error message describing what went wrong</param>
    /// <param name="parentPayAgentCd">Parent payment agent code for tracking</param>
    /// <param name="transactionId">Transaction ID for correlation and logging</param>
    /// <param name="statusCode">Optional status code from partner or service error</param>
    /// <returns>Standardized failed API result with error details</returns>
    private static ApiResult CreateFailedResult(
        string errorMessage,
        string parentPayAgentCd,
        long transactionId,
        string? statusCode
    )
    {
        // Delegate to the common ResultMapper helper to ensure consistent error formatting
        // across all result mappers in the application
        return ResultMapper.CreateFailedResult(
            MessageConstant.STATUS_INQUIRY_FAILED,       // Base failure message constant
            parentPayAgentCd,                            // Payment agent for tracking
            transactionId,                               // Transaction ID for correlation
            statusCode,                                  // Partner or service status code
            errorMessage                                 // Specific error details
        );
    }
}

using System.Globalization;
using Newtonsoft.Json.Linq;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Helpers;
using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Confirm;

/// <summary>
/// Static mapper class for converting ConfirmTransactionResponse results to API response format.
/// Transforms partner-specific confirmation responses into standardized API results
/// for consistent client consumption across different partner integrations.
/// </summary>
public static class ConfirmTransactionResultMapper
{
    /// <summary>
    /// Maps a ConfirmTransactionResponse service result to a standardized API result.
    /// Transforms partner-specific confirmation response data into the common API format
    /// used by clients for transaction confirmation operations.
    /// </summary>
    /// <param name="response">The service result containing confirmation response data</param>
    /// <param name="transactionId">Transaction identifier for tracking</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Partner configuration details</param>
    /// <returns>Standardized API result containing mapped confirmation information</returns>
    public static ApiResult ToApiResult(
        this VanillaServiceResult<ConfirmTransactionResponse>? response,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
        )
    {
        // Step 1: Validate input parameters - ensure we have a valid response object
        if (response == null)
        {
            return CreateFailedResult("Invalid response", parentPayAgentCd, transactionId, null);
        }

        // Step 2: Check if the service call itself failed (network, authentication, etc.)
        if (!response.Succeeded)
        {
            var error = response.Errors?.FirstOrDefault();
            var errorMessage = error?.Message ?? "Service execution failed";
            return CreateFailedResult(errorMessage, parentPayAgentCd, transactionId, error?.Code.ToString(CultureInfo.InvariantCulture));
        }

        // Step 3: Validate response data - ensure partner returned actual data
        var data = response.Data;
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
        ConfirmTransactionResponse response,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Step 1: Extract key response fields from partner response
        // Map these fields based on actual partner API response structure
        var responseSummary = new Dictionary<string, string>
        {
            { "ResponseCode", "" }, //As per partner response. Examples are response.Code/response.StatusCode/response.ResponseCode
            { "ResponseDescription", "" } //As per partner response. Examples are response.Message/response.StatusDescription/response.ResponseDescription/response.Description
        };

        // Step 2: Build transaction information for logging and tracking
        var transactionInfo = ResultMapper.BuildTransactionInfo(parentPayAgentCd, transactionId);

        // Step 3: Get partner configuration for this payment mode
        var responseCodes = payoutDetail.GetResponseCodes(paymentModeCd);
        var responseCode = responseSummary["ResponseCode"];

        // Step 4: Determine if we need to validate specific success status codes
        // If no success statuses are configured, we assume all responses are successful
        var isSuccessStatusCheckRequired = responseCodes.ConfirmTransactionSuccessStatus != null &&
            responseCodes.ConfirmTransactionSuccessStatus.Count != 0 && !string.IsNullOrWhiteSpace(responseCode);

        // Step 5: Evaluate success based on partner configuration
        // Logic: If no success codes configured -> default to success
        //        If success codes configured -> check if response code matches
        bool isSuccess;
        if (!isSuccessStatusCheckRequired)
            isSuccess = true;
        else
            isSuccess = responseCodes.ConfirmTransactionSuccessStatus?.Contains(responseCode, StringComparer.OrdinalIgnoreCase) == true;

        // Step 6: Build user-friendly message with transaction context
        var baseMessage = isSuccess ? MessageConstant.CONFIRM_TRANSACTION_SUCCESS : MessageConstant.CONFIRM_TRANSACTION_FAILED;
        var remarks = baseMessage + transactionInfo.WithResponseDescription(responseSummary["ResponseDescription"]);

        // Step 7: Prepare response codes and messages for client consumption
        // Use "NA" as default status code when partner doesn't provide one
        var statusCode = string.IsNullOrEmpty(responseCode) ? "NA" : responseCode;
        var partnerMessage = string.IsNullOrEmpty(responseCode)
            ? string.Empty
            : ResultMapper.BuildPartnerMessage(responseSummary);

        // Step 8: Create standardized API result object
        return new ApiResult
        {
            Success = isSuccess,                                          // Overall operation success flag
            Remarks = remarks,                                            // Human-readable message with context
            StatusCode = statusCode,                                      // Partner response code or "NA"
            PartnerResponse = JObject.FromObject(response).ToString(),    // Full partner response as JSON
            PartnerMessage = partnerMessage                               // Formatted partner message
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
            MessageConstant.CONFIRM_TRANSACTION_FAILED,    // Base failure message constant
            parentPayAgentCd,                              // Payment agent for tracking
            transactionId,                                 // Transaction ID for correlation
            statusCode,                                    // Partner or service status code
            errorMessage                                   // Specific error details
        );
    }
}

using System.Globalization;
using Newtonsoft.Json.Linq;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Helpers;
using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Send;

/// <summary>
/// Static mapper class for converting SendTransactionResponse results to API response format.
/// Transforms partner-specific send transaction responses into standardized API results
/// for consistent client consumption across different partner integrations.
/// </summary>
public static class SendTransactionResultMapper
{
    /// <summary>
    /// Maps a SendTransactionResponse service result to a standardized API result.
    /// Transforms partner-specific send response data into the common API format
    /// used by clients for immediate transaction processing operations.
    /// </summary>
    /// <param name="sendTransactionResponse">The service result containing send response data</param>
    /// <param name="transactionId">Transaction identifier for tracking</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Partner configuration details</param>
    /// <returns>Standardized API result containing mapped transaction information</returns>
    public static ApiResult ToApiResult(
        this VanillaServiceResult<SendTransactionResponse>? sendTransactionResponse,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Step 1: Validate input parameters - ensure we have a valid response object
        if (sendTransactionResponse == null)
        {
            return CreateFailedResult("Invalid response", parentPayAgentCd, transactionId, null);
        }

        // Step 2: Check if the service call itself failed (network, authentication, etc.)
        if (!sendTransactionResponse.Succeeded)
        {
            var error = sendTransactionResponse.Errors?.FirstOrDefault();
            var errorMessage = error?.Message ?? "Service execution failed";
            return CreateFailedResult(errorMessage, parentPayAgentCd, transactionId, error?.Code.ToString(CultureInfo.InvariantCulture));
        }

        // Step 3: Validate response data - ensure partner returned actual data
        var data = sendTransactionResponse.Data;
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
        SendTransactionResponse response,
        long transactionId,
        string parentPayAgentCd,
        string paymentModeCd,
        PayoutDetailResponse payoutDetail
    )
    {
        var sendTxnDetail = SendTxnDetail.FromResponse(response);
        // Step 1: Extract key response fields from partner response
        // Map these fields based on actual partner API response structure
        var responseSummary = new Dictionary<string, string>
        {
            { "ResponseCode", sendTxnDetail.ResponseCode }, 
            { "ResponseDescription", "" } 
        };

        // Step 2: Build transaction information for logging and tracking
        var transactionInfo = ResultMapper.BuildTransactionInfo(parentPayAgentCd, transactionId);

        // Step 3: Get partner configuration for this payment mode
        var responseCodes = payoutDetail.GetResponseCodes(paymentModeCd);
        var responseCode = responseSummary["ResponseCode"];

        // Step 4: Determine if we need to validate specific success status codes
        // If no success statuses are configured, we assume all responses are successful
        var isSuccessStatusCheckRequired = responseCodes.SendTransactionSuccessStatus != null &&
            responseCodes.SendTransactionSuccessStatus.Count != 0 && !string.IsNullOrWhiteSpace(responseCode);

        // Step 5: Evaluate success based on partner configuration
        // Logic: If no success codes configured -> default to success
        //        If success codes configured -> check if the response code matches
        bool isSuccess;
        if (!isSuccessStatusCheckRequired)
            isSuccess = true;
        else
            isSuccess = responseCodes.SendTransactionSuccessStatus?.Contains(responseCode, StringComparer.OrdinalIgnoreCase) == true;

        // Step 6: Build user-friendly message with transaction context
        var baseMessage = isSuccess ? MessageConstant.SEND_TRANSACTION_SUCCESS : MessageConstant.SEND_TRANSACTION_FAILED;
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
            MessageConstant.SEND_TRANSACTION_FAILED,       // Base failure message constant
            parentPayAgentCd,                              // Payment agent for tracking
            transactionId,                                 // Transaction ID for correlation
            statusCode,                                    // Partner or service status code
            errorMessage                                   // Specific error details
        );
    }
}

using System.Globalization;
using Newtonsoft.Json.Linq;
using VPayout.CommonService.Constants;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Helpers;
using VPayout.CommonService.Models;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;

/// <summary>
/// Static mapper class for converting BalanceInquiryResponse results to API response format.
/// Transforms partner-specific balance inquiry responses into standardized API results
/// for consistent client consumption across different partner integrations.
/// </summary>
public static class BalanceInquiryResultMapper
{
    /// <summary>
    /// Maps a BalanceInquiryResponse service result to a standardized API result.
    /// Transforms partner-specific balance data into the common API format
    /// used by clients for balance inquiry operations.
    /// </summary>
    /// <param name="balanceInquiryResponse">The service result containing balance inquiry response data</param>
    /// <param name="transactionId">Transaction identifier for tracking</param>
    /// <param name="parentPayAgentCd">Parent payment agent code</param>
    /// <param name="paymentModeCd">Payment mode code</param>
    /// <param name="payoutDetail">Partner configuration details</param>
    /// <returns>Standardized API result containing mapped balance information</returns>
    public static List<ApiResult> ToApiResultList(
        this VanillaServiceResult<BalanceInquiryResponse>? balanceInquiryResponse,
        long transactionId,
        string parentPayAgentCd,
        PayoutDetailResponse payoutDetail
    )
    {
        // Input validation
        if (balanceInquiryResponse == null)
        {
            return [CreateFailedResult("Invalid response", parentPayAgentCd, transactionId, null)];
        }

        // Handle service execution failure
        if (!balanceInquiryResponse.Succeeded)
        {
            var error = balanceInquiryResponse.Errors?.FirstOrDefault();
            var errorMessage = error?.Message ?? "Service execution failed";
            return [CreateFailedResult(errorMessage, parentPayAgentCd, transactionId, error?.Code.ToString(CultureInfo.InvariantCulture))];
        }

        // Handle empty or null response data
        var data = balanceInquiryResponse.Data;
        if (data == null)
        {
            return [CreateFailedResult("Empty response from partner", parentPayAgentCd, transactionId, null)];
        }

        return CreateApiResultList(data, transactionId, parentPayAgentCd, payoutDetail);
    }

    /// <summary>
    /// Creates a standardized API result based on success status and parsed response
    /// </summary>
    private static List<ApiResult> CreateApiResultList(
        BalanceInquiryResponse response,
        long transactionId,
        string parentPayAgentCd,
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

        // Step 3: Get partner configuration for balance inquiry operations
        var responseCodes = payoutDetail.GetResponseCodes(null!);
        var responseCode = responseSummary["ResponseCode"];

        // Step 4: Determine if we need to validate specific success status codes
        // This checks whether the partner configuration defines specific success status codes
        // that need to be validated for balance inquiry operations
        var isSuccessStatusCheckRequired = responseCodes.BalanceInquirySuccessStatus != null &&
            responseCodes.BalanceInquirySuccessStatus.Count != 0 && !string.IsNullOrWhiteSpace(responseCode);

        // Step 5: Evaluate success based on partner configuration
        // Logic: If no success codes configured -> default to success
        //        If success codes configured -> check if the response code matches
        bool isSuccess;
        if (!isSuccessStatusCheckRequired)
            isSuccess = true;
        else
            isSuccess = responseCodes.BalanceInquirySuccessStatus?.Contains(responseCode, StringComparer.OrdinalIgnoreCase) == true;

        // Step 6: Build user-friendly message with transaction context
        var baseMessage = isSuccess ? MessageConstant.BALANCE_INQUIRY_SUCCESS : MessageConstant.BALANCE_INQUIRY_FAILED;
        var remarks = baseMessage + transactionInfo.WithResponseDescription(responseSummary["ResponseDescription"]);

        // Step 7: Prepare response codes and messages for client consumption
        // Use "NA" as default status code when partner doesn't provide one
        var statusCode = string.IsNullOrEmpty(responseCode) ? "NA" : responseCode;
        var partnerMessage = string.IsNullOrEmpty(responseCode)
            ? string.Empty
            : ResultMapper.BuildPartnerMessage(responseSummary);

        // Step 8: Create standardized API result object
        return [new ApiResult
        {
            Success = isSuccess,                                          // Overall operation success flag
            Remarks = remarks,                                            // Human-readable message with context
            StatusCode = statusCode,                                      // Partner response code or "NA"
            PartnerResponse = JObject.FromObject(response).ToString(),    // Full partner response as JSON
            PartnerMessage = partnerMessage                               // Formatted partner message
        }];
    }

    /// <summary>
    /// Creates a failed API result with consistent error handling
    /// </summary>
    private static ApiResult CreateFailedResult(
        string errorMessage,
        string parentPayAgentCd,
        long transactionId,
        string? statusCode
    )
    {
        return ResultMapper.CreateFailedResult(
            MessageConstant.BALANCE_INQUIRY_FAILED,
            parentPayAgentCd,
            transactionId,
            statusCode,
            errorMessage
        );
    }
}

using System.Globalization;
using System.Net;
using Newtonsoft.Json;
using Payout.Bangladesh.IslamiBank.Api.Constants;
using Payout.Bangladesh.IslamiBank.Api.Interfaces;
using Serilog;
using VPayout.CommonService.Interfaces;
using VPayout.CommonService.Models;
using VSoap.Client.Interfaces;
using VUtility.Response;


namespace Payout.Bangladesh.IslamiBank.Api.Services;

/// <summary>
/// Implementation of IPartnerApiService for communicating with partner's API system.
/// This is a template implementation that requires customization based on the specific
/// partner's API specification and communication requirements.
/// </summary>
/// <remarks>
/// This service acts as the concrete implementation for partner API communication.
/// It handles:
/// - HTTP/SOAP client configuration and initialization
/// - Request serialization and response deserialization
/// - Authentication and security header management
/// - Error handling and response mapping to standard format
/// - Retry logic and timeout management
/// 
/// IMPORTANT: This is a template implementation with placeholder methods.
/// Each method must be implemented according to the partner's specific API requirements.
/// 
/// For REST APIs: Implement HTTP client calls with proper JSON serialization
/// For SOAP APIs: Use SOAP client factory to create and configure SOAP clients
/// </remarks>
public class PartnerApiService : IPartnerApiService
{

    private readonly IVSoapClientFactory? _soapClientFactory;
    private readonly IVLogger? _vLogger;

    public PartnerApiService(IVSoapClientFactory soapClientFactory, IVLogger vLogger)
    {
        _soapClientFactory = soapClientFactory;
        _vLogger = vLogger;
    }

    /// <summary>
    /// Sends a generic SOAP request to the partner API for any operation.
    /// Handles all SOAP-based communication with proper serialization, authentication, and error handling.
    /// </summary>
    /// <typeparam name="T">Expected response type from the partner SOAP API</typeparam>
    /// <param name="parentPayAgentCd">The partner payment agent code.</param>
    /// <param name="transactionId">The transaction identifier.</param>
    /// <param name="jsonRequest">Serialized JSON request containing operation details</param>
    /// <param name="method">Payout method configuration</param>
    /// <param name="payoutDetail">Partner configuration containing SOAP endpoint and credentials</param>
    /// <param name="cancellationToken">Token to cancel the SOAP operation</param>
    /// <returns>Service result containing deserialized response of type T or error information</returns>
    /// <remarks>
    /// Implementation:
    /// - Creates SOAP client using the factory with proper configuration
    /// - Converts JSON request to SOAP message format as required by partner
    /// - Handles SOAP faults and converts them to standard error responses
    /// - Logs SOAP request/response for debugging and audit purposes
    /// </remarks>
    public async Task<VanillaServiceResult<T>> SendSoapRequest<T>(
        string parentPayAgentCd,
        long transactionId,
        string jsonRequest,
        PayoutMethod method,
        PayoutDetailResponse payoutDetail,
        CancellationToken cancellationToken = default
    ) where T : class
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(payoutDetail);
        ArgumentNullException.ThrowIfNull(_soapClientFactory);
        ArgumentNullException.ThrowIfNull(_vLogger);

        Log.Information("{MethodName}_Request {@Request}", method.MethodName, JsonConvert.DeserializeObject(jsonRequest));

        var requestResponseDetail = CreateRequestResponseModel(method, jsonRequest);
        string transactionIdString = transactionId.ToString(CultureInfo.InvariantCulture);
        await _vLogger.LogRequestResponse(payoutDetail.ParentPayAgentCd, method.MethodName, transactionIdString,
            requestResponseDetail);

        var soapClient = _soapClientFactory.CreateClient(SoapConstant.DEFAULT_CLIENT);
        var result = await soapClient.PostAsync<T>(
            jsonBody: jsonRequest,
            url: payoutDetail?.BaseUrl ?? "", // Get From <soap:address location="..."/>
            action: "urn:" + method.MethodUrl, // Get Value From <soap:operation soapAction="..."/> 
            operationName: method.MethodUrl, // Get Value From <operation name="...">
            requestElementName: method.MethodUrl, // Get Value FROM <s:element name="..."> 
            cancellationToken: cancellationToken
        );

        // Process successful SOAP communication
        if (result is { Succeeded: true })
        {
            Log.Information("{MethodName}_Response {@Response}", method.MethodName, result.Data);

            requestResponseDetail.ResponseBody = JsonConvert.SerializeObject(result.Data);
            await _vLogger.LogRequestResponse(parentPayAgentCd, method.MethodName, transactionIdString,
                requestResponseDetail, "Success");

            if (result.Data == null)
                return VanillaServiceResult.Failed<T>(
                    VanillaServiceError.CustomMessage("Empty Response Received or Failed to parse Response from Partner"));

            return VanillaServiceResult.Success(result.Data);
        }

        Log.Information("{MethodName}_Error {@Response}", method.MethodName, result.Error);
        requestResponseDetail.ResponseBody = result.Error?.Message ?? "";
        await _vLogger.LogRequestResponse(parentPayAgentCd, method.MethodName, transactionIdString,
            requestResponseDetail, "Error");

        return VanillaServiceResult.Failed<T>(
            VanillaServiceError.CustomMessage(
                $"Code: {HttpStatusCode.InternalServerError} Message: {result.Error?.Message}"));
    }

    private static RequestResponseModel CreateRequestResponseModel(PayoutMethod payoutMethod, string jsonRequest)
    {
        return new RequestResponseModel
        {
            RequestTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture),
            RequestUrl = payoutMethod.MethodName,
            Headers = "",
            RequestBody = jsonRequest ?? "",
        };
    }
}

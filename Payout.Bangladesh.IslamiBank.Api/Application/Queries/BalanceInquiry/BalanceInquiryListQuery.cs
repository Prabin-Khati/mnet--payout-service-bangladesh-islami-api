using VUtility;
using VUtility.Interfaces;
using VUtility.Response;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;

/// <summary>
/// Query for retrieving a list of balance information results from the partner's system.
/// Used for batch balance inquiries or when multiple balance results need to be returned
/// in a standardized list format for client consumption.
/// </summary>
public class BalanceInquiryListQuery : IRequestWrapper<List<ApiResult>>
{
    /// <summary>
    /// Gets or sets the parent payment agent code for the balance inquiry.
    /// This identifies which partner configuration and credentials to use for the balance check.
    /// </summary>
    public string ParentPayAgentCd { get; set; } = string.Empty;
}

/// <summary>
/// Handler for BalanceInquiryListQuery that processes batch balance inquiry requests.
/// Delegates to individual balance inquiry operations and formats results as a list
/// of standardized API results for consistent client consumption.
/// </summary>
public class BalanceInquiryListQueryHandler(
    IMediator mediator,
    ILogger logger
) : IRequestHandlerWrapper<BalanceInquiryListQuery, List<ApiResult>>
{
    /// <summary>
    /// Handles the balance inquiry list request by processing balance retrieval operations.
    /// Creates individual balance queries, processes them through the mediator, and formats
    /// the results as a standardized list of API results.
    /// </summary>
    /// <param name="request">The balance inquiry list query to process</param>
    /// <param name="cancellationToken">Token to cancel the operation</param>
    /// <returns>Service result containing list of balance API results or error information</returns>
    public async Task<VanillaServiceResult<List<ApiResult>>> Handle(
        BalanceInquiryListQuery request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Validate that the request is not null to prevent runtime errors
            Guard.Against.Null(request, message: "BalanceInquiryListQuery request cannot be null");

            // Create individual balance inquiry with timestamp-based transaction ID
            var balanceQuery = new BalanceInquiryQuery
            {
                ParentPayAgentCd = request.ParentPayAgentCd,
                TransactionId = DateTime.Now.Ticks
            };

            // Process the balance inquiry through the mediator
            var balanceResponse = await mediator.Send(balanceQuery, cancellationToken);

            // Format the response as a list of API results for client consumption
            var apiResult = balanceResponse.ToApiResultList(balanceQuery.TransactionId, request.ParentPayAgentCd,
                balanceQuery.PayoutDetailResponse!);
            return VanillaServiceResult.Success(apiResult);
        }
        catch (Exception ex)
        {
            // Handle and log any exceptions that occur during balance list processing
            return ex.HandleException<BalanceInquiryListQueryHandler, List<ApiResult>>(logger, request);
        }
    }
}

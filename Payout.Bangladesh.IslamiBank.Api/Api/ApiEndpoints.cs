using Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;
using VPayout.CommonService.Extensions;
using VPayout.CommonService.Models;


namespace Payout.Bangladesh.IslamiBank.Api.Api;

/// <summary>
/// Static class for registering minimal API endpoints for the Payout Service.
/// Provides endpoint configuration for enabled transaction and inquiry operations.
/// All endpoints use MediatR for command/query handling and return typed results.
/// Features included depend on template configuration during generation.
/// </summary>
public static class ApiEndpoints
{
    /// <summary>
    /// Registers all configured API endpoints for the Payout Service.
    /// Only endpoints for enabled features will be registered based on template parameters.
    /// Configures minimal API endpoints with proper routing, OpenAPI documentation,
    /// and MediatR integration for handling commands and queries.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder to register endpoints with</param>
    public static void RegisterEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Account Validation Endpoint
        // Validates receiver account details and performs name matching against partner's system.
        // Used for both pre-validation (back office) and real-time transaction flow validation.
        // This endpoint:
        // - Validates account existence at the partner
        // - Performs name matching for fraud prevention
        // - Sets IsBackOfficeRequest flag for appropriate routing
        // - Returns account details and validation status
        endpoints.MapPost(METHOD_URL.ACCOUNT_VALIDATE_UI.ToMethodUrl(),
                async (IMediator mediator, BackOfficeAccountValidationRequestModel query) =>
                {
                    // Convert request to account inquiry query and mark as back office request
                    var accountInquiryQuery = new AccountInquiryQuery
                    {
                        ParentPayAgentCd = query.ParentPayAgentCd,
                        BankCode = query.BankCode,
                        AccountNumber = query.AccountNumber,
                        WalletType = query.WalletType,
                        WalletNumber = query.WalletNumber,
                        ReceiverFirstName = query.ReceiverFirstName,
                        ReceiverMiddleName = query.ReceiverMiddleName,
                        ReceiverLastName = query.ReceiverLastName,
                        IsBackOfficeRequest = true
                    };
                    var response = await mediator.Send(accountInquiryQuery);
                    return TypedResults.Ok(response);
                })
            .WithName("AccountInquiryQuery")
            .WithOpenApi();

        // Partner Balance Inquiry Endpoint
        // Retrieves current account balance information from partner's system for specified agents.
        // Used for administrative monitoring, reconciliation, and partner status verification.
        // This endpoint:
        // - Queries partner API for current balance information
        // - Supports multiple agent account inquiries in single request
        // - Returns balance details including available funds and limits
        // - Used for operational monitoring and compliance reporting
        endpoints.MapPost(METHOD_URL.BALANCE_INQUIRY.ToMethodUrl(),
                async (IMediator mediator, BalanceInquiryListQuery query) =>
                {
                    var response = await mediator.Send(query);
                    return TypedResults.Ok(response);
                })
            .WithName("BalanceInquiryQuery")
            .WithOpenApi();

        // Transaction Status Inquiry Endpoint
        // Retrieves current status of existing transactions from partner's API system.
        // Returns detailed transaction status, payment state, and reference information.
        // This endpoint:
        // - Queries partner system for transaction status updates
        // - Returns current payment state (pending, completed, failed, etc.)
        // - Provides transaction reference numbers and timestamps
        // - Used for transaction tracking and customer service inquiries
        endpoints.MapPost(METHOD_URL.STATUS_INQUIRY.ToMethodUrl(),
                async (IMediator mediator, StatusInquiryQuery query) =>
                {
                    var response = await mediator.Send(query);
                    return TypedResults.Ok(response);
                })
            .WithName(endpointName: "StatusInquiryQuery")
            .WithOpenApi();


    }
}

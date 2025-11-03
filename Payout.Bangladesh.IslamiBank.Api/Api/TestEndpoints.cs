using Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Process;
using VPayout.CommonService.Extensions;

namespace Payout.Bangladesh.IslamiBank.Api.Api;
public static class TestEndpoints
{
    /// <summary>
    /// Registers all API endpoints for the Payout Service.
    /// Configures minimal API endpoints with proper routing, OpenAPI documentation,
    /// and MediatR integration for handling commands and queries.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder to register endpoints with</param>
    public static void RegisterTestEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Transaction Processing Endpoint
        // Handles complete transaction processing workflow including validation,
        // balance checks, and transaction execution
        endpoints.MapPost(METHOD_URL.TXN_SEND.ToMethodUrl(),
                async (IMediator mediator, ProcessTransactionCommand command) =>
                {
                    var response = await mediator.Send(command);
                    return TypedResults.Ok(response);
                })
            .WithName("ProcessTransactionCommand")
            .WithOpenApi();
    }
}

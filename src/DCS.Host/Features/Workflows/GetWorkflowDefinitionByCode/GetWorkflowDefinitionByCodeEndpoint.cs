using DCS.Infrastructure.Messaging;

namespace DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;

public static class GetWorkflowDefinitionByCodeEndpoint
{
    public static IEndpointRouteBuilder
MapGetWorkflowDefinitionByCode(this IEndpointRouteBuilder app)
    {
        app.MapGet("/workflows/{code}", async (
            string code,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new
GetWorkflowDefinitionByCodeQuery(code), cancellationToken);
            return result.ToHttpResult();
        });

        return app;
    }
}
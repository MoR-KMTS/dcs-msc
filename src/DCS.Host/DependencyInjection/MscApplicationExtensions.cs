using DCS.Domain.Common;
using DCS.Host.Features.Workflows.CreateWorkflowDefinition;
using DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;
using DCS.Host.Seeding;
using DCS.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace DCS.Host;

public static class MscApplicationExtensions
{
    public static IServiceCollection AddMscApplication(this
IServiceCollection services)
    {
        services.AddMscMessaging();


        services.AddScoped<IRequestHandler<CreateWorkflowDefinitionCommand,
        Result<Ulid>>,
                    CreateWorkflowDefinitionHandler>();

        services.AddScoped<IRequestHandler<GetWorkflowDefinitionByCodeQuery,
        Result<WorkflowDefinitionResponse>>,
                    GetWorkflowDefinitionByCodeHandler>();

        services.AddScoped<MscSeeder>();

        return services;
    }
}
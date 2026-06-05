using DCS.Domain.Common;
using DCS.Domain.Workflows;
using DCS.Infrastructure.Messaging;
using DCS.Infrastructure.Persistence;

namespace DCS.Host.Features.Workflows.CreateWorkflowDefinition;

internal sealed class CreateWorkflowDefinitionHandler(IMscDbContext
dbContext)
    : IRequestHandler<CreateWorkflowDefinitionCommand, Result<Ulid>>
{
    public async Task<Result<Ulid>> Handle(
        CreateWorkflowDefinitionCommand request,
        CancellationToken cancellationToken)
    {
        var definitionResult = WorkflowDefinition.Create(
            request.Code, request.Name, request.Version,
request.IsActive);
        if (definitionResult.IsFailure)
            return Result<Ulid>.Failure(definitionResult.Error);

        var definition = definitionResult.Value;

        foreach (var stageInput in request.Stages)
        {
            var stageResult = definition.AddStage(stageInput.Number,
stageInput.Name, stageInput.Description);
            if (stageResult.IsFailure)
                return Result<Ulid>.Failure(stageResult.Error);

            foreach (var gateInput in stageInput.Gates)
            {
                var gateResult = stageResult.Value.AddGate(
                    gateInput.Code, gateInput.Name, gateInput.Primitive,
                    gateInput.ApproverCount, gateInput.ApproverRoleId);
                if (gateResult.IsFailure)
                    return Result<Ulid>.Failure(gateResult.Error);
            }
        }

        dbContext.WorkflowDefinitions.Add(definition);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<Ulid>.Success(definition.Id);
    }
}
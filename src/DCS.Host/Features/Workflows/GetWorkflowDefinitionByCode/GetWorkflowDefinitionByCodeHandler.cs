using DCS.Domain.Common;
using DCS.Infrastructure.Messaging;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;

internal sealed class GetWorkflowDefinitionByCodeHandler(IMscDbContext
dbContext)
    : IRequestHandler<GetWorkflowDefinitionByCodeQuery,
Result<WorkflowDefinitionResponse>>
{
    public async Task<Result<WorkflowDefinitionResponse>> Handle(
        GetWorkflowDefinitionByCodeQuery request,
        CancellationToken cancellationToken)
    {
        var response = await dbContext.WorkflowDefinitions
            .AsNoTracking()
            .Where(d => d.Code == request.Code)
            .OrderByDescending(d => d.Version)
            .Select(d => new WorkflowDefinitionResponse(
                d.Id,
                d.Code,
                d.Name,
                d.Version,
                d.IsActive,
                d.Stages
                    .OrderBy(s => s.Number)
                    .Select(s => new StageResponse(
                        s.Id,
                        s.Number,
                        s.Name,
                        s.Description,
                        s.Gates
                            .OrderBy(g => g.Code)
                            .Select(g => new GateResponse(
                                g.Id,
                                g.Code,
                                g.Name,
                                g.Primitive,
                                g.ApproverCount,
                                g.ApproverRoleId))
                            .ToList()))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return response is null
            ? Result<WorkflowDefinitionResponse>.Failure(
                Error.NotFound($"Workflow definition '{request.Code}' was not found."))
            : Result<WorkflowDefinitionResponse>.Success(response);
    }
}
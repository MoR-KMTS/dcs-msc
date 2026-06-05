using DCS.Domain.Common;
using DCS.Infrastructure.Messaging;

namespace DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;

public sealed record GetWorkflowDefinitionByCodeQuery(string Code)
    : IQuery<Result<WorkflowDefinitionResponse>>;
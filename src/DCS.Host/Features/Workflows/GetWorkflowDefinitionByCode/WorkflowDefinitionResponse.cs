using DCS.Domain.Workflows;

namespace DCS.Host.Features.Workflows.GetWorkflowDefinitionByCode;

public sealed record WorkflowDefinitionResponse(
    Ulid Id,
    string Code,
    string Name,
    int Version,
    bool IsActive,
    IReadOnlyList<StageResponse> Stages);

public sealed record StageResponse(
    Ulid Id,
    int Number,
    string Name,
    string Description,
    IReadOnlyList<GateResponse> Gates);

public sealed record GateResponse(
    Ulid Id,
    string Code,
    string Name,
    GatePrimitive Primitive,
    int ApproverCount,
    Ulid ApproverRoleId);
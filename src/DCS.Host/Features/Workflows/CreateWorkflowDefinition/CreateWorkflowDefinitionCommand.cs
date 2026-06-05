using DCS.Domain.Common;
using DCS.Domain.Workflows;
using DCS.Infrastructure.Messaging;

namespace DCS.Host.Features.Workflows.CreateWorkflowDefinition;

/// <summary>Create a workflow definition together with its stages and gates.</summary>
public sealed record CreateWorkflowDefinitionCommand(
    string Code,
    string Name,
    int Version,
    bool IsActive,
    IReadOnlyList<CreateStageInput> Stages) : ICommand<Result<Ulid>>;

public sealed record CreateStageInput(
    int Number,
    string Name,
    string Description,
    IReadOnlyList<CreateGateInput> Gates);

public sealed record CreateGateInput(
    string Code,
    string Name,
    GatePrimitive Primitive,
    int ApproverCount,
    Ulid ApproverRoleId);
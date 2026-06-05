using DCS.Domain.Common;

namespace DCS.Domain.Workflows;

public sealed class WorkflowDefinition : Entity
{
    private readonly List<Stage> _stages = [];

    private WorkflowDefinition() { } // used by EF Core when loading fromthe database

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<Stage> Stages => _stages.AsReadOnly();

    public static Result<WorkflowDefinition> Create(string code, string
name, int version, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Error.Validation("Workflow code is required.");
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Workflow name is required.");
        if (version <= 0)
            return Error.Validation("Workflow version must be a positive number.");

        return Result<WorkflowDefinition>.Success(new WorkflowDefinition
        {
            Code = code,
            Name = name,
            Version = version,
            IsActive = isActive,
        });
    }

    public Result<Stage> AddStage(int number, string name, string
description)
    {
        var stage = Stage.Create(Id, number, name, description);
        if (stage.IsFailure)
            return stage;

        _stages.Add(stage.Value);
        return stage;
    }
}
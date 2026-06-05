using DCS.Domain.Common;

namespace DCS.Domain.Workflows;

public sealed class Stage : Entity
{
    private readonly List<Gate> _gates = [];

    private Stage() { }

    public Ulid WorkflowDefinitionId { get; private set; }   //intra-context FK(same msc schema) — allowed
    public int Number { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public IReadOnlyCollection<Gate> Gates => _gates.AsReadOnly();

    public static Result<Stage> Create(Ulid workflowDefinitionId, int
number, string name, string description)
    {
        if (number <= 0)
            return Error.Validation("Stage number must be a positive number.");
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Stage name is required.");
        if (string.IsNullOrWhiteSpace(description))
            return Error.Validation("Stage description is required.");

        return Result<Stage>.Success(new Stage
        {
            WorkflowDefinitionId = workflowDefinitionId,
            Number = number,
            Name = name,
            Description = description,
        });
    }

    public Result<Gate> AddGate(string code, string name, GatePrimitive
primitive, int approverCount, Ulid approverRoleId)
    {
        var gate = Gate.Create(Id, code, name, primitive, approverCount,
approverRoleId);
        if (gate.IsFailure)
            return gate;

        _gates.Add(gate.Value);
        return gate;
    }
}
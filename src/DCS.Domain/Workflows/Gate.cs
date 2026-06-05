using DCS.Domain.Common;

namespace DCS.Domain.Workflows;

public sealed class Gate : Entity
{
    private Gate() { }

    public Ulid StageId { get; private set; }   // intra-context FK (same msc schema) — allowed
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public GatePrimitive Primitive { get; private set; }
    public int ApproverCount { get; private set; }

    /// <summary>
    /// Reference to a Role in a SEPARATE bounded context. Intentionally a bare Ulid value,
    /// NOT a Role navigation property and NOT a cross-schema foreign key (D-4 schema isolation).
    /// </summary>
    public Ulid ApproverRoleId { get; private set; }

    public static Result<Gate> Create(
        Ulid stageId,
        string code,
        string name,
        GatePrimitive primitive,
        int approverCount,
        Ulid approverRoleId)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Error.Validation("Gate code is required.");
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Gate name is required.");
        if (approverCount <= 0)
            return Error.Validation("Gate approver count must be a positive number.");
        if (primitive == GatePrimitive.NofN && approverCount < 2)
            return Error.Validation("An N-of-N gate requires at least two approvers.");

        return Result<Gate>.Success(new Gate
        {
            StageId = stageId,
            Code = code,
            Name = name,
            Primitive = primitive,
            ApproverCount = approverCount,
            ApproverRoleId = approverRoleId,
        });
    }
}
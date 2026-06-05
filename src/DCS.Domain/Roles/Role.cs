using DCS.Domain.Common;

namespace DCS.Domain.Roles;

public sealed class Role : Entity
{
    private Role() { }

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Family { get; private set; } = string.Empty;

    public static Result<Role> Create(string code, string name, string
family)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Error.Validation("Role code is required.");
        if (string.IsNullOrWhiteSpace(name))
            return Error.Validation("Role name is required.");
        if (string.IsNullOrWhiteSpace(family))
            return Error.Validation("Role family is required.");

        return Result<Role>.Success(new Role
        {
            Code = code,
            Name = name,
            Family = family,
        });
    }
}
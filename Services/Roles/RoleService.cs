using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Role queries and mutations. Persistence is supplied by <see cref="IRolePersistence"/>.
/// </summary>
public sealed class RoleService : IRoleService
{
    private readonly IRolePersistence _persistence;

    public RoleService(IRolePersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return _persistence.GetRolesAsync(cancellationToken);
    }

    public Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return _persistence.GetRoleByIdAsync(roleId, cancellationToken);
    }

    public async Task<int> CreateAsync(RoleWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var name = NormalizeRequiredName(data.Name);
        await EnsureUniqueNameAsync(name, null, cancellationToken).ConfigureAwait(false);
        var description = NormalizeDescription(data.Description);
        var now = DateTime.UtcNow;

        var role = new Role
        {
            Name = name,
            Description = description,
            IsSystemRole = data.IsSystemRole,
            IsActive = data.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        var persisted = await _persistence.CreateRoleAsync(role, cancellationToken).ConfigureAwait(false);
        return persisted.Id;
    }

    public async Task UpdateAsync(int roleId, RoleWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var role = await RequireRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        var name = NormalizeRequiredName(data.Name);
        await EnsureUniqueNameAsync(name, roleId, cancellationToken).ConfigureAwait(false);
        role.Name = name;
        role.Description = NormalizeDescription(data.Description);
        role.IsSystemRole = data.IsSystemRole;
        role.IsActive = data.IsActive;
        role.UpdatedAt = DateTime.UtcNow;

        await _persistence.UpdateRoleAsync(role, cancellationToken).ConfigureAwait(false);
    }

    public Task ActivateAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(roleId, isActive: true, cancellationToken);
    }

    public Task DeactivateAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(roleId, isActive: false, cancellationToken);
    }

    private async Task SetActiveAsync(int roleId, bool isActive, CancellationToken cancellationToken)
    {
        var role = await RequireRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        role.IsActive = isActive;
        role.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateRoleAsync(role, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Role> RequireRoleAsync(int roleId, CancellationToken cancellationToken)
    {
        return await _persistence.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Role {roleId} was not found.");
    }

    private async Task EnsureUniqueNameAsync(
        string name,
        int? exceptRoleId,
        CancellationToken cancellationToken)
    {
        var roles = await _persistence.GetRolesAsync(cancellationToken).ConfigureAwait(false);
        if (roles.Any(role => role.Id != exceptRoleId && string.Equals(role.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Role name '{name}' is already in use.");
        }
    }

    private static string NormalizeRequiredName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("Name is required.", nameof(RoleWriteData.Name));
        }

        return trimmed;
    }

    private static string NormalizeDescription(string? description)
    {
        return description?.Trim() ?? string.Empty;
    }
}

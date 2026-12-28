using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Accounts;

/// <summary>What a route can demand. Routes never name a role.</summary>
public enum Capability
{
    ManageCatalog,
}

public static class RoleCapabilities
{
    /// <summary>The only place that says what each role can do. A role without a line here can do nothing.</summary>
    public static bool Allows(this Role role, Capability capability) => (role, capability) switch
    {
        (Role.Administrator, Capability.ManageCatalog) => true,
        _ => false,
    };
}

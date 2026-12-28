using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;

namespace Cozinema.Application.Tests.Accounts;

public sealed class RoleCapabilitiesTests
{
    // Every pair is here, so a new role or capability needs a decision.
    private static readonly Dictionary<(Role, Capability), bool> Expected = new()
    {
        [(Role.Member, Capability.ManageCatalog)] = false,
        [(Role.Administrator, Capability.ManageCatalog)] = true,
    };

    [Fact]
    public void Each_role_has_only_the_expected_capabilities()
    {
        foreach (var role in Enum.GetValues<Role>())
        {
            foreach (var capability in Enum.GetValues<Capability>())
            {
                Assert.Equal(Expected[(role, capability)], role.Allows(capability));
            }
        }
    }

    [Fact]
    public void An_unknown_role_has_no_capability() =>
        Assert.False(((Role)99).Allows(Capability.ManageCatalog));
}

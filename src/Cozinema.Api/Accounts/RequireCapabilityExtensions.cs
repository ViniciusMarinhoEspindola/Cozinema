using Cozinema.Application.Accounts;

namespace Cozinema.Api.Accounts;

internal static class RequireCapabilityExtensions
{
    /// <summary>Visitors get 401, and accounts whose role lacks the capability get 403.</summary>
    public static TBuilder RequireCapability<TBuilder>(this TBuilder endpoints, Capability capability)
        where TBuilder : IEndpointConventionBuilder =>
        endpoints
            .WithMetadata(capability)
            .RequireAuthorization(policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    Session.TryGetRole(context.User, out var role) && role.Value.Allows(capability)));
}

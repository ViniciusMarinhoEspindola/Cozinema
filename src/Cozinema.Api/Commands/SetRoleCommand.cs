using Cozinema.Application.Accounts;
using Cozinema.Domain.Accounts;
using Cozinema.Infrastructure;

namespace Cozinema.Api.Commands;

/// <summary>Changes the role of an account: <c>set-role ana@example.com Administrator</c>.</summary>
internal static partial class SetRoleCommand
{
    public const string Name = "set-role";

    public static Task<int> RunAsync(WebApplicationBuilder builder, string[] args)
    {
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddScoped<SetRoleHandler>();

        return ConsoleCommand.RunAsync(builder, Name, async (app, logger) =>
        {
            if (args is not [_, var email, var roleName] || !Enum.GetNames<Role>().Contains(roleName))
            {
                throw new InvalidOperationException(
                    $"Usage: {Name} <email> <{string.Join('|', Enum.GetNames<Role>())}>");
            }

            await using var scope = app.Services.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<SetRoleHandler>();
            var result = await handler.HandleAsync(email, Enum.Parse<Role>(roleName), CancellationToken.None);
            if (!result.IsSuccess)
            {
                throw new InvalidOperationException(result.Error.Message);
            }

            LogDone(logger, result.Value.Id, result.Value.Role);
        });
    }

    [LoggerMessage(LogLevel.Information, "Account {UserId} is now {Role}")]
    private static partial void LogDone(ILogger logger, Guid userId, Role role);
}

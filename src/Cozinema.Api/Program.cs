using Cozinema.Api;
using Cozinema.Api.Commands;

var builder = WebApplication.CreateBuilder(args);

// Options such as "--urls" start with a hyphen or have an equals sign. Anything else in front is a command.
if (args is [var command, ..] && !command.StartsWith('-') && !command.Contains('='))
{
    switch (command)
    {
        case MigrateCommand.Name:
            return await MigrateCommand.RunAsync(builder);
        case SeedCommand.Name:
            return await SeedCommand.RunAsync(builder, args);
        case SetRoleCommand.Name:
            return await SetRoleCommand.RunAsync(builder, args);
        default:
            await Console.Error.WriteLineAsync($"Unknown command: {command}");
            return 64;
    }
}

builder.AddApi();

var app = builder.Build();
app.UseApi();

await app.RunAsync();
return 0;

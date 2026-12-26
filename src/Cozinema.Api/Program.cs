using Cozinema.Api.Commands;
using Cozinema.Api.Health;
using Cozinema.Infrastructure;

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
        default:
            await Console.Error.WriteLineAsync($"Unknown command: {command}");
            return 64;
    }
}

builder.Services.AddProblemDetails();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthEndpoints();

await app.RunAsync();
return 0;

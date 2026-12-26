using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Cozinema.Infrastructure.Database;

/// <summary>Lets "dotnet ef migrations" run without the API. It never connects to a database.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CozinemaDbContext>
{
    public CozinemaDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CozinemaDbContext>().UseNpgsql().Options);
}

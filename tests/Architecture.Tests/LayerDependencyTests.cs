using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Cozinema.Architecture.Tests;

public class LayerDependencyTests
{
    private const string DatabaseOrHttp =
        @"^(Npgsql|Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore|System\.Data|System\.Net)(\.|$)";

    private static readonly Assembly Domain = Assembly.Load("Cozinema.Domain");
    private static readonly Assembly Application = Assembly.Load("Cozinema.Application");
    private static readonly Assembly Infrastructure = Assembly.Load("Cozinema.Infrastructure");
    private static readonly Assembly Api = Assembly.Load("Cozinema.Api");

    private static readonly ArchUnitNET.Domain.Architecture Layers = new ArchLoader()
        .LoadAssemblies(Domain, Application, Infrastructure, Api)
        .Build();

    [Fact]
    public void Domain_does_not_depend_on_other_layers() =>
        AssertNoDependency(Domain, Application, Infrastructure, Api);

    [Fact]
    public void Application_does_not_depend_on_outer_layers() =>
        AssertNoDependency(Application, Infrastructure, Api);

    [Fact]
    public void Infrastructure_does_not_depend_on_api() =>
        AssertNoDependency(Infrastructure, Api);

    [Fact]
    public void Domain_does_not_know_database_or_http() => AssertNoDatabaseOrHttp(Domain);

    [Fact]
    public void Application_does_not_know_database_or_http() => AssertNoDatabaseOrHttp(Application);

    private static void AssertNoDatabaseOrHttp(Assembly layer) =>
        Types().That().ResideInAssembly(layer)
            .Should().NotDependOnAny(Types(includeReferenced: true).That().ResideInNamespaceMatching(DatabaseOrHttp))
            .WithoutRequiringPositiveResults()
            .Check(Layers);

    // A layer may still be empty, so an empty match is not a failure.
    private static void AssertNoDependency(Assembly layer, params Assembly[] forbidden) =>
        Types().That().ResideInAssembly(layer)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(forbidden[0], forbidden[1..]))
            .WithoutRequiringPositiveResults()
            .Check(Layers);
}

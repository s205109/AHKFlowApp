using System.Diagnostics;
using System.Globalization;
using AHKFlowApp.TestUtilities.Fixtures;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;
using Xunit;

namespace AHKFlowApp.TestUtilities.Tests.Fixtures;

[Collection(TestCollections.EnvironmentVariables)]
public sealed class SqlContainerFixtureTests : IDisposable
{
    private readonly string? _previousConnectionString = Environment.GetEnvironmentVariable(
        SqlContainerFixture.SharedSqlConnectionStringEnvironmentVariable);

    public void Dispose() =>
        Environment.SetEnvironmentVariable(
            SqlContainerFixture.SharedSqlConnectionStringEnvironmentVariable,
            _previousConnectionString);

    [Fact]
    public void ConnectionString_WhenExternalConnectionConfigured_UsesPerAssemblyDatabase()
    {
        // Arrange
        const string externalConnectionString = "Server=127.0.0.1,11433;Database=master;User Id=sa;Password=not-a-secret;TrustServerCertificate=True;MultipleActiveResultSets=true";
        Environment.SetEnvironmentVariable(
            SqlContainerFixture.SharedSqlConnectionStringEnvironmentVariable,
            externalConnectionString);

        // Act
        var fixture = new SqlContainerFixture();

        // Assert
        var builder = new SqlConnectionStringBuilder(fixture.ConnectionString);
        builder.DataSource.Should().Be("127.0.0.1,11433");
        builder.InitialCatalog.Should().Be(SqlTestDatabase.CreateName("AHKFlowApp.TestUtilities.Tests"));
        builder.UserID.Should().Be("sa");
        builder.TrustServerCertificate.Should().BeTrue();
        builder.MultipleActiveResultSets.Should().BeTrue();
    }

    // Backlog 221. Only Docker itself can show that the create-parameter modifier took effect. The
    // parity case in tests/TestSqlContainerLifecycle.Tests.ps1 compares the numbers in the source,
    // and it cannot catch a modifier that Docker ignores.
    [Fact]
    [Trait("Category", "Integration")]
    public async Task CreateContainer_WhenStarted_CarriesBothMemoryLimits()
    {
        // Arrange
        await using MsSqlContainer container = SqlContainerFixture.CreateContainer();

        // Act
        await container.StartAsync();
        (long memoryBytes, string? sqlServerLimit) = await InspectLimitsAsync(container.Id);

        // Assert
        memoryBytes.Should().Be(SqlContainerFixture.DockerMemoryLimitMiB * 1024L * 1024L);
        sqlServerLimit.Should().Be($"MSSQL_MEMORY_LIMIT_MB={SqlContainerFixture.SqlServerMemoryLimitMb}");
    }

    // Returns only the two values the test asserts. The container's environment also holds the SA
    // password, so no other entry leaves this method, and a failure message cannot print it.
    private static async Task<(long MemoryBytes, string? SqlServerLimit)> InspectLimitsAsync(string containerId)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("inspect");
        startInfo.ArgumentList.Add("--format");
        startInfo.ArgumentList.Add("{{println .HostConfig.Memory}}{{range .Config.Env}}{{println .}}{{end}}");
        startInfo.ArgumentList.Add(containerId);

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("docker inspect could not be started.");
        Task<string> standardError = process.StandardError.ReadToEndAsync();
        string output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        process.ExitCode.Should().Be(0, "docker inspect must succeed: {0}", await standardError);

        string[] lines = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        long memoryBytes = long.Parse(lines[0], CultureInfo.InvariantCulture);
        string? sqlServerLimit = lines.Skip(1).SingleOrDefault(line => line.StartsWith("MSSQL_MEMORY_LIMIT_MB=", StringComparison.Ordinal));
        return (memoryBytes, sqlServerLimit);
    }
}

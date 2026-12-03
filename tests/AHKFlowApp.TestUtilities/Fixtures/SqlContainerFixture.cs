using System.Globalization;
using Docker.DotNet.Models;
using Testcontainers.MsSql;
using Xunit;

namespace AHKFlowApp.TestUtilities.Fixtures;

public sealed class SqlContainerFixture : IAsyncLifetime
{
    public const string SharedSqlConnectionStringEnvironmentVariable = "AHKFLOW_TEST_SQL_CONNECTION_STRING";

    public const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04";

    // Backlog 221. The same two memory limits scripts/test-sql-container.common.ps1 gives its
    // container. SQL Server 2022 CU14 on cgroup v2 does not size itself to the Docker limit, so it
    // needs its own. A case in tests/TestSqlContainerLifecycle.Tests.ps1 keeps the two files equal.
    public const int DockerMemoryLimitMiB = 2560;

    public const int SqlServerMemoryLimitMb = 2048;

    private readonly MsSqlContainer? _container;
    private string? _connectionString;

    public SqlContainerFixture()
    {
        string? sharedSqlConnectionString = Environment.GetEnvironmentVariable(SharedSqlConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(sharedSqlConnectionString))
        {
            _container = CreateContainer();
            return;
        }

        _connectionString = CreateTestDatabaseConnectionString(sharedSqlConnectionString);
    }

    // Testcontainers has no builder method for a memory limit, so the create-parameter modifier
    // sets it. Its documentation says that modifier comes with no backwards compatibility.
    // SqlContainerFixtureTests.CreateContainer_WhenStarted_CarriesBothMemoryLimits catches a break:
    // it starts the container and reads both limits back from Docker.
    public static MsSqlContainer CreateContainer() =>
        new MsSqlBuilder(SqlServerImage)
            .WithEnvironment("MSSQL_MEMORY_LIMIT_MB", SqlServerMemoryLimitMb.ToString(CultureInfo.InvariantCulture))
            .WithCreateParameterModifier(parameters =>
            {
                parameters.HostConfig ??= new HostConfig();
                parameters.HostConfig.Memory = DockerMemoryLimitMiB * 1024L * 1024L;
            })
            .Build();

    public string ConnectionString => _connectionString
        ?? throw new InvalidOperationException("SQL test container has not been initialized.");

    public async Task InitializeAsync()
    {
        if (_container is null)
        {
            return;
        }

        await TestTimingRecorder.RecordAsync(
            nameof(SqlContainerFixture),
            typeof(SqlContainerFixture).FullName ?? nameof(SqlContainerFixture),
            "StartAsync",
            () => _container.StartAsync());

        _connectionString = CreateTestDatabaseConnectionString(_container.GetConnectionString());
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    private static string CreateTestDatabaseConnectionString(string baseConnectionString) =>
        SqlTestDatabase.CreateConnectionString(baseConnectionString, GetTestDatabaseDiscriminator());

    private static string GetTestDatabaseDiscriminator()
    {
        string? testAssemblyName = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic)
            .Select(assembly => assembly.GetName().Name)
            .FirstOrDefault(name => name?.EndsWith(".Tests", StringComparison.Ordinal) == true);

        return testAssemblyName ?? typeof(SqlContainerFixture).FullName ?? nameof(SqlContainerFixture);
    }
}

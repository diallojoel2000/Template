using System.Data.Common;
using Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Respawn;
using Testcontainers.MsSql;


namespace Application.IntegrationTests.Setup;

public class TestcontainersTestDatabase : ITestDatabase
{
    private const string DatabaseName = "TestDb";
    private readonly MsSqlContainer _container;
    private DbConnection _connection = null!;
    private string _connectionString = null!;
    private Respawner _respawner = null!;

    public TestcontainersTestDatabase()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04")
        .WithTmpfsMount("/var/opt/mssql/data")
        .WithAutoRemove(true)
        .Build();
    }

    public async Task InitialiseAsync()
    {
        await _container.StartAsync();
        await _container.ExecScriptAsync($"CREATE DATABASE {DatabaseName}");

        var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = DatabaseName,
            MultipleActiveResultSets = true,
            TrustServerCertificate = true // Prevents SSL negotiation delays
        };
        _connectionString = builder.ConnectionString;

        _connection = new SqlConnection(_connectionString);
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        using var context = new ApplicationDbContext(options);

        // 2. Removed EnsureDeletedAsync() - it's a fresh container!
        await context.Database.EnsureCreatedAsync();

        // Respawn configuration (Opt-out of system tables if needed)
        _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.SqlServer
        });
    }

    public DbConnection GetConnection() => _connection;

    public async Task ResetAsync()
    {
        if (_connection.State != System.Data.ConnectionState.Open)
        {
            await _connection.OpenAsync();
        }
        await _respawner.ResetAsync(_connection);
    }

    public async Task DisposeAsync()
    {
        await _connection.DisposeAsync();
        await _container.DisposeAsync();
    }
}
using Testcontainers.MySql;

namespace PayId.Testing;

/// <summary>Un contenedor MySQL 8 compartido por todas las pruebas del proceso (Testcontainers).</summary>
public static class MySqlTestDatabase
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static MySqlContainer? _container;

    public static async Task<string> GetConnectionStringAsync(string database)
    {
        await Gate.WaitAsync();
        try
        {
            if (_container is null)
            {
                _container = new MySqlBuilder()
                    .WithImage("mysql:8.0")
                    .WithUsername("root")
                    .WithPassword("test-only-password")
                    .Build();
                await _container.StartAsync();
            }
        }
        finally
        {
            Gate.Release();
        }
        var builder = new MySqlConnector.MySqlConnectionStringBuilder(_container.GetConnectionString()) { Database = database };
        return builder.ConnectionString;
    }
}

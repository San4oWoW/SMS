using Npgsql;
using NpgsqlTypes;
using Sms.Test.Contracts.Models;

namespace Sms.Test.ConsoleApp.Infrastructure;

public sealed class PostgresMenuRepository
{
    private readonly string _connectionString;

    public PostgresMenuRepository(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string cannot be empty.", nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    public async Task EnsureStorageAsync(CancellationToken cancellationToken = default)
    {
        var targetConnectionString = new NpgsqlConnectionStringBuilder(_connectionString);

        if (string.IsNullOrWhiteSpace(targetConnectionString.Database))
        {
            throw new InvalidOperationException("Database name must be specified in the connection string.");
        }

        await EnsureDatabaseExistsAsync(targetConnectionString, cancellationToken);
        await EnsureTableExistsAsync(targetConnectionString.ConnectionString, cancellationToken);
    }

    public async Task UpsertMenuItemsAsync(
        IReadOnlyCollection<MenuItem> menuItems,
        CancellationToken cancellationToken = default)
    {
        if (menuItems.Count == 0)
        {
            return;
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string upsertSql = """
            INSERT INTO menu_items (id, article, name, price, is_weighted, full_path, barcodes, updated_at)
            VALUES (@id, @article, @name, @price, @is_weighted, @full_path, @barcodes, NOW())
            ON CONFLICT (id) DO UPDATE SET
                article = EXCLUDED.article,
                name = EXCLUDED.name,
                price = EXCLUDED.price,
                is_weighted = EXCLUDED.is_weighted,
                full_path = EXCLUDED.full_path,
                barcodes = EXCLUDED.barcodes,
                updated_at = NOW();
            """;

        foreach (var menuItem in menuItems)
        {
            await using var command = new NpgsqlCommand(upsertSql, connection, transaction);
            command.Parameters.AddWithValue("id", menuItem.Id);
            command.Parameters.AddWithValue("article", menuItem.Article);
            command.Parameters.AddWithValue("name", menuItem.Name);
            command.Parameters.AddWithValue("price", menuItem.Price);
            command.Parameters.AddWithValue("is_weighted", menuItem.IsWeighted);
            command.Parameters.AddWithValue("full_path", menuItem.FullPath);
            command.Parameters.AddWithValue(
                "barcodes",
                NpgsqlDbType.Array | NpgsqlDbType.Text,
                menuItem.Barcodes.ToArray());

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task EnsureDatabaseExistsAsync(
        NpgsqlConnectionStringBuilder targetConnectionString,
        CancellationToken cancellationToken)
    {
        var databaseName = targetConnectionString.Database
            ?? throw new InvalidOperationException("Database name must be specified in the connection string.");

        var adminConnectionString = new NpgsqlConnectionStringBuilder(targetConnectionString.ConnectionString)
        {
            Database = "postgres",
        }.ConnectionString;

        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var existsCommand = new NpgsqlCommand(
            "SELECT 1 FROM pg_database WHERE datname = @databaseName;",
            connection);
        existsCommand.Parameters.AddWithValue("databaseName", databaseName);

        var databaseExists = await existsCommand.ExecuteScalarAsync(cancellationToken);
        if (databaseExists is not null)
        {
            return;
        }

        var quotedDatabaseName = QuoteIdentifier(databaseName);
        await using var createCommand = new NpgsqlCommand($"CREATE DATABASE {quotedDatabaseName};", connection);
        await createCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EnsureTableExistsAsync(string connectionString, CancellationToken cancellationToken)
    {
        const string createTableSql = """
            CREATE TABLE IF NOT EXISTS menu_items (
                id TEXT PRIMARY KEY,
                article TEXT NOT NULL,
                name TEXT NOT NULL,
                price NUMERIC(18, 4) NOT NULL,
                is_weighted BOOLEAN NOT NULL,
                full_path TEXT NOT NULL,
                barcodes TEXT[] NOT NULL,
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """;

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(createTableSql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string QuoteIdentifier(string identifier)
    {
        return $"\"{identifier.Replace("\"", "\"\"")}\"";
    }
}

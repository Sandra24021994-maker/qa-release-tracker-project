using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace QaReleaseTracker.Infrastructure.Persistence;

public class DatabaseBootstrapper
{
    private readonly AppDbContext _db;
    private readonly ILogger<DatabaseBootstrapper> _logger;

    public DatabaseBootstrapper(AppDbContext db, ILogger<DatabaseBootstrapper> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task InitializeAsync(string schemaPath, string seedPath, CancellationToken cancellationToken = default)
    {
        var connectionString = _db.Database.GetConnectionString()
            ?? throw new InvalidOperationException("Connection string is missing.");

        await EnsureDatabaseExistsAsync(connectionString, cancellationToken);
        await ExecuteScriptAsync(schemaPath, cancellationToken);
        await EnsureDefectColumnsAsync(cancellationToken);

        var hasProjects = await _db.Projects.AnyAsync(cancellationToken);
        if (!hasProjects)
        {
            await ExecuteScriptAsync(seedPath, cancellationToken);
            _logger.LogInformation("Seed data inserted.");
        }
    }

    private static async Task EnsureDatabaseExistsAsync(string connectionString, CancellationToken cancellationToken)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString);
        var database = builder.Database;
        builder.Database = string.Empty;

        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE DATABASE IF NOT EXISTS `{database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task EnsureDefectColumnsAsync(CancellationToken cancellationToken)
    {
        await EnsureColumnAsync("defects", "description", "TEXT NULL", cancellationToken);
        await EnsureColumnAsync("defects", "steps_to_reproduce", "TEXT NULL", cancellationToken);
        await EnsureColumnAsync("defects", "expected_result", "TEXT NULL", cancellationToken);
        await EnsureColumnAsync("defects", "actual_result", "TEXT NULL", cancellationToken);
    }

    private async Task EnsureColumnAsync(string table, string column, string definition, CancellationToken cancellationToken)
    {
        await _db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = _db.Database.GetDbConnection().CreateCommand();
            command.CommandText =
                """
                SELECT COUNT(*)
                FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_NAME = @table
                  AND COLUMN_NAME = @column
                """;
            var tableParam = command.CreateParameter();
            tableParam.ParameterName = "@table";
            tableParam.Value = table;
            command.Parameters.Add(tableParam);
            var columnParam = command.CreateParameter();
            columnParam.ParameterName = "@column";
            columnParam.Value = column;
            command.Parameters.Add(columnParam);

            var exists = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken)) > 0;
            if (!exists)
            {
#pragma warning disable EF1002
                await _db.Database.ExecuteSqlRawAsync(
                    $"ALTER TABLE `{table}` ADD COLUMN `{column}` {definition}",
                    cancellationToken);
#pragma warning restore EF1002
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }

    private async Task ExecuteScriptAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"SQL script was not found: {path}");
        }

        var sql = await File.ReadAllTextAsync(path, cancellationToken);
        var statements = SplitStatements(sql);

        await _db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            foreach (var statement in statements)
            {
                await _db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
            }
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }

    private static IEnumerable<string> SplitStatements(string sql)
    {
        var cleaned = string.Join('\n', sql
            .Split('\n')
            .Select(line =>
            {
                var trimmed = line.TrimStart();
                return trimmed.StartsWith("--", StringComparison.Ordinal) ? string.Empty : line;
            }));

        return cleaned
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length > 0)
            .Where(s => !s.StartsWith("CREATE DATABASE", StringComparison.OrdinalIgnoreCase))
            .Where(s => !s.StartsWith("USE ", StringComparison.OrdinalIgnoreCase));
    }
}

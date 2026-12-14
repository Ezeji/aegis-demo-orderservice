using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace OrderService.Data;

/// <summary>
/// Creates the schema and seeds synthetic customers with a long order history.
/// Uses a single prepared command inside a transaction so ~500k rows insert in seconds.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedAsync(OrderDbContext db, int customers, int ordersPerCustomer, ILogger logger, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", ct);
            // EnsureCreated does not alter existing databases: add the covering index used by the
            // lifetime loyalty aggregation and drop the superseded (CustomerId, Status) prefix index.
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS \"IX_Orders_CustomerId_Status_TotalCents\" ON \"Orders\" (\"CustomerId\", \"Status\", \"TotalCents\");", ct);
            await db.Database.ExecuteSqlRawAsync("DROP INDEX IF EXISTS \"IX_Orders_CustomerId_Status\";", ct);
        }

        if (await db.Customers.AnyAsync(ct))
        {
            return;
        }

        logger.LogInformation("Seeding {Customers} customers x {Orders} historical orders", customers, ordersPerCustomer);
        var conn = (SqliteConnection)db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        await using var tx = conn.BeginTransaction();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Customers (Id, Name) VALUES ($id, $name)";
            var id = cmd.Parameters.Add("$id", SqliteType.Integer);
            var name = cmd.Parameters.Add("$name", SqliteType.Text);
            for (var c = 1; c <= customers; c++)
            {
                id.Value = c;
                name.Value = $"Customer {c:D3}";
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }

        var random = new Random(42);
        var start = DateTime.UtcNow.AddYears(-3);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "INSERT INTO Orders (CustomerId, TotalCents, DiscountCents, Status, CreatedAt, ProcessedAt) " +
                              "VALUES ($c, $t, 0, 'Completed', $at, $at)";
            var cid = cmd.Parameters.Add("$c", SqliteType.Integer);
            var total = cmd.Parameters.Add("$t", SqliteType.Integer);
            var at = cmd.Parameters.Add("$at", SqliteType.Text);
            for (var c = 1; c <= customers; c++)
            {
                for (var i = 0; i < ordersPerCustomer; i++)
                {
                    cid.Value = c;
                    total.Value = random.Next(500, 25_000);
                    at.Value = start.AddMinutes(i * 3 + c).ToString("O");
                    await cmd.ExecuteNonQueryAsync(ct);
                }
            }
        }

        await tx.CommitAsync(ct);
        logger.LogInformation("Seeding complete");
    }
}

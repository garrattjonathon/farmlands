using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Farmlands.Infrastructure.Persistence;

namespace Farmlands.Tests.Persistence;

internal static class LocalDb
{
    public const string Server = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=10;";

    public static readonly bool IsAvailable = Check();

    public static string ConnectionStringFor(string database) => $"{Server}Database={database};";

    public static FarmlandsDbContext CreateContext(string database) =>
        new(new DbContextOptionsBuilder<FarmlandsDbContext>().UseSqlServer(ConnectionStringFor(database)).Options);

    private static bool Check()
    {
        try
        {
            using var connection = new SqlConnection(Server);
            connection.Open();
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }
}

/// <summary>A fact that skips itself on machines without SQL Server LocalDB.</summary>
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (!LocalDb.IsAvailable)
        {
            Skip = "SQL Server LocalDB is not available on this machine.";
        }
    }
}

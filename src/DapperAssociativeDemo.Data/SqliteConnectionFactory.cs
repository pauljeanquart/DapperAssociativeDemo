using System.Data;
using Microsoft.Data.Sqlite;

namespace DapperAssociativeDemo.Data;

/// <summary>Opens SQLite connections with foreign keys switched on.</summary>
public class SqliteConnectionFactory
{
    private readonly string _connectionString;

    public SqliteConnectionFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    public IDbConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        // SQLite ignores foreign keys unless asked, per connection.
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return connection;
    }
}

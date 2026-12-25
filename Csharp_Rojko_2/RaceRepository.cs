using Microsoft.Data.Sqlite;

namespace Csharp_Rojko_2;

public class RaceRepository
{
    private readonly string _connString;

    public RaceRepository(string databasePath)
    {
        _connString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ConnectionString;
        EnsureSchema();
    }

    public List<RaceResult> GetAll()
    {
        var rows = new List<RaceResult>();
        using var conn = OpenConnection();
        using var command = conn.CreateCommand();
        command.CommandText = "SELECT Id, Driver, Car, Track, LapSeconds FROM RaceResults ORDER BY Id;";

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new RaceResult
            {
                Id = reader.GetInt64(0),
                Driver = reader.GetString(1),
                Car = reader.GetString(2),
                Track = reader.GetString(3),
                LapSeconds = reader.GetInt32(4)
            });
        }

        return rows;
    }

    public long Add(RaceResult entry)
    {
        RaceRules.Validate(entry);
        using var conn = OpenConnection();
        using var command = conn.CreateCommand();
        command.CommandText = "INSERT INTO RaceResults(Driver, Car, Track, LapSeconds) VALUES (@driver, @car, @track, @sec);";
        BindCommonParameters(command, entry);
        command.ExecuteNonQuery();

        command.CommandText = "SELECT last_insert_rowid();";
        return (long)(command.ExecuteScalar() ?? 0L);
    }

    public void Update(RaceResult entry)
    {
        RaceRules.Validate(entry);
        using var conn = OpenConnection();
        using var command = conn.CreateCommand();
        command.CommandText = "UPDATE RaceResults SET Driver=@driver, Car=@car, Track=@track, LapSeconds=@sec WHERE Id=@id;";
        command.Parameters.AddWithValue("@id", entry.Id);
        BindCommonParameters(command, entry);

        if (command.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Не удалось обновить выбранную запись");
    }

    public void Delete(long id)
    {
        using var conn = OpenConnection();
        using var command = conn.CreateCommand();
        command.CommandText = "DELETE FROM RaceResults WHERE Id=@id;";
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public void ReplaceAll(List<RaceResult> entries)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        using (var clearCmd = conn.CreateCommand())
        {
            clearCmd.Transaction = tx;
            clearCmd.CommandText = "DELETE FROM RaceResults;";
            clearCmd.ExecuteNonQuery();
        }

        foreach (var entry in entries)
        {
            using var insertCmd = conn.CreateCommand();
            insertCmd.Transaction = tx;
            insertCmd.CommandText = "INSERT INTO RaceResults(Id, Driver, Car, Track, LapSeconds) VALUES (@id, @driver, @car, @track, @sec);";
            insertCmd.Parameters.AddWithValue("@id", entry.Id);
            BindCommonParameters(insertCmd, entry);
            insertCmd.ExecuteNonQuery();
        }

        tx.Commit();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connString);
        conn.Open();
        return conn;
    }

    private void EnsureSchema()
    {
        using var conn = OpenConnection();
        using var command = conn.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS RaceResults(
                Id INTEGER PRIMARY KEY,
                Driver TEXT NOT NULL,
                Car TEXT NOT NULL,
                Track TEXT NOT NULL,
                LapSeconds INTEGER NOT NULL CHECK(LapSeconds BETWEEN 30 AND 600)
            );
            """;
        command.ExecuteNonQuery();
    }

    private static void BindCommonParameters(SqliteCommand command, RaceResult entry)
    {
        command.Parameters.AddWithValue("@driver", entry.Driver);
        command.Parameters.AddWithValue("@car", entry.Car);
        command.Parameters.AddWithValue("@track", entry.Track);
        command.Parameters.AddWithValue("@sec", entry.LapSeconds);
    }
}

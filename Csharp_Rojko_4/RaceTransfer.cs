using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Csharp_Rojko_4;

public class RaceTransfer
{
    private const int SlowDelayMs = 50;
    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    public Task<List<RaceResult>> LoadAsync(
        string sourceDbPath,
        bool addDelay,
        IProgress<WorkProgress> progress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => ReadRecordsFromDb(sourceDbPath, addDelay, progress, cancellationToken), cancellationToken);
    }

    public async Task<long> ExportAsync(
        string sourceDbPath,
        string destinationJsonPath,
        bool addDelay,
        IProgress<WorkProgress> progress,
        CancellationToken cancellationToken)
    {
        var normalizedSource = Path.GetFullPath(sourceDbPath);
        var normalizedDest = Path.GetFullPath(destinationJsonPath);

        if (normalizedSource.Equals(normalizedDest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Целевой файл не должен совпадать с базой данных");

        var entries = await LoadAsync(sourceDbPath, addDelay, progress, cancellationToken).ConfigureAwait(false);

        progress.Report(new WorkProgress("Запись копии", 0, 0));

        var folder = Path.GetDirectoryName(normalizedDest) ?? ".";
        var tempFile = Path.Combine(folder, Path.GetRandomFileName());

        try
        {
            await using (var fs = new FileStream(
                tempFile,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(fs, entries, PrettyJson, cancellationToken).ConfigureAwait(false);
                await fs.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempFile, normalizedDest, overwrite: true);
            return entries.Count;
        }
        finally
        {
            TryDeleteTempFile(tempFile);
        }
    }

    private static List<RaceResult> ReadRecordsFromDb(
        string sourceDbPath,
        bool addDelay,
        IProgress<WorkProgress> progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(sourceDbPath))
            throw new FileNotFoundException("Файл базы данных не найден", sourceDbPath);

        var connString = new SqliteConnectionStringBuilder
        {
            DataSource = sourceDbPath,
            Mode = SqliteOpenMode.ReadOnly
        }.ConnectionString;

        using var conn = new SqliteConnection(connString);
        conn.Open();

        long totalCount;
        using (var countCommand = conn.CreateCommand())
        {
            countCommand.CommandText = "SELECT COUNT(*) FROM RaceResults;";
            totalCount = (long)countCommand.ExecuteScalar()!;
        }

        progress.Report(new WorkProgress("Чтение", 0, totalCount));

        using var tx = conn.BeginTransaction(deferred: true);
        using var queryCommand = conn.CreateCommand();
        queryCommand.Transaction = tx;
        queryCommand.CommandText = "SELECT Id, Driver, Car, Track, LapSeconds FROM RaceResults ORDER BY Id;";

        using var reader = queryCommand.ExecuteReader();
        var entries = new List<RaceResult>();
        long processed = 0;

        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (addDelay)
            {
                Thread.Sleep(SlowDelayMs);
                cancellationToken.ThrowIfCancellationRequested();
            }

            entries.Add(new RaceResult
            {
                Id = reader.GetInt64(0),
                Driver = reader.GetString(1),
                Car = reader.GetString(2),
                Track = reader.GetString(3),
                LapSeconds = reader.GetInt32(4)
            });

            processed++;
            progress.Report(new WorkProgress("Чтение", processed, totalCount));
        }

        cancellationToken.ThrowIfCancellationRequested();
        progress.Report(new WorkProgress("Чтение", totalCount, totalCount));
        return entries;
    }

    private static void TryDeleteTempFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ошибка удаления временного файла не должна скрывать исходную причину.
        }
    }
}
